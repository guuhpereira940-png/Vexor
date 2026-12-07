using System.Drawing.Drawing2D;
namespace Vexor;

sealed partial class Studio
{
    readonly DataGridView performanceHistory = new();
    readonly Label performanceSummary = new();
    readonly Panel performanceChart = new BufferedPanel();
    readonly Button performanceRefresh = new GlassButton();
    readonly List<(string Name, PerformanceReport Report)> performanceSessions = new();
    bool loadingPerformance;
    void BuildPerformancePage()
    {
        var t=Page("performance",65,35,205,88,-100);
        t.Controls.Add(InlineActions(Txt("Performance Lab",25,true),IconAction("\uE72C",T("Atualizar histórico","Refresh history"),null,(GlassButton)performanceRefresh)),0,0);
        t.Controls.Add(Txt(T("Histórico local · dados reportados pelo runner · menus e gameplay misturados","Local history · runtime-reported data · menus and gameplay mixed"),9,false,Muted),0,1);
        performanceHistory.Dock=DockStyle.Fill;
        performanceHistory.BackgroundColor=PanelBg; performanceHistory.GridColor=Crystal.Line; performanceHistory.BorderStyle=BorderStyle.None;performanceHistory.CellBorderStyle=DataGridViewCellBorderStyle.SingleHorizontal;performanceHistory.ColumnHeadersBorderStyle=DataGridViewHeaderBorderStyle.None;performanceHistory.RowTemplate.Height=34;performanceHistory.ColumnHeadersHeight=34;performanceHistory.ScrollBars=ScrollBars.None;
        performanceHistory.ReadOnly=true; performanceHistory.AllowUserToAddRows=false;
        performanceHistory.AllowUserToDeleteRows=false; performanceHistory.AllowUserToResizeRows=false;
        performanceHistory.RowHeadersVisible=false; performanceHistory.MultiSelect=false;
        performanceHistory.SelectionMode=DataGridViewSelectionMode.FullRowSelect;
        performanceHistory.AutoSizeColumnsMode=DataGridViewAutoSizeColumnsMode.Fill;
        performanceHistory.EnableHeadersVisualStyles=false;
        performanceHistory.ColumnHeadersDefaultCellStyle=new(){BackColor=PanelBg,ForeColor=Muted,SelectionBackColor=PanelBg,SelectionForeColor=Muted};
        performanceHistory.DefaultCellStyle=new(){BackColor=PanelBg,ForeColor=Ink,SelectionBackColor=Color.FromArgb(45,45,45),SelectionForeColor=Ink};
        performanceHistory.Columns.Add("session",T("Sessão (local)","Session (local)")); performanceHistory.Columns[0].FillWeight=180;
        performanceHistory.Columns.Add("count",T("Janelas","Windows")); performanceHistory.Columns.Add("fps",T("FPS méd.","Mean FPS"));
        performanceHistory.Columns.Add("exit",T("Saída","Exit"));
        foreach(DataGridViewColumn c in performanceHistory.Columns)c.SortMode=DataGridViewColumnSortMode.NotSortable;
        performanceHistory.SelectionChanged+=(_,_)=>UpdatePerformanceSelection();
        t.Controls.Add(HistorySurface(),0,2);
        performanceSummary.Dock=DockStyle.Fill; performanceSummary.ForeColor=Ink;
        performanceSummary.Text=T("Selecione uma sessão.","Select a session.");
        t.Controls.Add(performanceSummary,0,3);
        performanceChart.Dock=DockStyle.Fill; performanceChart.BackColor=PanelBg;
        performanceChart.Paint+=(_,e)=>DrawPerformance(e.Graphics,performanceChart.ClientRectangle);
        performanceChart.Resize+=(_,_)=>performanceChart.Invalidate();
        t.Controls.Add(Surface(performanceChart,new Padding(12),new Padding(0,0,0,8)),0,4);

        performanceRefresh.Click+=async(_,_)=>await LoadPerformanceHistory();
    }
    async void OpenPerformance()
    {
        ShowPage("performance");
        await LoadPerformanceHistory();
    }
    async Task LoadPerformanceHistory()
    {
        if(loadingPerformance)return;
        loadingPerformance=true;performanceRefresh.Enabled=false;
        performanceSummary.Text=T("Lendo sessões locais…","Reading local sessions…");
        try
        {
            var dir=Path.Combine(state,"logs");
            var result=await Task.Run(()=>{
                var reports=new List<(string,PerformanceReport)>();var failures=0;
                if(Directory.Exists(dir))
                    foreach(var file in Directory.EnumerateFiles(dir,"*.log").OrderByDescending(Path.GetFileName).Take(30))
                        try{reports.Add((Path.GetFileNameWithoutExtension(file),PerformanceLog.Read(file)));}catch(IOException){failures++;}catch(UnauthorizedAccessException){failures++;}
                return (reports,failures);
            });
            if(IsDisposed)return;
            performanceHistory.Rows.Clear();performanceSessions.Clear();performanceSessions.AddRange(result.reports);
            foreach(var item in performanceSessions)
                performanceHistory.Rows.Add(item.Name,item.Report.Samples.Count,item.Report.MeanFps?.ToString("0.0")??"—",item.Report.ExitCode is null?T("Sem registro","Not recorded"):item.Report.ExitCode=="00000000"?"Normal":"0x"+item.Report.ExitCode);
            if(performanceHistory.Rows.Count>0)performanceHistory.Rows[0].Selected=true;
            UpdatePerformanceSelection();
            if(result.failures>0)performanceSummary.Text+="\r\n"+result.failures+" arquivo(s) não puderam ser lidos.";
        }
        catch(Exception ex){if(!IsDisposed)performanceSummary.Text="Falha ao ler histórico: "+ex.Message;}
        finally{loadingPerformance=false;if(!IsDisposed)performanceRefresh.Enabled=true;}
    }
    PerformanceReport? SelectedPerformance()
    {
        var index=performanceHistory.CurrentRow?.Index??-1;
        return index>=0&&index<performanceSessions.Count?performanceSessions[index].Report:null;
    }
    void UpdatePerformanceSelection()
    {
        var r=SelectedPerformance();
        if(r==null||r.Samples.Count==0)performanceSummary.Text=T("Nenhuma janela de telemetria disponível para esta sessão.","No telemetry windows available for this session.");
        else
        {
            var gpu=r.Samples.Where(x=>x.GpuBusyPercent.HasValue).Select(x=>(double)x.GpuBusyPercent!.Value).ToArray();
            var p99=r.Samples.Where(x=>x.P99Ms.HasValue).Select(x=>x.P99Ms!.Value).ToArray();
            var vram=r.Samples.Where(x=>x.VramUsedMb.HasValue).Select(x=>x.VramUsedMb!.Value).ToArray();
            var pending=r.Samples.Where(x=>x.PendingPipelines.HasValue).Select(x=>x.PendingPipelines!.Value).ToArray();
            performanceSummary.Text=$"FPS por janela: {r.MeanFps:0.0} médio | {r.Samples.Min(x=>x.Fps):0.0} mín. | {r.Samples.Max(x=>x.Fps):0.0} máx.\r\n"
                +$"GPU média: {(gpu.Length>0?gpu.Average().ToString("0")+"%":"—")} | VRAM pico observado: {(vram.Length>0?vram.Max()+" MB":"—")}\r\n"
                +$"P99 máximo entre janelas: {(p99.Length>0?p99.Max().ToString("0.0")+" ms":"—")} | Pipelines pendentes (último registro): {(pending.Length>0?pending[^1].ToString():"—")}";
        }
        performanceChart.Invalidate();
    }
    void DrawPerformance(Graphics g,Rectangle bounds)
    {
        var r=SelectedPerformance(); if(r==null||r.Samples.Count==0||bounds.Width<120||bounds.Height<80)return;
        g.SmoothingMode=SmoothingMode.AntiAlias;
        using var label=new SolidBrush(Muted);using var axis=new Pen(Color.FromArgb(62,62,62));
        using var fpsPen=new Pen(Color.FromArgb(234,234,234),2);using var gpuPen=new Pen(Color.FromArgb(138,138,138),1.5f){DashStyle=DashStyle.Dash};
        var plot=new RectangleF(42,30,bounds.Width-86,bounds.Height-58);
        var maxFps=Math.Max(30,Math.Ceiling(r.Samples.Max(x=>x.Fps)/15)*15);
        g.DrawString(T("FPS — linha contínua   /   GPU % — linha tracejada","FPS — solid line / GPU % — dashed line"),Font,label,8,4);
        for(int i=0;i<=4;i++){float y=plot.Bottom-i*plot.Height/4;g.DrawLine(axis,plot.Left,y,plot.Right,y);g.DrawString((maxFps*i/4).ToString("0"),Font,label,3,y-7);g.DrawString((25*i).ToString()+"%",Font,label,plot.Right+3,y-7);}
        var first=r.Samples[0].Time;var duration=Math.Max(0,(r.Samples[^1].Time-first).TotalSeconds);var elapsed=Math.Max(1,duration);
        PointF? lastFps=null,lastGpu=null;
        foreach(var s in r.Samples)
        {
            float x=plot.Left+(float)(Math.Clamp((s.Time-first).TotalSeconds/elapsed,0,1)*plot.Width);
            var f=new PointF(x,plot.Bottom-(float)(s.Fps/maxFps*plot.Height));
            if(lastFps is PointF pf)g.DrawLine(fpsPen,pf,f);else g.DrawEllipse(fpsPen,f.X-2,f.Y-2,4,4);lastFps=f;
            if(s.GpuBusyPercent is int busy){var p=new PointF(x,plot.Bottom-busy*plot.Height/100);if(lastGpu is PointF pg)g.DrawLine(gpuPen,pg,p);else g.DrawEllipse(gpuPen,p.X-2,p.Y-2,4,4);lastGpu=p;}else lastGpu=null;
        }
        using var fbrush=new SolidBrush(fpsPen.Color);using var gbrush=new SolidBrush(gpuPen.Color);
        g.DrawString("FPS",Font,fbrush,plot.Left,plot.Bottom+4);g.DrawString("GPU 0–100%",Font,gbrush,plot.Left+55,plot.Bottom+4);
        g.DrawString(TimeSpan.FromSeconds(duration).ToString(@"hh\:mm\:ss"),Font,label,Math.Max(plot.Left+160,plot.Right-80),plot.Bottom+4);
    }
}
