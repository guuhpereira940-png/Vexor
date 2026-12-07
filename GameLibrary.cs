using System.Text.Json;
using System.Diagnostics;
namespace Vexor;

public sealed record LocalGame(string Name,string Executable,string Arguments="",string? WorkingDirectory=null);
public static class GameLibrary
{
    public static bool IsExecutable(string path)=>!string.IsNullOrWhiteSpace(path)&&Path.IsPathFullyQualified(path)&&string.Equals(Path.GetExtension(path),".exe",StringComparison.OrdinalIgnoreCase);
    public static LocalGame[] Load(string file)
    {
        if(!File.Exists(file))return [];
        var entries=JsonSerializer.Deserialize<LocalGame[]>(File.ReadAllText(file))??throw new InvalidDataException("Invalid game library.");
        if(entries.Any(x=>x is null||!IsExecutable(x.Executable)||string.IsNullOrWhiteSpace(x.Name)))throw new InvalidDataException("Invalid game library entry.");
        return entries.DistinctBy(x=>x.Executable,StringComparer.OrdinalIgnoreCase).ToArray();
    }
    public static LocalGame Describe(string executable)
    {
        if(!IsExecutable(executable)||!File.Exists(executable))throw new ArgumentException("Select an existing local executable.");
        string path=Path.GetFullPath(executable),name=Path.GetFileNameWithoutExtension(path);
        try{var v=FileVersionInfo.GetVersionInfo(path);if(!string.IsNullOrWhiteSpace(v.ProductName))name=v.ProductName.Trim();}catch{}
        return new(name,path,"",Path.GetDirectoryName(path));
    }
    public static LocalGame[] Add(IEnumerable<LocalGame> entries,string executable,string? name=null)
    {
        var game=Describe(executable);
        if(!string.IsNullOrWhiteSpace(name))game=game with{Name=name.Trim()};
        var current=entries.ToArray();
        if(current.Any(x=>string.Equals(x.Executable,game.Executable,StringComparison.OrdinalIgnoreCase)))return current;
        return [..current,game];
    }
    public static ProcessStartInfo StartInfo(LocalGame game)
    {
        if(!IsExecutable(game.Executable)||!File.Exists(game.Executable))throw new FileNotFoundException("Executable not found.");
        var dir=string.IsNullOrWhiteSpace(game.WorkingDirectory)?Path.GetDirectoryName(game.Executable)!:game.WorkingDirectory;
        if(!Path.IsPathFullyQualified(dir)||!Directory.Exists(dir))throw new DirectoryNotFoundException("Working directory not found.");
        return new ProcessStartInfo(game.Executable){UseShellExecute=false,WorkingDirectory=dir,Arguments=game.Arguments??""};
    }
    public static void Save(string file,IEnumerable<LocalGame> entries)
    {
        Directory.CreateDirectory(Path.GetDirectoryName(Path.GetFullPath(file))!);
        string temp=file+"."+Guid.NewGuid().ToString("N")+".tmp";
        try{File.WriteAllText(temp,JsonSerializer.Serialize(entries,new JsonSerializerOptions{WriteIndented=true}));File.Move(temp,file,true);}
        finally{if(File.Exists(temp))File.Delete(temp);}
    }
}
