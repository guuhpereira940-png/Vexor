using System.Diagnostics;
using System.Drawing;
using System.Text;
using System.Text.Json;

namespace Vexor;

internal static class Program
{
    [STAThread]
    static void Main()
    {
        ApplicationConfiguration.Initialize(); Application.SetColorMode(SystemColorMode.Dark);
        Application.Run(new Studio());
    }
}

sealed partial class Studio : Form
{
    static readonly Color Bg = Crystal.Background, PanelBg = Crystal.Surface, Ink = Crystal.Text, Muted = Crystal.Muted, Accent = Color.FromArgb(232,232,232);
    readonly string state = VexorPaths.StateRoot;
    readonly string root = VexorPaths.RuntimeRoot(RuntimeCatalog.LarpCity.Id);
    readonly TextBox game = new(), runner = new(); readonly RichTextBox log = new();
    readonly GlassSelect console = new(), fps = new(), budget = new();
    readonly CheckBox dred = new(), intro = new(), directLaunch = new();
    readonly Label status = new(), version = new(), disk = new();
    readonly Button play = new GlassButton(), browseGame = new GlassButton(), browseRunner = new GlassButton();
    readonly System.Windows.Forms.Timer timer = new() { Interval = 1200 };
    Process? process;
    StreamWriter? writer;
    readonly object gate = new();
    string? sessionLog;
    bool running;
    record Preferences(string Game, string Runner, string Console, string Fps, string Budget, bool Dred, bool Intro, bool DirectLaunch=false);
    string DefaultGame => "";
    string DefaultRunner => Path.Combine(root, RuntimeCatalog.LarpCity.ExecutableRelativePath);
    string DataDir => Path.Combine(root, "data");
    string CacheDir => Path.Combine(root, "cache");
    string PrefPath => Path.Combine(state,"preferences.json");

