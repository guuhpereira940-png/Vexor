using System.Text.Json;
using System.Net;
namespace Vexor;
public sealed record CatalogEntry(string Name,string Repo,double Score,int Reports,double? VendorFps,int VendorReports,double? Works,double? Vram,double? Ram,double Rank,bool RepositoryVerified=false);
public static class CommunityCatalog
{
    static readonly HttpClient Http=new(new HttpClientHandler{AllowAutoRedirect=false}){Timeout=TimeSpan.FromSeconds(15)};
    static CommunityCatalog(){Http.DefaultRequestHeaders.UserAgent.ParseAdd("Vexor/0.4.1");}
    public const string Source="https://github.com/4lwayz/portwatch-vi";
    const string Base="https://raw.githubusercontent.com/4lwayz/portwatch-vi/main/data/";
    static JsonElement P(JsonElement e,string k)=>e.ValueKind==JsonValueKind.Object&&e.TryGetProperty(k,out var v)?v:default;
    static string S(JsonElement e,string k)=>P(e,k).ValueKind==JsonValueKind.String?P(e,k).GetString()??"":"";
    static double? N(JsonElement e,string k)=>P(e,k).ValueKind==JsonValueKind.Number&&P(e,k).TryGetDouble(out var n)&&double.IsFinite(n)&&n>=0?n:null;
    static bool True(JsonElement e,string k)=>P(e,k).ValueKind==JsonValueKind.True;
    static bool Present(JsonElement e,string k)=>P(e,k).ValueKind is not (JsonValueKind.Undefined or JsonValueKind.Null or JsonValueKind.False);
    public static string Vendor(string gpu)=>gpu.Contains("NVIDIA",StringComparison.OrdinalIgnoreCase)||gpu.Contains("RTX",StringComparison.OrdinalIgnoreCase)||gpu.Contains("GTX",StringComparison.OrdinalIgnoreCase)?"NVIDIA":gpu.Contains("AMD",StringComparison.OrdinalIgnoreCase)||gpu.Contains("Radeon",StringComparison.OrdinalIgnoreCase)?"AMD":gpu.Contains("Intel",StringComparison.OrdinalIgnoreCase)||gpu.Contains("Arc",StringComparison.OrdinalIgnoreCase)?"Intel":"";
    public static CatalogEntry[] Parse(string tracker,string community,string vendor,double? vram,double? ram)
    {
        using var t=JsonDocument.Parse(tracker);using var c=JsonDocument.Parse(community);
        var blocked=new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        foreach(var e in P(t.RootElement,"efforts").EnumerateArray()){
            var stats=P(e,"stats");if(True(stats,"missing")||True(stats,"archived")||Present(stats,"dmca")||Present(e,"nuked")){blocked.Add(S(e,"repo"));blocked.Add(S(e,"id"));}
        }
        foreach(var key in new[]{"flagged","dmca","nukedBuilds"})if(P(t.RootElement,key).ValueKind==JsonValueKind.Array)
            foreach(var e in P(t.RootElement,key).EnumerateArray()){blocked.Add(S(e,"repo"));blocked.Add(S(e,"id"));}
        var rows=new List<CatalogEntry>();
        foreach(var prop in P(c.RootElement,"builds").EnumerateObject())
        {
            var e=prop.Value;var repo=S(e,"repo");var name=S(e,"name");
            if(!Management.ValidRepo(repo)||blocked.Contains(repo)||blocked.Contains(prop.Name)||(S(e,"effortId").Length>0&&blocked.Contains(S(e,"effortId")))||!string.Equals(S(e,"status"),"testing",StringComparison.OrdinalIgnoreCase)||Present(e,"nuked")||Present(e,"dmca"))continue;
            if(name.Length is 0 or >80||name.Any(char.IsControl))continue;
            // Known repository rename confirmed against GitHub; never chase arbitrary redirects.
            if(repo.Equals("gamingwithhomie/larp",StringComparison.OrdinalIgnoreCase))repo=RuntimeCatalog.LarpCity.Repository;
            if(blocked.Contains(repo))continue;
            var mode=P(P(e,"modes"),"off");if(mode.ValueKind!=JsonValueKind.Object)mode=e;
            var lab=P(mode,"lab");var gta=P(mode,"gta");
            double? score=N(lab,"score")??N(mode,"score");int reports=(int)Math.Min(N(mode,"reports")??0,100000);
            if(score is null or >100||reports<5)continue;
            var vendorData=P(P(mode,"byVendor"),vendor);var vf=N(vendorData,"fps");int vr=(int)Math.Min(N(vendorData,"reports")??0,100000);
            if(vr<5)vf=null;
            var works=N(mode,"worksShare");if(works>1)works=null;
            var usedVram=N(gta,"vramGb");var usedRam=N(gta,"ramGb");
            double rank=score.Value*.45+Math.Min(30,vf??0)*1.1+Math.Min(12,Math.Log10(1+vr)*5)+(works??0)*10;
            if(vram.HasValue&&usedVram.HasValue&&usedVram>vram)rank-=18;
            if(ram.HasValue&&usedRam.HasValue&&usedRam>ram)rank-=15;
            if(vf==null)rank-=20;
            if(vendor=="NVIDIA"&&name.Contains("amd",StringComparison.OrdinalIgnoreCase)||vendor=="AMD"&&name.Contains("nvidia",StringComparison.OrdinalIgnoreCase))rank-=25;
            rows.Add(new(name,repo,score.Value,reports,vf,vr,works,usedVram,usedRam,rank));
        }
        return rows.GroupBy(x=>x.Repo,StringComparer.OrdinalIgnoreCase).Select(g=>g.OrderByDescending(x=>x.Rank).First()).OrderByDescending(x=>x.Rank).ThenBy(x=>x.Repo,StringComparer.OrdinalIgnoreCase).ToArray();
    }
    static async Task<string> Get(string url,CancellationToken ct)
    {
        using var r=await Http.GetAsync(url,HttpCompletionOption.ResponseHeadersRead,ct);r.EnsureSuccessStatusCode();
        using var stream=await r.Content.ReadAsStreamAsync(ct);using var mem=new MemoryStream();byte[] buf=new byte[16384];int n;
        while((n=await stream.ReadAsync(buf,ct))>0){if(mem.Length+n>16*1024*1024)throw new InvalidDataException("Catalog size limit");mem.Write(buf,0,n);}
        return System.Text.Encoding.UTF8.GetString(mem.ToArray());
    }
    static readonly Dictionary<string,(DateTimeOffset Time,bool Valid)> verified=new(StringComparer.OrdinalIgnoreCase);
    public static async Task<(CatalogEntry[] Entries,string Updated)> Fetch(string vendor,double? vram,double? ram,CancellationToken ct)
    {
        var t=Get(Base+"tracker.json",ct);var c=Get(Base+"community.json",ct);await Task.WhenAll(t,c);
        var candidates=Parse(await t,await c,vendor,vram,ram);var result=new List<CatalogEntry>();
        // Never download or execute code from the feed. Only verify public repository metadata.
        bool unavailable=false;
        foreach(var e in candidates.Take(12))
        {
            if(!verified.TryGetValue(e.Repo,out var check)||DateTimeOffset.UtcNow-check.Time>TimeSpan.FromHours(1)){
                if(unavailable){result.Add(e);continue;}
                try{
                    using var doc=JsonDocument.Parse(await Get("https://api.github.com/repos/"+e.Repo,ct));var j=doc.RootElement;
                    check=(DateTimeOffset.UtcNow,!True(j,"archived")&&!True(j,"disabled")&&!True(j,"private")&&string.Equals(S(j,"full_name"),e.Repo,StringComparison.OrdinalIgnoreCase));
                    verified[e.Repo]=check;
                }catch(HttpRequestException ex){
                    if(ex.StatusCode is HttpStatusCode.NotFound or HttpStatusCode.Gone or HttpStatusCode.MovedPermanently){verified[e.Repo]=(DateTimeOffset.UtcNow,false);continue;}
                    // A rate limit or network failure must not hide the source's community measurements.
                    // Do not provide a repository link until its availability is verified.
                    unavailable=true;result.Add(e);continue;
                }catch(TaskCanceledException) when(!ct.IsCancellationRequested){unavailable=true;result.Add(e);continue;}
            }
            if(check.Valid)result.Add(e with {RepositoryVerified=true});
        }
        using var communityDoc=JsonDocument.Parse(await c);
        return(result.ToArray(),S(communityDoc.RootElement,"updated"));
    }
}
