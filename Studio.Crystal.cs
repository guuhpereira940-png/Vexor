using System.Runtime.InteropServices;
using System.Drawing.Drawing2D;
namespace Vexor;

sealed partial class Studio
{
    readonly Dictionary<string,GlassButton> navItems=new();
    readonly ToolTip hints=new(){InitialDelay=450,AutoPopDelay=5000};
    readonly Label recentFps=new(),recentInfo=new(),recentGpu=new(),recentWindows=new(),recentState=new();
    readonly GlassScroll logScroll=new(),historyScroll=new();
    bool dashboardLoading; PerformanceReport? dashboardReport; readonly Panel dashboardChart=new BufferedPanel();
    string? dashboardLoadedFile;
    [DllImport("user32.dll", CharSet=CharSet.Auto)]
    static extern IntPtr SendMessage(IntPtr hwnd,int msg,IntPtr wParam,IntPtr lParam);

    // Compose child HWND painting as a single frame during window transitions.
    // Do not disable global Windows animations or modify system settings.
    protected override CreateParams CreateParams
    {
        get
        {
            var p=base.CreateParams;
            p.ExStyle |= 0x02000000; // WS_EX_COMPOSITED
            return p;
        }
    }
    protected override void OnResize(EventArgs e)
    {
        base.OnResize(e);
        if(WindowState!=FormWindowState.Minimized&&IsHandleCreated&&!IsDisposed)
            Invalidate(true);
    }
    [DllImport("dwmapi.dll")]
    static extern int DwmSetWindowAttribute(IntPtr hwnd,int attribute,ref int value,int size);
    protected override void OnHandleCreated(EventArgs e)
    {
        base.OnHandleCreated(e);
        if(OperatingSystem.IsWindowsVersionAtLeast(10,0,22000))
        {
            int caption=0x00111111,text=0x00eeeeee,border=unchecked((int)0xfffffffe);
            DwmSetWindowAttribute(Handle,35,ref caption,4);
            DwmSetWindowAttribute(Handle,36,ref text,4);
            DwmSetWindowAttribute(Handle,34,ref border,4);
        }
    }
    Control SectionCard(string title,string detail,Control body,int headerHeight=34)
    {
        var table=new BufferedTable{ColumnCount=1,RowCount=3,Dock=DockStyle.Fill,Margin=Padding.Empty,BackColor=Color.Transparent};
        table.ColumnStyles.Add(new ColumnStyle(SizeType.Percent,100));
        table.RowStyles.Add(new RowStyle(SizeType.Absolute,headerHeight));table.RowStyles.Add(new RowStyle(SizeType.Absolute,detail.Length==0?0:28));table.RowStyles.Add(new RowStyle(SizeType.Percent,100));
        table.Controls.Add(Txt(title,15,true),0,0);
        if(detail.Length>0)table.Controls.Add(Txt(detail,9,false,Muted),0,1);
        body.Dock=DockStyle.Fill;body.Margin=Padding.Empty;table.Controls.Add(body,0,2);
        return Surface(table,new Padding(16,10,16,10),new Padding(0,0,0,10));
    }
    Control Actions(params Button[] buttons)
    {
        var g=Grid(buttons.Length,1);
        for(int i=0;i<buttons.Length;i++){buttons[i].Dock=DockStyle.Fill;buttons[i].Margin=new Padding(i==0?0:4,4,i==buttons.Length-1?0:4,4);g.Controls.Add(buttons[i],i,0);}
        return g;
    }
    void BuildShell()
    {
        var shell=new BufferedTable{Dock=DockStyle.Fill,ColumnCount=2,RowCount=1,Margin=Padding.Empty,Padding=Padding.Empty,BackColor=Bg};
        shell.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute,192));shell.ColumnStyles.Add(new ColumnStyle(SizeType.Percent,100));shell.RowStyles.Add(new RowStyle(SizeType.Percent,100));Controls.Add(shell);
        var rail=new BufferedTable{Dock=DockStyle.Fill,ColumnCount=1,RowCount=12,Margin=Padding.Empty,Padding=new Padding(14,18,14,12),BackColor=Color.FromArgb(17,17,17)};
        rail.ColumnStyles.Add(new ColumnStyle(SizeType.Percent,100));
        foreach(var h in new float[]{72,28,46,46,46,46,28,46,46,46,-100,44})rail.RowStyles.Add(h<0?new RowStyle(SizeType.Percent,-h):new RowStyle(SizeType.Absolute,h));
        var logo=new BufferedPanel{Dock=DockStyle.Fill,Margin=new Padding(2,0,0,8),BackColor=rail.BackColor};
        logo.Paint+=(_,e)=>{
            e.Graphics.SmoothingMode=SmoothingMode.AntiAlias;using var b=new SolidBrush(Ink);
            e.Graphics.FillPolygon(b,new PointF[]{new(4,12),new(12,12),new(22,32),new(32,12),new(40,12),new(22,46)});
            e.Graphics.FillPolygon(b,new PointF[]{new(19,12),new(25,12),new(22,19)});
            using var title=new Font("Segoe UI Semibold",19);using var sub=new Font("Segoe UI",8);
            TextRenderer.DrawText(e.Graphics,"VEXOR",title,new Point(49,10),Ink,TextFormatFlags.NoPadding);
            TextRenderer.DrawText(e.Graphics,"Runtime manager",sub,new Point(51,39),Muted,TextFormatFlags.NoPadding);
        };
        rail.Controls.Add(logo,0,0);
        rail.Controls.Add(Txt(T("  ESPAÇO DE TRABALHO","  WORKSPACE"),8,true,Muted),0,1);
        void Add(string page,string label,string glyph,int row,Action? action=null)
        {
            var b=new GlassButton{Text=label,Glyph=glyph,Quiet=true,LeftAligned=true,Dock=DockStyle.Fill,Margin=new Padding(0,2,0,2),AccessibleName=label};
            b.Click+=(_,_)=>{try{if(action!=null)action();else ShowPage(page);}catch(Exception ex){MessageBox.Show(this,ex.Message);}};
            navItems.Add(page,b);rail.Controls.Add(b,0,row);
        }
        Add("home",T("Visão geral","Overview"),"\uE80F",2);
        Add("graphics",T("Gráficos","Graphics"),"\uE7F4",3);
        Add("performance",T("Laboratório","Lab"),"\uE9D9",4,OpenPerformance);
        Add("diagnostics",T("Diagnóstico","Diagnostics"),"\uE7BA",5);
        rail.Controls.Add(Txt(T("  SISTEMA","  SYSTEM"),8,true,Muted),0,6);
        Add("runners",T("Runtimes","Runtimes"),"\uE7FC",7);
        Add("management",T("Atualizações","Updates"),"\uE895",8,()=>{ShowPage("management");RefreshManagement();});
        Add("settings",T("Preferências","Preferences"),"\uE713",9);
        rail.Controls.Add(Txt("  VEXOR   /   "+StudioVersion,8,false,Muted),0,11);
        shell.Controls.Add(rail,0,0);
        host.Dock=DockStyle.Fill;host.Margin=Padding.Empty;host.BackColor=Bg;
        host.Resize+=(_,_)=>{int side=Math.Max(0,(host.Width-1260)/2);var p=new Padding(24+side,20,24+side,20);if(host.Padding!=p)host.Padding=p;};
        shell.Controls.Add(host,1,0);
    }
    void MarkNavigation(string page)
    {
        var active=page=="selfupdate"?"management":page;
        foreach(var pair in navItems){bool selected=pair.Key==active;if(pair.Value.Selected!=selected){pair.Value.Selected=selected;pair.Value.Invalidate();}}
    }
    GlassSurface Surface(Control child,Padding padding,Padding margin)
    {
        var p=new GlassSurface{Dock=DockStyle.Fill,Padding=padding,Margin=margin};
        child.Dock=DockStyle.Fill;child.BackColor=Color.Transparent;p.Controls.Add(child);return p;
    }
    TableLayoutPanel Grid(int columns,int rows)
    {
        var g=new BufferedTable{ColumnCount=columns,RowCount=rows,Margin=Padding.Empty,BackColor=Color.Transparent,Dock=DockStyle.Fill};
        for(int i=0;i<columns;i++)g.ColumnStyles.Add(new ColumnStyle(SizeType.Percent,100f/columns));
        for(int i=0;i<rows;i++)g.RowStyles.Add(new RowStyle(SizeType.Percent,100f/rows));return g;
    }
    Control MetricCard(string title,Label value,string glyph)
    {
        var g=new BufferedTable{ColumnCount=1,RowCount=3,Margin=Padding.Empty,BackColor=Color.Transparent,Dock=DockStyle.Fill};
        g.RowStyles.Add(new RowStyle(SizeType.Absolute,24));g.RowStyles.Add(new RowStyle(SizeType.Percent,100));g.RowStyles.Add(new RowStyle(SizeType.Absolute,20));
        var icon=Txt(glyph,12,false,Muted);icon.Font=new Font("Segoe MDL2 Assets",12);g.Controls.Add(icon,0,0);
        value.Dock=DockStyle.Fill;value.Font=new Font("Segoe UI Semibold",16);value.ForeColor=Ink;value.AutoEllipsis=true;value.TextAlign=ContentAlignment.MiddleLeft;value.Margin=Padding.Empty;
        g.Controls.Add(value,0,1);g.Controls.Add(Txt(title,9,false,Muted),0,2);
        return Surface(g,new Padding(14,9,14,9),new Padding(0,0,8,8));
    }
    void BuildDashboard()
    {
        var t=Page("home",70,116,32,100,32,116,44,-100,25);
        var title=Grid(1,2);title.Controls.Add(Txt(T("Visão geral","Overview"),25,true),0,0);title.Controls.Add(Txt(T("Gerencie seus runtimes e acompanhe a atividade do sistema.","Manage your games and monitor system activity."),10,false,Muted),0,1);t.Controls.Add(title,0,0);
        var runtime=new BufferedTable{ColumnCount=2,RowCount=3,BackColor=Color.Transparent,Margin=Padding.Empty,Dock=DockStyle.Fill};
        runtime.ColumnStyles.Add(new ColumnStyle(SizeType.Percent,100));runtime.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute,164));
        runtime.RowStyles.Add(new RowStyle(SizeType.Absolute,24));runtime.RowStyles.Add(new RowStyle(SizeType.Percent,100));runtime.RowStyles.Add(new RowStyle(SizeType.Absolute,24));
        runtime.Controls.Add(Txt(T("BIBLIOTECA LOCAL","LOCAL LIBRARY"),9,true,Muted),0,0);runtime.Controls.Add(Txt(T("Iniciar jogo","Launch game"),23,true),0,1);
        subtitle.Dock=DockStyle.Fill;subtitle.ForeColor=Muted;subtitle.Font=new Font("Segoe UI",10);subtitle.AutoEllipsis=true;runtime.Controls.Add(subtitle,0,2);
        Style(play,T("Jogar","Play"),164,true);play.Margin=new Padding(4,0,0,0);play.Dock=DockStyle.Fill;play.Click+=(_,_)=>{Launch();if(running&&!directLaunch.Checked)ShowPage("diagnostics");};runtime.Controls.Add(play,1,1);
        t.Controls.Add(Surface(runtime,new Padding(18,12,18,12),new Padding(0,0,0,8)),0,1);
        t.Controls.Add(Txt("Hardware",13,true),0,2);
        gpuValue.Text=vramValue.Text=heapValue.Text="—";disk.Text="—";
        var hardware=Grid(4,1);hardware.Controls.Add(MetricCard("GPU",gpuValue,"\uE950"),0,0);hardware.Controls.Add(MetricCard("VRAM",vramValue,"\uE964"),1,0);var systemRam=new BufferedLabel();try{systemRam.Text=(new Microsoft.VisualBasic.Devices.ComputerInfo().TotalPhysicalMemory/1073741824d).ToString("0.#")+" GB";}catch{systemRam.Text="—";}hardware.Controls.Add(MetricCard("RAM",systemRam,"\uE9F9"),2,0);hardware.Controls.Add(MetricCard(T("Espaço livre","Free storage"),disk,"\uEDA2"),3,0);t.Controls.Add(hardware,0,3);
        t.Controls.Add(Txt(T("Última sessão","Last session"),13,true),0,4);
        var recent=new BufferedTable{ColumnCount=3,RowCount=3,BackColor=Color.Transparent,Margin=Padding.Empty,Dock=DockStyle.Fill};
        recent.ColumnStyles.Add(new ColumnStyle(SizeType.Percent,45));recent.ColumnStyles.Add(new ColumnStyle(SizeType.Percent,29));recent.ColumnStyles.Add(new ColumnStyle(SizeType.Percent,26));
        recent.RowStyles.Add(new RowStyle(SizeType.Absolute,24));recent.RowStyles.Add(new RowStyle(SizeType.Percent,100));recent.RowStyles.Add(new RowStyle(SizeType.Absolute,24));
        recentInfo.Text=T("Histórico local","Local history");recentInfo.ForeColor=Muted;recentInfo.Dock=DockStyle.Fill;recent.Controls.Add(recentInfo,0,0);recent.SetColumnSpan(recentInfo,2);
        recentState.Text="—";recentState.ForeColor=Muted;recentState.Dock=DockStyle.Fill;recentState.TextAlign=ContentAlignment.MiddleRight;recent.Controls.Add(recentState,2,0);
        void Big(Label l,int c,string caption){l.Text="—";l.Font=new Font("Segoe UI Semibold",22);l.ForeColor=Ink;l.Dock=DockStyle.Fill;l.TextAlign=ContentAlignment.MiddleLeft;recent.Controls.Add(l,c,1);recent.Controls.Add(Txt(caption,9,false,Muted),c,2);}
        Big(recentFps,0,T("FPS médio por janela","Mean window FPS"));Big(recentGpu,1,T("GPU média","Mean GPU load"));Big(recentWindows,2,T("Janelas de medição","Measurement windows"));
        t.Controls.Add(Surface(recent,new Padding(18,12,18,12),new Padding(0,0,0,8)),0,5);
        var bottom=new BufferedTable{ColumnCount=2,RowCount=1,BackColor=Color.Transparent,Dock=DockStyle.Fill,Margin=Padding.Empty};
        bottom.ColumnStyles.Add(new ColumnStyle(SizeType.Percent,100));bottom.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute,175));
        bottom.Controls.Add(Txt(T("FPS por janela","FPS per window"),13,true),0,0);
        var open=Nav(T("Abrir laboratório","Open lab"),OpenPerformance);open.Margin=new Padding(0,3,0,5);bottom.Controls.Add(open,1,0);t.Controls.Add(bottom,0,6);
        dashboardChart.BackColor=PanelBg;dashboardChart.Paint+=(_,e)=>DrawDashboardChart(e.Graphics,dashboardChart.ClientRectangle);
        dashboardChart.Resize+=(_,_)=>dashboardChart.Invalidate();
        t.Controls.Add(Surface(dashboardChart,new Padding(13,8,13,8),new Padding(0,0,0,6)),0,7);
        status.Text=T("Pronto","Ready");status.ForeColor=Muted;status.Dock=DockStyle.Fill;t.Controls.Add(status,0,8);
    }
    void DrawDashboardChart(Graphics g,Rectangle r)
    {
        var data=dashboardReport?.Samples;
        if(data==null||data.Count==0){TextRenderer.DrawText(g,T("Nenhum dado observado.","No measurements available."),Font,r,Muted,TextFormatFlags.HorizontalCenter|TextFormatFlags.VerticalCenter);return;}
        if(r.Width<100||r.Height<45)return;
        g.SmoothingMode=SmoothingMode.AntiAlias;
        float left=34,top=8,width=r.Width-42,height=r.Height-28;
        double maximum=Math.Max(30,Math.Ceiling(data.Max(x=>x.Fps)/10)*10);
        using var axis=new Pen(Color.FromArgb(57,57,57));using var curve=new Pen(Color.FromArgb(220,220,220),1.6f);
        for(int i=0;i<3;i++){float y=top+height*i/2;g.DrawLine(axis,left,y,left+width,y);TextRenderer.DrawText(g,(maximum*(2-i)/2).ToString("0"),Font,new Point(0,(int)y-7),Muted);}
        var start=data[0].Time;var end=data[^1].Time;double duration=Math.Max(1,(end-start).TotalSeconds);
        PointF? prev=null;
        foreach(var sample in data){var p=new PointF(left+(float)(Math.Clamp((sample.Time-start).TotalSeconds/duration,0,1)*width),top+height-(float)(Math.Clamp(sample.Fps/maximum,0,1)*height));if(prev is PointF last)g.DrawLine(curve,last,p);else g.DrawEllipse(curve,p.X-1,p.Y-1,2,2);prev=p;}
        TextRenderer.DrawText(g,T("Janelas observadas • inclui menus e gameplay","Observed windows • includes menus and gameplay"),Font,new Rectangle((int)left,r.Height-18,(int)width,18),Muted,TextFormatFlags.VerticalCenter|TextFormatFlags.EndEllipsis);
    }
    Control ActionRight(Button b,int width=210)
    {
        var p=Grid(2,1);p.ColumnStyles[0]=new ColumnStyle(SizeType.Percent,100);p.ColumnStyles[1]=new ColumnStyle(SizeType.Absolute,width);p.Controls.Add(b,1,0);return p;
    }
    async void RefreshDashboard()
    {
        if(dashboardLoading||IsDisposed)return;dashboardLoading=true;
        try{
            var dir=Path.Combine(state,"logs");var path=Directory.Exists(dir)?Directory.EnumerateFiles(dir,"*.log").OrderByDescending(Path.GetFileName).FirstOrDefault():null;
            if(path==null){recentInfo.Text=T("Nenhuma sessão registrada","No recorded session");return;}
            if(path==dashboardLoadedFile&&!running)return;
            var report=await Task.Run(()=>PerformanceLog.Read(path));if(IsDisposed)return;
            dashboardLoadedFile=path; dashboardReport=report;dashboardChart.Invalidate();
            var name=Path.GetFileNameWithoutExtension(path);
            if(DateTime.TryParseExact(name,"yyyyMMdd-HHmmss-fff",System.Globalization.CultureInfo.InvariantCulture,System.Globalization.DateTimeStyles.None,out var at))recentInfo.Text=at.ToString("dd/MM/yyyy · HH:mm");else recentInfo.Text=name;
            recentFps.Text=report.MeanFps?.ToString("0.0")??"—";
            var gpu=report.Samples.Where(x=>x.GpuBusyPercent.HasValue).Select(x=>x.GpuBusyPercent!.Value).ToArray();
            recentGpu.Text=gpu.Length>0?gpu.Average().ToString("0")+"%":"—";
            recentWindows.Text=report.Samples.Count.ToString("N0");
            recentState.Text=report.ExitCode=="00000000"?T("Encerrada","Closed"):report.ExitCode!=null?"Saída 0x"+report.ExitCode:T("Sem encerramento","No exit recorded");
        }catch(IOException){recentInfo.Text=T("Histórico indisponível","History unavailable");}catch(UnauthorizedAccessException){recentInfo.Text=T("Acesso indisponível","Access unavailable");}finally{dashboardLoading=false;}
    }
    void UpdateLogScroll()
    {
        if(!log.IsHandleCreated||log.Height<1)return;
        int first=(int)SendMessage(log.Handle,0x00CE,IntPtr.Zero,IntPtr.Zero);
        int count=(int)SendMessage(log.Handle,0x00BA,IntPtr.Zero,IntPtr.Zero);
        int page=Math.Max(1,log.ClientSize.Height/Math.Max(1,log.Font.Height));
        logScroll.Sync(first,Math.Max(0,count-page),page);
    }
    Control LogSurface()
    {
        var p=new GlassSurface{Dock=DockStyle.Fill,Padding=new Padding(10,8,5,8),Margin=new Padding(0,0,0,8)};
        logScroll.Dock=DockStyle.Right;logScroll.BackColor=PanelBg;
        logScroll.Moved+=v=>{if(!log.IsHandleCreated)return;int current=(int)SendMessage(log.Handle,0x00CE,IntPtr.Zero,IntPtr.Zero);SendMessage(log.Handle,0x00B6,IntPtr.Zero,new IntPtr(v-current));UpdateLogScroll();};
        log.VScroll+=(_,_)=>UpdateLogScroll();log.TextChanged+=(_,_)=>UpdateLogScroll();log.Resize+=(_,_)=>UpdateLogScroll();
        log.MouseWheel+=(_,_)=>{if(log.IsHandleCreated)BeginInvoke((Action)UpdateLogScroll);};
        p.Controls.Add(log);p.Controls.Add(logScroll);logScroll.BringToFront();return p;
    }
    void UpdateHistoryScroll()
    {
        if(performanceHistory.RowCount==0){historyScroll.Sync(0,0,1);return;}
        int page=Math.Max(1,performanceHistory.DisplayedRowCount(false));
        historyScroll.Sync(Math.Max(0,performanceHistory.FirstDisplayedScrollingRowIndex),Math.Max(0,performanceHistory.RowCount-page),page);
    }
    Control HistorySurface()
    {
        var p=new GlassSurface{Dock=DockStyle.Fill,Padding=new Padding(8,8,4,8),Margin=new Padding(0,0,0,8)};
        historyScroll.Dock=DockStyle.Right;historyScroll.BackColor=PanelBg;
        historyScroll.Moved+=v=>{if(v>=0&&v<performanceHistory.RowCount)performanceHistory.FirstDisplayedScrollingRowIndex=v;};
        performanceHistory.Scroll+=(_,_)=>UpdateHistoryScroll();performanceHistory.RowsAdded+=(_,_)=>UpdateHistoryScroll();performanceHistory.RowsRemoved+=(_,_)=>UpdateHistoryScroll();performanceHistory.Resize+=(_,_)=>UpdateHistoryScroll();
        performanceHistory.MouseWheel+=(_,e)=>{if(e is HandledMouseEventArgs h)h.Handled=true;if(performanceHistory.RowCount==0)return;int page=Math.Max(1,performanceHistory.DisplayedRowCount(false));int next=Math.Clamp(Math.Max(0,performanceHistory.FirstDisplayedScrollingRowIndex)-Math.Sign(e.Delta)*3,0,Math.Max(0,performanceHistory.RowCount-page));performanceHistory.FirstDisplayedScrollingRowIndex=next;UpdateHistoryScroll();};
        historyScroll.Dock=DockStyle.Fill;historyScroll.Margin=Padding.Empty;performanceHistory.Margin=Padding.Empty;var body=new BufferedTable{Dock=DockStyle.Fill,BackColor=PanelBg,Margin=Padding.Empty,ColumnCount=2,RowCount=1};body.ColumnStyles.Add(new ColumnStyle(SizeType.Percent,100));body.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute,14));body.RowStyles.Add(new RowStyle(SizeType.Percent,100));body.Controls.Add(performanceHistory,0,0);body.Controls.Add(historyScroll,1,0);p.Controls.Add(body);return p;
    }
}
