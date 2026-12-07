namespace Vexor;
sealed partial class Studio
{
    readonly Label catalogStatus=new();
    readonly DataGridView catalogGrid=new();
    readonly GlassScroll catalogScroll=new();
    readonly GlassButton catalogRefresh=new();
    readonly System.Windows.Forms.Timer catalogTimer=new(){Interval=300000};
    CatalogEntry[] catalogEntries=Array.Empty<CatalogEntry>();
    DateTimeOffset catalogAttempt=DateTimeOffset.MinValue;
    bool catalogBusy;

    GlassButton IconAction(string glyph,string description,Action? action=null,GlassButton? existing=null)
    {
        var b=existing??new GlassButton();
        b.Text="";b.Glyph=glyph;b.Quiet=true;b.Primary=false;b.LeftAligned=false;
        b.AccessibleName=description;b.Dock=DockStyle.None;b.Anchor=AnchorStyles.None;b.Size=new Size(34,34);b.Margin=new Padding(2);
        hints.SetToolTip(b,description);
        if(action!=null)b.Click+=(_,_)=>{try{action();}catch(Exception ex){MessageBox.Show(this,ex.Message);}};
        return b;
    }
    Control InlineActions(Control content,params GlassButton[] buttons)
    {
        var p=new BufferedTable{ColumnCount=buttons.Length+1,RowCount=1,Dock=DockStyle.Fill,Margin=Padding.Empty,BackColor=Color.Transparent};
        p.ColumnStyles.Add(new ColumnStyle(SizeType.Percent,100));p.RowStyles.Add(new RowStyle(SizeType.Percent,100));
        content.Dock=DockStyle.Fill;p.Controls.Add(content,0,0);
        for(int i=0;i<buttons.Length;i++){p.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute,38));p.Controls.Add(buttons[i],i+1,0);}
        return p;
    }
    void BuildCatalog()
    {
        var t=Page("runners",65,28,64,44,45,-100,30);
        t.Controls.Add(InlineActions(Txt("Runtimes",25,true),IconAction("\uE72C",T("Consultar catálogo","Refresh catalog"),()=>RefreshCatalog(true),catalogRefresh),IconAction("\uE8A7","PortWatch",()=>OpenLink(CommunityCatalog.Source))),0,0);
        t.Controls.Add(Txt(T("Instalado","Installed"),10,true,Muted),0,1);
        version.AutoEllipsis=true;version.Font=new Font("Segoe UI Semibold",14);version.ForeColor=Ink;
        var local=InlineActions(version,IconAction("\uE8A7",T("Repositório oficial","Official repository"),()=>OpenLink("https://github.com/"+RuntimeCatalog.LarpCity.Repository)),IconAction("\uE713",T("Gerenciar runtime","Manage runtime"),()=>ShowPage("management")),IconAction("\uE8B7",T("Dados e saves","Data and saves"),()=>OpenFolder(DataDir)),IconAction("\uE7B8",T("Cache de shaders","Shader cache"),()=>OpenFolder(CacheDir)));
        t.Controls.Add(Surface(local,new Padding(14,9,8,9),new Padding(0,0,0,8)),0,2);
        t.Controls.Add(Txt(T("Catálogo da comunidade","Community catalog"),13,true),0,3);
        catalogStatus.Dock=DockStyle.Fill;catalogStatus.ForeColor=Muted;catalogStatus.TextAlign=ContentAlignment.MiddleLeft;catalogStatus.Text=T("Consultando fontes ao abrir esta seção…","Sources checked when this section opens.");catalogStatus.AutoEllipsis=true;
        t.Controls.Add(catalogStatus,0,4);
        catalogGrid.Dock=DockStyle.Fill;catalogGrid.BackgroundColor=PanelBg;catalogGrid.BorderStyle=BorderStyle.None;catalogGrid.GridColor=Crystal.Line;catalogGrid.CellBorderStyle=DataGridViewCellBorderStyle.SingleHorizontal;catalogGrid.ColumnHeadersBorderStyle=DataGridViewHeaderBorderStyle.None;catalogGrid.RowHeadersVisible=false;catalogGrid.ReadOnly=true;catalogGrid.AllowUserToAddRows=false;catalogGrid.AllowUserToDeleteRows=false;catalogGrid.AllowUserToResizeRows=false;catalogGrid.MultiSelect=false;catalogGrid.ScrollBars=ScrollBars.None;catalogGrid.SelectionMode=DataGridViewSelectionMode.FullRowSelect;catalogGrid.AutoSizeColumnsMode=DataGridViewAutoSizeColumnsMode.Fill;catalogGrid.EnableHeadersVisualStyles=false;catalogGrid.RowTemplate.Height=42;catalogGrid.ColumnHeadersHeight=40;
        catalogGrid.ColumnHeadersDefaultCellStyle=new(){BackColor=PanelBg,ForeColor=Muted,SelectionBackColor=PanelBg,SelectionForeColor=Muted};
        catalogGrid.DefaultCellStyle=new(){BackColor=PanelBg,ForeColor=Ink,SelectionBackColor=Color.FromArgb(38,38,38),SelectionForeColor=Ink};
        foreach(var header in new[]{T("Projeto","Project"),"Lab",T("FPS GPU","GPU FPS"),T("Relatos GPU","GPU reports"),"VRAM / RAM"})catalogGrid.Columns.Add("c"+catalogGrid.Columns.Count,header);
        catalogGrid.Columns[0].FillWeight=175;catalogGrid.Columns[1].FillWeight=45;catalogGrid.Columns[2].FillWeight=65;catalogGrid.Columns[3].FillWeight=75;catalogGrid.Columns[4].FillWeight=110;
        var link=new DataGridViewLinkColumn{Name="repo",HeaderText="",UseColumnTextForLinkValue=false,LinkColor=Ink,ActiveLinkColor=Color.White,VisitedLinkColor=Ink,TrackVisitedState=false,LinkBehavior=LinkBehavior.NeverUnderline,AutoSizeMode=DataGridViewAutoSizeColumnMode.None,Width=38,Resizable=DataGridViewTriState.False};
        link.DefaultCellStyle.Alignment=DataGridViewContentAlignment.MiddleCenter;catalogGrid.Columns.Add(link);
        foreach(DataGridViewColumn col in catalogGrid.Columns)col.SortMode=DataGridViewColumnSortMode.NotSortable;
        catalogGrid.CellContentClick+=(_,e)=>{if(e.ColumnIndex==link.Index&&e.RowIndex>=0&&e.RowIndex<catalogEntries.Length&&catalogEntries[e.RowIndex].RepositoryVerified)OpenLink("https://github.com/"+catalogEntries[e.RowIndex].Repo);};
        var card=new GlassSurface{Dock=DockStyle.Fill,Padding=new Padding(12),Margin=new Padding(0,0,0,8)};catalogScroll.Dock=DockStyle.Fill;catalogScroll.Margin=Padding.Empty;catalogGrid.Margin=Padding.Empty;var body=new BufferedTable{Dock=DockStyle.Fill,BackColor=PanelBg,Margin=Padding.Empty,ColumnCount=2,RowCount=1};body.ColumnStyles.Add(new ColumnStyle(SizeType.Percent,100));body.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute,14));body.RowStyles.Add(new RowStyle(SizeType.Percent,100));body.Controls.Add(catalogGrid,0,0);body.Controls.Add(catalogScroll,1,0);card.Controls.Add(body);
        void Sync(){if(catalogGrid.RowCount==0){catalogScroll.Sync(0,0,1);return;}int page=Math.Max(1,catalogGrid.DisplayedRowCount(false));catalogScroll.Sync(Math.Max(0,catalogGrid.FirstDisplayedScrollingRowIndex),Math.Max(0,catalogGrid.RowCount-page),page);}
        catalogScroll.Moved+=v=>{if(v<catalogGrid.RowCount)catalogGrid.FirstDisplayedScrollingRowIndex=v;};catalogGrid.Resize+=(_,_)=>Sync();catalogGrid.Scroll+=(_,_)=>Sync();catalogGrid.RowsAdded+=(_,_)=>Sync();catalogGrid.RowsRemoved+=(_,_)=>Sync();
        catalogGrid.MouseWheel+=(_,e)=>{if(e is HandledMouseEventArgs h)h.Handled=true;if(catalogGrid.RowCount==0)return;catalogGrid.FirstDisplayedScrollingRowIndex=Math.Clamp(Math.Max(0,catalogGrid.FirstDisplayedScrollingRowIndex)-Math.Sign(e.Delta)*3,0,Math.Max(0,catalogGrid.RowCount-Math.Max(1,catalogGrid.DisplayedRowCount(false))));Sync();};
        t.Controls.Add(card,0,5);
        t.Controls.Add(Txt(T("Estatísticas comunitárias por marca da GPU • não garantem compatibilidade.","Community statistics by GPU vendor • compatibility is not guaranteed."),9,false,Muted),0,6);
        catalogTimer.Tick+=(_,_)=>{if(currentPage=="runners"&&WindowState!=FormWindowState.Minimized)RefreshCatalog();if(!SessionActive&&!managementBusy&&WindowState!=FormWindowState.Minimized&&currentPage=="management")CheckReleases();};
        catalogTimer.Start();FormClosed+=(_,_)=>catalogTimer.Dispose();
    }
    async void RefreshCatalog(bool force=false)
    {
        if(catalogBusy||(!force&&DateTimeOffset.UtcNow-catalogAttempt<TimeSpan.FromMinutes(1)))return;
        catalogBusy=true;catalogAttempt=DateTimeOffset.UtcNow;catalogRefresh.Enabled=false;
        try{
            string vendor=CommunityCatalog.Vendor(gpuValue.Text);double? vram=double.TryParse(vramValue.Text.Split(' ')[0],out var g)?g:null;double? ram=null;
            try{ram=new Microsoft.VisualBasic.Devices.ComputerInfo().TotalPhysicalMemory/1073741824d;}catch{}
            catalogStatus.Text=T("Consultando fontes públicas…","Checking public sources…");using var ct=new CancellationTokenSource(TimeSpan.FromSeconds(90));
            var result=await CommunityCatalog.Fetch(vendor,vram,ram,ct.Token);if(IsDisposed)return;
            catalogEntries=result.Entries;catalogGrid.Rows.Clear();
            string F(double? v,string suffix="")=>v.HasValue?v.Value.ToString("0.0")+suffix:"—";
            foreach(var e in catalogEntries){int i=catalogGrid.Rows.Add(e.Name,F(e.Score),F(e.VendorFps),e.VendorReports,F(e.Vram," GB")+" / "+F(e.Ram," GB"),e.RepositoryVerified?"↗":"");catalogGrid.Rows[i].Cells["repo"].ToolTipText=e.RepositoryVerified?T("Abrir repositório","Open repository")+" · "+e.Repo:T("Repositório ainda não verificado","Repository not yet verified");}
            string stamp=DateTimeOffset.TryParse(result.Updated,out var at)?at.ToLocalTime().ToString("dd/MM HH:mm"):T("sem data","undated");
            catalogStatus.Text=catalogEntries.Length==0?T("Nenhum repositório elegível verificado nesta consulta. Tente novamente.","No eligible repository verified. Try again."):
                $"{vendor} · {catalogEntries.Length} "+T("projetos · ","projects · ")+catalogEntries.Count(x=>x.RepositoryVerified)+T(" verificados · fonte "," verified · source ")+stamp+(catalogEntries.Any(x=>!x.RepositoryVerified)?T(" · GitHub limitado"," · GitHub limited"):"");
        }catch(Exception ex){if(!IsDisposed)catalogStatus.Text=T("Falha na consulta: ","Query failed: ")+ex.GetType().Name+" · "+T("use o ícone para tentar novamente.","use refresh to retry.");}
        finally{catalogBusy=false;if(!IsDisposed)catalogRefresh.Enabled=true;}
    }
}
