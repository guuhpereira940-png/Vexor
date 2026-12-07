using System.IO.Compression;
using System.Net.Http;
using System.Security.Cryptography;
using System.Text.Json;
using System.Text.RegularExpressions;
namespace Vexor;
public record Asset(string Name,string Url,string Digest,long Size);
public record Release(string Tag,string Body,string Url,Asset[] Assets);
public record Advice(string Console,string Fps,string Budget,string Upscaler,string Mode,int Heap,string Reason);
public static class Management
{
    public static string Upstream => RuntimeCatalog.LarpCity.Repository;
    static readonly HttpClient Client=new(){Timeout=TimeSpan.FromMinutes(10)};
    static Management(){Client.DefaultRequestHeaders.UserAgent.ParseAdd("Vexor/0.4.0");}
    public static bool ValidRepo(string s)=>Regex.IsMatch(s,@"^[A-Za-z0-9_.-]+/[A-Za-z0-9_.-]+$")&&!s.Split('/').Any(x=>x=="."||x=="..");
    static Version? Parse(string v)=>Version.TryParse(v.TrimStart('v','V'),out var x)?x:null;
    public static bool Newer(string remote,string local)=>Parse(remote) is Version r && Parse(local) is Version l && r>l;
    public static bool HasDigest(Asset a)=>Regex.IsMatch(a.Digest,@"^sha256:[a-fA-F0-9]{64}$");
    public static Asset? SelectAsset(IEnumerable<Asset> assets,bool nvidia)=>assets.FirstOrDefault(a=>HasDigest(a)&&(nvidia?Regex.IsMatch(a.Name,@"^larp-v[\d.]+-windows-(?:nvidia-)?FULL\.zip$",RegexOptions.IgnoreCase):Regex.IsMatch(a.Name,@"^larp-v[\d.]+-windows-amd-FULL\.zip$",RegexOptions.IgnoreCase)));
    public static Advice Recommend(string gpu,double vramMiB,double ramGiB,double freeGiB)
    {
        bool nv=gpu.Contains("NVIDIA",StringComparison.OrdinalIgnoreCase)||gpu.Contains("RTX",StringComparison.OrdinalIgnoreCase);
        bool amd=gpu.Contains("AMD",StringComparison.OrdinalIgnoreCase)||gpu.Contains("Radeon",StringComparison.OrdinalIgnoreCase);
        var up=nv&&gpu.Contains("RTX",StringComparison.OrdinalIgnoreCase)?"dlss":amd?"fsr":"off";
        var heap=nv?(vramMiB>=12288?2048:vramMiB>=8192?1024:0):0;
        return new(vramMiB>=16384&&ramGiB>=32?"Series X":"Series S","30",vramMiB>0&&vramMiB<8192?"2000":"default",up,"quality",heap,freeGiB<25?"Pouco armazenamento: libere espaço antes de compilar.":ramGiB<16?"RAM limitada: perfil conservador, teste necessário.":"Perfil inicial conservador; valide estabilidade antes de elevar qualidade.");
    }
    public static async Task<Release> Latest(string repo)
    {
        if(!ValidRepo(repo))throw new ArgumentException("Use proprietário/repositório.");
        using var cancel=new CancellationTokenSource(TimeSpan.FromSeconds(15));using var res=await Client.GetAsync("https://api.github.com/repos/"+repo+"/releases/latest",cancel.Token);
        res.EnsureSuccessStatusCode();using var j=JsonDocument.Parse(await res.Content.ReadAsStringAsync());var e=j.RootElement;
        string S(JsonElement x,string k)=>x.TryGetProperty(k,out var y)&&y.ValueKind==JsonValueKind.String?y.GetString()??"":"";
        var assets=e.GetProperty("assets").EnumerateArray().Select(a=>new Asset(S(a,"name"),S(a,"browser_download_url"),S(a,"digest"),a.GetProperty("size").GetInt64())).ToArray();
        return new(S(e,"tag_name"),S(e,"body"),S(e,"html_url"),assets);
    }
    public static bool SafeEntry(string path)
    {
        if(string.IsNullOrWhiteSpace(path)||path.StartsWith('/')||path.StartsWith('\\')||path.Contains(':'))return false;
        var pieces=path.Replace('\\','/').TrimEnd('/').Split('/');
        return pieces.All(x=>x.Length>0&&x!="."&&x!=".."&&!x.EndsWith(' ')&&!x.EndsWith('.')&&!Regex.IsMatch(x,@"[<>""|?*\x00-\x1f]")&&!Regex.IsMatch(x,@"^(CON|PRN|AUX|NUL|COM[1-9]|LPT[1-9])(\.|$)",RegexOptions.IgnoreCase));
    }
    public static async Task Download(Asset a,string path,string repo)
    {
        if(!HasDigest(a)||!ValidRepo(repo)||!Uri.TryCreate(a.Url,UriKind.Absolute,out var uri)||uri.Scheme!="https"||uri.Host!="github.com"||!uri.AbsolutePath.StartsWith("/"+repo+"/releases/download/",StringComparison.OrdinalIgnoreCase)||a.Size<=0||a.Size>2L*1024*1024*1024)throw new InvalidDataException("Asset inválido.");
        using var response=await Client.GetAsync(uri,HttpCompletionOption.ResponseHeadersRead);response.EnsureSuccessStatusCode();
        using(var src=await response.Content.ReadAsStreamAsync())using(var dst=new FileStream(path,FileMode.CreateNew)){byte[] buf=new byte[131072];long total=0;int n;while((n=await src.ReadAsync(buf))>0){total+=n;if(total>a.Size)throw new InvalidDataException("Tamanho excedido.");await dst.WriteAsync(buf.AsMemory(0,n));}if(total!=a.Size)throw new InvalidDataException("Tamanho divergente.");}
        using var f=File.OpenRead(path);var actual=Convert.ToHexString(await SHA256.HashDataAsync(f));if(!actual.Equals(a.Digest[7..],StringComparison.OrdinalIgnoreCase))throw new InvalidDataException("SHA-256 divergente.");
    }
    public static void Extract(string zip,string dest)
    {
        using var z=ZipFile.OpenRead(zip);long total=0;var seen=new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        foreach(var e in z.Entries){if(!SafeEntry(e.FullName)||!seen.Add(e.FullName.Replace('\\','/').TrimEnd('/'))||((e.ExternalAttributes>>16)&0xF000)==0xA000)throw new InvalidDataException("Entrada ZIP inválida.");total=checked(total+e.Length);if(total>2L*1024*1024*1024)throw new InvalidDataException("Pacote descompactado excessivo.");}
        Directory.CreateDirectory(dest);z.ExtractToDirectory(dest,false);
    }
}