    readonly Panel host=new BufferedPanel();
    readonly Dictionary<string,Panel> pages=new();
    readonly Label gpuValue=new(), vramValue=new(), heapValue=new(), subtitle=new();
    public Studio()
    {
        Text="VEXOR — Universal Runtime Manager"; Icon=System.Drawing.Icon.ExtractAssociatedIcon(Application.ExecutablePath);
        ClientSize=new Size(1160,790); MinimumSize=new Size(940,760);
        StartPosition=FormStartPosition.CenterScreen; BackColor=Bg; ForeColor=Ink;
        Font=new Font("Segoe UI",10);
        SetStyle(ControlStyles.OptimizedDoubleBuffer|ControlStyles.AllPaintingInWmPaint|ControlStyles.ResizeRedraw,true);
        LoadLanguage();SuspendLayout();BuildShell();
        SetupCombo(console,new[]{"Series S","Series X"});console.AccessibleName=T("Perfil de console","Console profile");SetupCombo(fps,new[]{"30","40","60"});fps.AccessibleName=T("FPS alvo","Target FPS");SetupCombo(budget,new[]{"default","2000"});budget.AccessibleName="Stream Budget";
        dred.Text=T("Ativar diagnóstico DRED","Enable DRED diagnostics");dred.Checked=true;dred.AutoSize=true;intro.Text=T("Manter vídeo de introdução","Keep intro video");intro.AutoSize=true;
        BuildDashboard();BuildPages();BuildManagementPage();BuildPerformancePage();BuildCatalog();LoadPreferences();LoadCover();
        console.SelectedIndexChanged+=(_,_)=>RefreshInfo();
        ShowPage("home");ResumeLayout(true);RefreshInfo();RefreshHardware();Shown+=(_,_)=>{CheckReleases();RefreshDashboard();};
        timer.Tick+=(_,_)=>{if(WindowState==FormWindowState.Minimized)return;RefreshInfo();if(running&&!directLaunch.Checked&&currentPage=="diagnostics")RefreshLog();};timer.Start();
        FormClosing+=(_,e)=>{if(running||managementBusy){e.Cancel=true;MessageBox.Show(this,T("Aguarde a operação ativa ou encerre o jogo.","Wait for the active operation or close the game."),T("Sessão ativa","Active session"));}else SavePreferences();};
    }
    void LoadCover(){}
    void Round(Control c,int r=10)
    {
        void Update(){if(c.Width<4||c.Height<4)return;int d=Math.Min(r*2,Math.Min(c.Width-1,c.Height-1));using var p=new System.Drawing.Drawing2D.GraphicsPath();p.AddArc(0,0,d,d,180,90);p.AddArc(c.Width-d-1,0,d,d,270,90);p.AddArc(c.Width-d-1,c.Height-d-1,d,d,0,90);p.AddArc(0,c.Height-d-1,d,d,90,90);p.CloseFigure();var old=c.Region;c.Region=new Region(p);old?.Dispose();}
        c.SizeChanged+=(_,_)=>Update();Update();
    }
    Button Nav(string label,Action action,bool primary=false)
    {
        var b=new GlassButton{Text=label,Primary=primary,Dock=DockStyle.Fill,Margin=new Padding(0,3,0,5),AccessibleName=label};
        b.Click+=(_,_)=>{try{action();}catch(Exception ex){MessageBox.Show(this,ex.Message);}};return b;
    }
    TableLayoutPanel Page(string name,params float[] rows)
    {
        var p=new BufferedPanel{Dock=DockStyle.Fill,Visible=false,BackColor=Bg};host.Controls.Add(p);pages[name]=p;
        var t=new BufferedTable{Dock=DockStyle.Fill,ColumnCount=1,RowCount=rows.Length,Margin=new Padding(0),Tag=name,BackColor=Bg};
        foreach(var n in rows)t.RowStyles.Add(n<0?new RowStyle(SizeType.Percent,-n):new RowStyle(SizeType.Absolute,n));
        p.Controls.Add(t);return t;
    }
    string? currentPage;
    void ShowPage(string name)
    {
        if(currentPage!=name)
        {
            host.SuspendLayout();
            try{
                var next=pages[name];
                next.BringToFront();next.Visible=true;
                if(currentPage!=null)pages[currentPage].Visible=false;
                currentPage=name;
                MarkNavigation(name);
            }finally{host.ResumeLayout(true);}
        }
        RefreshInfo();if(name=="home")RefreshDashboard();if(name=="catalog")RefreshCatalog();if(name=="diagnostics"&&running)RefreshLog();
    }
    Label Txt(string text,float size=10,bool bold=false,Color? color=null)=>new BufferedLabel(){Text=text,Font=new Font(bold?"Segoe UI Semibold":"Segoe UI",size),ForeColor=color??Ink,Dock=DockStyle.Fill,TextAlign=ContentAlignment.MiddleLeft,Margin=new Padding(0)};
    void Heading(TableLayoutPanel t,string title)
    {
        var h=new BufferedTable{Dock=DockStyle.Fill,ColumnCount=2,Margin=new Padding(0,0,0,10),BackColor=Bg};
        string? parent=(t.Tag as string) switch{"selfupdate"=>"management",_=>null};
        h.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute,parent==null?0:44));h.ColumnStyles.Add(new ColumnStyle(SizeType.Percent,100));
        if(parent!=null){var back=new GlassButton{Glyph="\uE72B",Quiet=true,Dock=DockStyle.Fill,Margin=new Padding(0,7,8,7),AccessibleName=T("Retornar à seção anterior","Return to previous section")};hints.SetToolTip(back,T("Retornar","Back"));back.Click+=(_,_)=>ShowPage(parent);h.Controls.Add(back,0,0);}
        h.Controls.Add(Txt(title,25,true),1,0);t.Controls.Add(h,0,0);
    }
    Control SettingRow(string title,string detail,Control input)
    {
        var p=new BufferedTable{Dock=DockStyle.Fill,ColumnCount=2,RowCount=2,BackColor=Color.Transparent,Padding=Padding.Empty,Margin=Padding.Empty};
        p.ColumnStyles.Add(new ColumnStyle(SizeType.Percent,70));p.ColumnStyles.Add(new ColumnStyle(SizeType.Percent,30));p.RowStyles.Add(new RowStyle(SizeType.Percent,50));p.RowStyles.Add(new RowStyle(SizeType.Percent,50));p.Controls.Add(Txt(title,11,true),0,0);p.Controls.Add(Txt(detail,9,false,Muted),0,1);input.Dock=DockStyle.Fill;input.Margin=new Padding(8,5,0,5);p.Controls.Add(input,1,0);p.SetRowSpan(input,2);return Surface(p,new Padding(16,10,16,10),new Padding(0,0,0,8));
    }
    void BuildPages()
    {
        var g=Page("graphics",65,90,90,90,42,55,-100);Heading(g,T("Gráficos","Graphics"));g.Controls.Add(SettingRow(T("Perfil de console","Console profile"),T("Series S reduz a carga gráfica.","Series S reduces graphics load."),console),0,1);g.Controls.Add(SettingRow(T("FPS alvo","Target FPS"),T("Limite nativo do runner.","Runtime frame limit."),fps),0,2);g.Controls.Add(SettingRow("Stream Budget",T("Default mantém o orçamento do título.","Default preserves the title budget."),budget),0,3);g.Controls.Add(Txt(T("DLSS, Reflex e demais ajustes: menu F10 do Larp.","Other graphics settings: runtime menu."),10,false,Muted),0,4);g.Controls.Add(ActionRight(Nav(T("Salvar configurações","Save settings"),()=>{SavePreferences();status.Text=T("Configurações salvas","Settings saved");ShowPage("home");},true)),0,5);
        var d=Page("diagnostics",65,44,-100,50,24);Heading(d,T("Diagnóstico","Diagnostics"));
        dred.Dock=DockStyle.Fill;dred.ForeColor=Ink;d.Controls.Add(dred,0,1);
        log.Multiline=true;log.ReadOnly=true;log.ScrollBars=RichTextBoxScrollBars.None;log.WordWrap=true;log.Dock=DockStyle.Fill;log.BackColor=PanelBg;log.ForeColor=Ink;log.Font=new Font("Consolas",10);log.BorderStyle=BorderStyle.None;log.Text=T("Nenhuma sessão iniciada.","No session started.");d.Controls.Add(LogSurface(),0,2);
        d.Controls.Add(Actions(Nav(T("Abrir logs","Open logs"),()=>OpenFolder(Path.Combine(state,"logs"))),Nav(T("Registro de crashes","Crash log"),()=>{var id=CurrentTitleId();var f=id==null?"":Path.Combine(DataDir,id,"crashes.log");if(File.Exists(f))Process.Start(new ProcessStartInfo("notepad.exe","\""+f+"\""){UseShellExecute=true});else MessageBox.Show(this,T("Nenhum crash registrado.","No crashes recorded."));})),0,3);
        d.Controls.Add(Txt(T("Logs locais • linhas longas são quebradas para facilitar a leitura.","Local logs • long lines wrap for readability."),9,false,Muted),0,4);
        var r=Page("runners",65,160,132,110,-100);Heading(r,"Runtimes");
        var runtimeBody=Grid(1,2);
        version.Dock=DockStyle.Fill;version.ForeColor=Ink;version.Font=new Font("Segoe UI Semibold",16);runtimeBody.Controls.Add(version,0,0);
        runtimeBody.Controls.Add(Actions(Nav(T("Releases oficiais","Official releases"),()=>OpenLink("https://github.com/larpcity/larp/releases")),Nav(T("Gerenciar runtime","Manage runtime"),()=>{ShowPage("management");RefreshManagement();},true)),0,1);
        r.Controls.Add(SectionCard("LarpCity",T("Runtime integrado • instalação local","Integrated runtime • local installation"),runtimeBody),0,1);
        r.Controls.Add(SectionCard(T("Armazenamento","Storage"),T("Dados mantidos no diretório independente do VEXOR.","Data stays in VEXOR's independent directory."),Actions(Nav(T("Dados e saves","Data and saves"),()=>OpenFolder(DataDir)),Nav(T("Cache de shaders","Shader cache"),()=>OpenFolder(CacheDir)))),0,2);
        r.Controls.Add(SectionCard(T("Catálogo","Catalog"),T("A integração de outros runtimes ainda está em desenvolvimento.","Additional runtime adapters are in development."),Txt(T("Nenhum outro runtime disponível nesta versão.","Other runtime adapters are not yet available."),10,false,Muted)),0,3);
        var s=Page("settings",65,86,86,50,50,90,55,-100);Heading(s,T("Configurações","Settings"));s.Controls.Add(PathRow(T("Executável do jogo","Game executable"),game,browseGame,()=>{Browse(game,T("Executável|*.exe","Executable|*.exe"));LoadCover();}),0,1);s.Controls.Add(PathRow(T("Executável do Larp","Runtime executable"),runner,browseRunner,()=>{Browse(runner,"Larp|larp.exe");RefreshHardware();}),0,2);intro.Dock=DockStyle.Fill;s.Controls.Add(intro,0,3);directLaunch.Text=T("Executar aplicativo local diretamente (sem runtime)","Launch local application directly (no runtime)");directLaunch.Dock=DockStyle.Fill;directLaunch.CheckedChanged+=(_,_)=>RefreshInfo();s.Controls.Add(directLaunch,0,4);s.Controls.Add(LanguageRow(),0,5);s.Controls.Add(ActionRight(Nav(T("Salvar preferências","Save preferences"),()=>{SavePreferences();ShowPage("home");},true)),0,6);
    }
    async void RefreshHardware()
    {
        var selected=runner.Text;
        try{var vals=await Task.Run(()=>{
            string Query(string exe,params string[] args){try{var si=new ProcessStartInfo(exe){UseShellExecute=false,RedirectStandardOutput=true,RedirectStandardError=true,CreateNoWindow=true};foreach(var a in args)si.ArgumentList.Add(a);using var p=Process.Start(si);if(p==null)return "";var o=p.StandardOutput.ReadToEndAsync();var e=p.StandardError.ReadToEndAsync();if(!p.WaitForExit(5000)){p.Kill();return "";}return o.GetAwaiter().GetResult()+" "+e.GetAwaiter().GetResult();}catch{return "";}}
            var raw=Query("nvidia-smi","--query-gpu=name,memory.total","--format=csv,noheader,nounits").Split('\n')[0].Split(',');
            var name=raw.Length>=2?raw[0].Trim().Replace("NVIDIA GeForce ",""):T("Indisponível","Unavailable");var mem=raw.Length>=2&&double.TryParse(raw[1].Trim(),out var mb)?$"{mb/1024:0.#} GB":T("Indisponível","Unavailable");
            if(name==T("Indisponível","Unavailable")){var fallback=Query("powershell.exe","-NoProfile","-Command","(Get-CimInstance Win32_VideoController | Where-Object {$_.Name -match 'AMD|Radeon|NVIDIA'} | Select-Object -First 1 -ExpandProperty Name)").Trim();if(!string.IsNullOrWhiteSpace(fallback))name=fallback;} var heap=T("Não verificado","Not verified");if(string.Equals(selected,DefaultRunner,StringComparison.OrdinalIgnoreCase)&&File.Exists(selected)){var m=System.Text.RegularExpressions.Regex.Match(Query(selected,"nv-profile"),@"shader heap (?:not set \(the driver's )?(\d+) MiB");if(m.Success)heap=m.Groups[1].Value+" MiB";}return(name,mem,heap);
        });if(!IsDisposed){gpuValue.Text=vals.name;vramValue.Text=vals.mem;heapValue.Text=vals.heap;RefreshManagement();}}catch{}
    }


    Control PathRow(string label,TextBox input,Button button,Action action)
    {
        var box=new BufferedTable { Dock=DockStyle.Fill, BackColor=Color.Transparent, Padding=Padding.Empty, ColumnCount=2, RowCount=2, Margin=new Padding(0,0,0,8) };
        box.ColumnStyles.Add(new ColumnStyle(SizeType.Percent,100)); box.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute,100));
        box.RowStyles.Add(new RowStyle(SizeType.Absolute,24)); box.RowStyles.Add(new RowStyle(SizeType.Percent,100));
        var l=new Label{Text=label, ForeColor=Muted, Dock=DockStyle.Fill}; box.Controls.Add(l,0,0); box.SetColumnSpan(l,2);
        input.Dock=DockStyle.Fill; input.BackColor=Bg; input.ForeColor=Ink; input.BorderStyle=BorderStyle.None; box.Controls.Add(input,0,1);
        Style(button,T("Procurar","Browse"),96,false); button.Dock=DockStyle.Fill; button.Click+=(_,_)=>action(); box.Controls.Add(button,1,1); return Surface(box,new Padding(14,8,14,8),new Padding(0,0,0,8));
    }
    void SetupCombo(GlassSelect c,string[] items){c.SetChoices(items);}
    void Style(Button b,string text,int w,bool primary)
    {
        b.Text=text;b.Width=w;b.Height=40;b.FlatStyle=FlatStyle.Flat;b.FlatAppearance.BorderSize=0;b.BackColor=primary?Accent:PanelBg;b.ForeColor=primary?Bg:Ink;b.Font=new Font("Segoe UI Semibold",10);b.Margin=new Padding(0,3,0,5);
        if(b is GlassButton glass)glass.Primary=primary;
    }
    void Browse(TextBox t,string filter){using var d=new OpenFileDialog{Filter=filter,CheckFileExists=true}; if(d.ShowDialog(this)==DialogResult.OK){t.Text=d.FileName;RefreshInfo();}}
    void OpenFolder(string p){Directory.CreateDirectory(p);Process.Start(new ProcessStartInfo(p){UseShellExecute=true});}
    void OpenLink(string url)=>Process.Start(new ProcessStartInfo(url){UseShellExecute=true});
    void LoadPreferences()
    {
        game.Text=DefaultGame;runner.Text=DefaultRunner;directLaunch.Checked=!File.Exists(DefaultRunner);
        try{if(File.Exists(PrefPath)){var p=JsonSerializer.Deserialize<Preferences>(File.ReadAllText(PrefPath));if(p!=null){game.Text=p.Game;runner.Text=p.Runner;console.SelectedItem=p.Console;fps.SelectedItem=p.Fps;budget.SelectedItem=p.Budget;dred.Checked=p.Dred;intro.Checked=p.Intro;directLaunch.Checked=p.DirectLaunch;}}}catch{}
        if(console.SelectedIndex<0)console.SelectedIndex=0;if(fps.SelectedIndex<0)fps.SelectedIndex=0;if(budget.SelectedIndex<0)budget.SelectedIndex=0;
    }
    void SavePreferences(){try{Directory.CreateDirectory(state);File.WriteAllText(PrefPath,JsonSerializer.Serialize(new Preferences(game.Text,runner.Text,console.Text,fps.Text,budget.Text,dred.Checked,intro.Checked,directLaunch.Checked),new JsonSerializerOptions{WriteIndented=true}));}catch{}}
    string? CurrentTitleId(){try{var manifest=System.Xml.Linq.XDocument.Load(Path.Combine(Path.GetDirectoryName(game.Text)!,"MicrosoftGame.Config"));var id=manifest.Descendants().FirstOrDefault(x=>x.Name.LocalName=="TitleId")?.Value;if(id!=null&&System.Text.RegularExpressions.Regex.IsMatch(id,@"\A[A-Fa-f0-9]{8}\z"))return id.ToUpperInvariant();}catch{}return null;}
    static void SetTextIfChanged(Control control,string value){if(!string.Equals(control.Text,value,StringComparison.Ordinal))control.Text=value;}
    void RefreshInfo()
    {
        try{using var doc=JsonDocument.Parse(File.ReadAllText(Path.Combine(root,"runner.json")));SetTextIfChanged(version,RuntimeCatalog.LarpCity.Name+" "+doc.RootElement.GetProperty("version").GetString());}catch{SetTextIfChanged(version,T("Runner personalizado","Custom runtime"));}
        try{var d=new DriveInfo(Path.GetPathRoot(CacheDir)!);SetTextIfChanged(disk,$"{d.AvailableFreeSpace/1073741824d:F2} GiB");}catch{}
        SetTextIfChanged(subtitle,directLaunch.Checked?T("Aplicativo local selecionado","Local application selected"):(File.Exists(DefaultRunner)?T("Instalado · ","Installed · "):T("Não instalado · ","Not installed · "))+version.Text+" · "+console.Text);
        bool enabled=!running&&!managementBusy&&File.Exists(game.Text)&&(directLaunch.Checked||File.Exists(runner.Text));
        if(play.Enabled!=enabled)play.Enabled=enabled;
        SetTextIfChanged(play,running?T("Em execução","Running"):T("▶  Jogar","▶  Play"));
    }
    void LaunchLocal()
    {
        try{
            if(!File.Exists(game.Text)||!Path.GetExtension(game.Text).Equals(".exe",StringComparison.OrdinalIgnoreCase))throw new InvalidOperationException(T("Selecione um executável local autorizado.","Select an authorized local executable."));
            SavePreferences();var path=Path.GetFullPath(game.Text);
            var p=new Process{StartInfo=new ProcessStartInfo(path){UseShellExecute=false,WorkingDirectory=Path.GetDirectoryName(path)!},EnableRaisingEvents=true};
            p.Exited+=(_,_)=>{if(!IsDisposed&&IsHandleCreated)BeginInvoke((Action)(()=>{running=false;p.Dispose();RefreshInfo();status.Text=T("Aplicativo encerrado.","Application closed.");}));};
            running=true;if(!p.Start()){running=false;p.Dispose();throw new InvalidOperationException("Launch failed.");}status.Text=T("Aplicativo em execução.","Application running.");RefreshInfo();
        }catch(Exception ex){running=false;RefreshInfo();MessageBox.Show(this,ex.Message);}
    }
    void Launch()
    {
        if(running||managementBusy)return;
        if(directLaunch.Checked){LaunchLocal();return;}
        try
        {
            if(Process.GetProcessesByName("larp").Length>0)throw new InvalidOperationException("Já existe uma sessão do Larp em execução.");
            if(!File.Exists(game.Text)||!File.Exists(runner.Text))throw new FileNotFoundException("Verifique os executáveis.");
            SavePreferences();Directory.CreateDirectory(CacheDir);Directory.CreateDirectory(DataDir);
            var logs=Path.Combine(state,"logs");Directory.CreateDirectory(logs);
            sessionLog=Path.Combine(logs,DateTime.Now.ToString("yyyyMMdd-HHmmss-fff")+".log");
            var bin=Path.GetDirectoryName(runner.Text)!;
            var info=new ProcessStartInfo(runner.Text){UseShellExecute=false,WorkingDirectory=Path.GetDirectoryName(bin)!,RedirectStandardOutput=true,RedirectStandardError=true,CreateNoWindow=true};
            foreach(var k in info.Environment.Keys.Where(k=>k.StartsWith("LARP_",StringComparison.OrdinalIgnoreCase)).ToArray())info.Environment.Remove(k);
            info.Environment["LARP_CACHE_DIR"]=CacheDir;info.Environment["LARP_DATA_DIR"]=DataDir;
            info.Environment["LARP_CONTROLS_INI"]=Path.Combine(root,"controls.ini");
            info.Environment["LARP_FRAME_RATE"]=fps.Text;info.Environment["LARP_DLSS_PATH"]=Path.Combine(bin,"dlss");info.Environment["LARP_FSR_PATH"]=Path.Combine(bin,"fsr");
            info.Environment["LARP_DS_TRIGGERS"]="1";info.Environment["LARP_PROMPTS"]="auto";
            if(dred.Checked)info.Environment["LARP_D3D12_DRED"]="1";
            info.ArgumentList.Add("run");info.ArgumentList.Add(game.Text);info.ArgumentList.Add("--execute");
            if(console.Text=="Series S"){info.ArgumentList.Add("--console");info.ArgumentList.Add("series-s");}
            if(budget.Text!="default"){info.ArgumentList.Add("--stream-budget");info.ArgumentList.Add(budget.Text);}
            info.ArgumentList.Add("--");if(!intro.Checked)info.ArgumentList.Add("-skipToIIS");
            writer=new StreamWriter(sessionLog,false,new UTF8Encoding(false)){AutoFlush=true};
            WriteLine($"Vexor | {DateTime.Now:O} | {console.Text} | {fps.Text} FPS | DRED={dred.Checked}");
            process=new Process{StartInfo=info,EnableRaisingEvents=true};
            process.OutputDataReceived+=(_,e)=>{if(e.Data!=null)WriteLine(e.Data);};
            process.ErrorDataReceived+=(_,e)=>{if(e.Data!=null)WriteLine(e.Data);};
            process.Exited+=(_,_)=>{var p=process; if(p==null)return; System.Threading.Tasks.Task.Run(()=>{try{p.WaitForExit();int code=p.ExitCode;WriteLine($"Exit: 0x{unchecked((uint)code):X8}");lock(gate){writer?.Dispose();writer=null;}if(!IsDisposed)BeginInvoke((Action)(()=>Finish(code)));}catch{}});};
            running=true; if(!process.Start())throw new InvalidOperationException("Falha ao iniciar Larp."); process.BeginOutputReadLine();process.BeginErrorReadLine();
            status.Text="Em execução — a primeira compilação pode demorar.";log.Clear();RefreshInfo();
        }
        catch(Exception ex){running=false;lock(gate){writer?.Dispose();writer=null;}status.Text="Erro: "+ex.Message;MessageBox.Show(this,ex.Message);RefreshInfo();}
    }
    void WriteLine(string s){lock(gate){writer?.WriteLine(s);}}
    void RefreshLog(){try{if(sessionLog==null)return;using var f=new FileStream(sessionLog,FileMode.Open,FileAccess.Read,FileShare.ReadWrite);if(f.Length>65536)f.Seek(-65536,SeekOrigin.End);using var r=new StreamReader(f);var t=r.ReadToEnd();if(log.Text!=t){log.Text=t;log.SelectionStart=log.TextLength;log.ScrollToCaret();UpdateLogScroll();}}catch{}}
    void Finish(int code){running=false;RefreshLog();status.Text=code==0?"Sessão encerrada normalmente.":$"Sessão encerrada: 0x{unchecked((uint)code):X8}. Consulte Logs.";process?.Dispose();process=null;RefreshInfo();RefreshDashboard();}
}
