using System.Text.Json;
using System.Text.RegularExpressions;
using Microsoft.Win32;
namespace Vexor;
internal sealed record InstalledTitle(string Name,string Folder,string Source,string? Executable=null)
{
    public override string ToString()=>Name+" · "+Source;
}
internal static class InstalledGames
{
    static string Vdf(string text,string key)=>Regex.Match(text,"\""+Regex.Escape(key)+"\"\\s*\"([^\"]*)\"",RegexOptions.IgnoreCase).Groups[1].Value;
    public static List<InstalledTitle> Find()
    {
        var result=new List<InstalledTitle>();
        var roots=new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        foreach(var key in new[]{@"HKEY_CURRENT_USER\Software\Valve\Steam",@"HKEY_LOCAL_MACHINE\SOFTWARE\WOW6432Node\Valve\Steam"}){
            try{if(Registry.GetValue(key,"SteamPath",null) is string p&&Directory.Exists(p))roots.Add(p);if(Registry.GetValue(key,"InstallPath",null) is string q&&Directory.Exists(q))roots.Add(q);}catch{}
        }
        foreach(var root in roots.ToArray()){
            try{var f=Path.Combine(root,"steamapps","libraryfolders.vdf");if(File.Exists(f))foreach(Match m in Regex.Matches(File.ReadAllText(f),"\"path\"\\s*\"([^\"]+)\"")){var p=m.Groups[1].Value.Replace(@"\\",@"\");if(Directory.Exists(p))roots.Add(p);}}catch{}
        }
        foreach(var root in roots){
            try{foreach(var f in Directory.EnumerateFiles(Path.Combine(root,"steamapps"),"appmanifest_*.acf").Take(3000)){try{
                var text=File.ReadAllText(f);var name=Vdf(text,"name");var dir=Vdf(text,"installdir");
                if(string.IsNullOrWhiteSpace(name)||string.IsNullOrWhiteSpace(dir)||Path.GetFileName(dir)!=dir)continue;
                var folder=Path.Combine(root,"steamapps","common",dir);if(Directory.Exists(folder))result.Add(new(name,folder,"Steam"));
            }catch{}}}catch{}
        }
        try{
            var manifests=Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.CommonApplicationData),"Epic","EpicGamesLauncher","Data","Manifests");
            foreach(var f in Directory.EnumerateFiles(manifests,"*.item").Take(3000)){try{
                using var doc=JsonDocument.Parse(File.ReadAllText(f));var j=doc.RootElement;
                string Get(string key)=>j.TryGetProperty(key,out var v)&&v.ValueKind==JsonValueKind.String?v.GetString()??"":"";
                var name=Get("DisplayName");var folder=Get("InstallLocation");var rel=Get("LaunchExecutable");
                if(string.IsNullOrWhiteSpace(name)||!Path.IsPathFullyQualified(folder)||!Directory.Exists(folder))continue;
                string? exe=null;if(!string.IsNullOrEmpty(rel)){var p=Path.GetFullPath(Path.Combine(folder,rel));if(p.StartsWith(Path.GetFullPath(folder).TrimEnd(Path.DirectorySeparatorChar)+Path.DirectorySeparatorChar,StringComparison.OrdinalIgnoreCase)&&GameLibrary.IsExecutable(p)&&File.Exists(p))exe=p;}
                result.Add(new(name,folder,"Epic",exe));
            }catch{}}
        }catch{}
        return result.DistinctBy(x=>x.Folder,StringComparer.OrdinalIgnoreCase).OrderBy(x=>x.Name).ToList();
    }
}
