using System.Text.Json;
namespace Vexor;

public sealed record LocalGame(string Name,string Executable);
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
    public static LocalGame[] Add(IEnumerable<LocalGame> entries,string executable,string? name=null)
    {
        if(!IsExecutable(executable)||!File.Exists(executable))throw new ArgumentException("Select an existing local executable.");
        string path=Path.GetFullPath(executable);
        var current=entries.ToArray();
        if(current.Any(x=>string.Equals(x.Executable,path,StringComparison.OrdinalIgnoreCase)))return current;
        string title=string.IsNullOrWhiteSpace(name)?Path.GetFileNameWithoutExtension(path):name.Trim();
        return [..current,new(title,path)];
    }
    public static void Save(string file,IEnumerable<LocalGame> entries)
    {
        Directory.CreateDirectory(Path.GetDirectoryName(Path.GetFullPath(file))!);
        string temp=file+"."+Guid.NewGuid().ToString("N")+".tmp";
        try{File.WriteAllText(temp,JsonSerializer.Serialize(entries,new JsonSerializerOptions{WriteIndented=true}));File.Move(temp,file,true);}
        finally{if(File.Exists(temp))File.Delete(temp);}
    }
}
