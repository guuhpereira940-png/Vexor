using System.Diagnostics;
using System.Reflection;
using System.Security.Cryptography;
using System.Runtime.InteropServices;
namespace Vexor;

internal static class DesktopInstaller
{
    internal static bool Requested(string[] args)=>args.Contains("--install")||(Path.GetFileNameWithoutExtension(Environment.ProcessPath)??"").StartsWith("Vexor-Setup",StringComparison.OrdinalIgnoreCase);
    internal static void Run()
    {
        bool pt=System.Globalization.CultureInfo.CurrentUICulture.TwoLetterISOLanguageName=="pt";
        string T(string p,string e)=>pt?p:e;
        try{
            var source=Environment.ProcessPath??throw new IOException("Missing executable.");
            if(!Path.GetFileName(source).StartsWith("Vexor-Setup",StringComparison.OrdinalIgnoreCase)&&!string.Equals(Path.GetFileName(source),"Vexor.exe",StringComparison.OrdinalIgnoreCase))throw new IOException("Invalid installer executable.");
            #pragma warning disable IL3000 // Intentionally distinguish a single-file bundle from a framework-dependent build.
            if(!string.Equals(Assembly.GetExecutingAssembly().Location,"",StringComparison.Ordinal))throw new IOException("Installer requires the self-contained single-file release.");
            #pragma warning restore IL3000
            var target=Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),"Programs","Vexor");
            var exe=Path.Combine(target,"Vexor.exe");
            if(string.Equals(source,exe,StringComparison.OrdinalIgnoreCase)){MessageBox.Show(T("O VEXOR já está instalado.","VEXOR is already installed."),"VEXOR");return;}
            if(MessageBox.Show(T("Instalar VEXOR para este usuário? Seus jogos e configurações serão preservados. Nenhum runtime de terceiros será instalado.","Install VEXOR for this user? Your games and settings will be preserved. No third-party runtime will be installed."),"VEXOR",MessageBoxButtons.OKCancel,MessageBoxIcon.Information)!=DialogResult.OK)return;
            if(Process.GetProcessesByName("Vexor").Any(p=>{using(p)return p.Id!=Environment.ProcessId;}))throw new IOException(T("Encerre o VEXOR antes de instalar.","Close VEXOR before installing."));
            Directory.CreateDirectory(target);
            string incoming=exe+"."+Guid.NewGuid().ToString("N")+".tmp";
            string? backup=null;
            try{
                File.Copy(source,incoming,false);
                byte[] Hash(string path){using var f=File.OpenRead(path);return SHA256.HashData(f);}
                if(!CryptographicOperations.FixedTimeEquals(Hash(source),Hash(incoming)))throw new IOException("Copy hash mismatch.");
                if(File.Exists(exe)){backup=exe+".previous-"+Guid.NewGuid().ToString("N");File.Replace(incoming,exe,backup);}
                else File.Move(incoming,exe);
            }finally{if(File.Exists(incoming))File.Delete(incoming);}
            var licenseDir=Path.Combine(target,"Licenses");Directory.CreateDirectory(licenseDir);var assembly=Assembly.GetExecutingAssembly();foreach(var resource in assembly.GetManifestResourceNames().Where(x=>x.StartsWith("Vexor.Licenses.",StringComparison.Ordinal))){using var input=assembly.GetManifestResourceStream(resource)!;using var output=File.Create(Path.Combine(licenseDir,resource["Vexor.Licenses.".Length..]));input.CopyTo(output);}
            var start=Environment.GetFolderPath(Environment.SpecialFolder.Programs);
            Directory.CreateDirectory(start);
            var type=Type.GetTypeFromProgID("WScript.Shell")??throw new IOException("Windows shortcut service unavailable.");
            dynamic shell=Activator.CreateInstance(type)!;dynamic link=shell.CreateShortcut(Path.Combine(start,"VEXOR.lnk"));
            link.TargetPath=exe;link.WorkingDirectory=target;link.IconLocation=exe+",0";link.Description="VEXOR - Game launcher";link.Save();
            if(MessageBox.Show(T("Instalação concluída. Abrir VEXOR agora?","Installation complete. Open VEXOR now?"),"VEXOR",MessageBoxButtons.YesNo,MessageBoxIcon.Information)==DialogResult.Yes)
                Process.Start(new ProcessStartInfo(exe){UseShellExecute=true,WorkingDirectory=target});
        }catch(Exception ex){MessageBox.Show(T("Não foi possível concluir a instalação: ","Installation could not be completed: ")+ex.Message,"VEXOR",MessageBoxButtons.OK,MessageBoxIcon.Error);}
    }
}
