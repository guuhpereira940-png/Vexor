namespace Vexor;

public sealed record RuntimeDescriptor(string Id,string Name,string Repository,string ExecutableRelativePath);
public static class RuntimeCatalog
{
    public static readonly RuntimeDescriptor LarpCity = new("larp-community","LarpCity","larpcity/larp",Path.Combine("app","Larp","bin","larp.exe"));
}
public static class VexorPaths
{
    public static string StateRoot => Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),"Vexor");
    public static string RuntimeRoot(string id)
    {
        if(string.IsNullOrWhiteSpace(id)||!System.Text.RegularExpressions.Regex.IsMatch(id,@"\A[a-z0-9][a-z0-9-]{0,63}\z"))throw new ArgumentException("Identificador de runtime inválido.",nameof(id));
        return Path.Combine(StateRoot,"runners",id);
    }
}
