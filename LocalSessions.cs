using System.Text.Json;
namespace Vexor;
public sealed record LocalSession(string Executable,DateTimeOffset Started,DateTimeOffset Ended,int ExitCode);
public static class LocalSessions
{
    public static void Append(string path,LocalSession session)
    {
        Directory.CreateDirectory(Path.GetDirectoryName(Path.GetFullPath(path))!);
        File.AppendAllText(path,JsonSerializer.Serialize(session)+Environment.NewLine);
    }
    public static LocalSession[] ForGame(string path,string executable)
    {
        if(!File.Exists(path))return [];
        var result=new List<LocalSession>();
        foreach(string line in File.ReadLines(path)){try{var x=JsonSerializer.Deserialize<LocalSession>(line);if(x!=null&&string.Equals(x.Executable,executable,StringComparison.OrdinalIgnoreCase))result.Add(x);}catch(JsonException){}}
        return result.OrderByDescending(x=>x.Started).Take(100).ToArray();
    }
}
