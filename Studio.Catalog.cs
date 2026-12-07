namespace Vexor;
sealed partial class Studio
{
    readonly Label catalogStatus=new(), catalogSummary=new();
    readonly DataGridView catalogGrid=new();
    readonly GlassScroll catalogScroll=new();
    readonly Button catalogRefresh=new GlassButton(), catalogSource=new GlassButton(), catalogRepo=new GlassButton();
    readonly System.Windows.Forms.Timer catalogTimer=new(){Interval=300000};
    CatalogEntry[] catalogEntries=Array.Empty<CatalogEntry>();
    DateTimeOffset catalogAttempt=DateTimeOffset.MinValue;
    bool catalogBusy;
    void BuildCatalog()
    {
        var t=Page("catalog",65,48,52,-100,50);Heading(t,T("Recomendações","Recommendations"));
        t.Controls.Add(Txt(T("Dados comunitários, não uma garantia de compatibilidade. Nenhum download automático.","Community data, not a compatibility guarantee. No automatic downloads."),10,false,Muted),0,1);
        catalogStatus.Dock=DockStyle.Fill;catalogStatus.ForeColor=Muted;catalogStatus.Text=T("Aguardando consulta ao PortWatch.","Waiting for PortWatch data.");t.Controls.Add(catalogStatus,0,2);
        catalogGrid.Dock=DockStyle.Fill;catalogGrid.BackgroundColor=PanelBg;catalogGrid.BorderStyle=BorderStyle.None;catalogGrid.GridColor=Crystal.Line;catalogGrid.CellBorderStyle=DataGridViewCellBorderStyle.SingleHorizontal;catalogGrid.ColumnHeadersBorderStyle=DataGridViewHeaderBorderStyle.None;catalogGrid.RowHeadersVisible=false;catalogGrid.ReadOnly=true;catalogGrid.AllowUserToAddRows=false;catalogGrid.AllowUserToDeleteRows=false;catalogGrid.AllowUserToResizeRows=false;catalogGrid.MultiSelect=false;catalogGrid.ScrollBars=ScrollBars.None;catalogGrid.SelectionMode=DataGridViewSelectionMode.FullRowSelect;catalogGrid.AutoSizeColumnsMode=DataGridViewAutoSizeColumnsMode.Fill;catalogGrid.EnableHeadersVisualStyles=false;catalogGrid.RowTemplate.Height=40;catalogGrid.ColumnHeadersHeight=42;
        catalogGrid.ColumnHeadersDefaultCellStyle=new(){BackColor=Bg,ForeColor=Ink};catalogGrid.DefaultCellStyle=new(){BackColor=PanelBg,ForeColor=Ink,SelectionBackColor=Color.FromArgb(45,45,45),SelectionForeColor=Ink};
        foreach(var header in new[]{T("Projeto","Project"),"Lab",T("FPS da marca","Vendor FPS"),T("Relatos GPU/total","GPU/total reports"),T("Funcionou","Worked"),"VRAM / RAM"})catalogGrid.Columns.Add("c"+catalogGrid.Columns.Count,header);
        catalogGrid.Columns[0].FillWeight=175;foreach(DataGridViewColumn col in catalogGrid.Columns)col.SortMode=DataGridViewColumnSortMode.NotSortable;
        var card=new GlassSurface{Dock=DockStyle.Fill,Padding=new Padding(8),Margin=new Padding(0,0,0,8)};catalogScroll.Dock=DockStyle.Right;card.Controls.Add(catalogGrid);card.Controls.Add(catalogScroll);catalogScroll.BringToFront();
        void Sync(){if(catalogGrid.RowCount==0){catalogScroll.Sync(0,0,1);return;}int page=Math.Max(1,catalogGrid.DisplayedRowCount(false));catalogScroll.Sync(Math.Max(0,catalogGrid.FirstDisplayedScrollingRowIndex),Math.Max(0,catalogGrid.RowCount-page),page);}
        catalogScroll.Moved+=v=>{if(v<catalogGrid.RowCount)catalogGrid.FirstDisplayedScrollingRowIndex=v;};catalogGrid.Resize+=(_,_)=>Sync();catalogGrid.Scroll+=(_,_)=>Sync();catalogGrid.RowsAdded+=(_,_)=>Sync();catalogGrid.RowsRemoved+=(_,_)=>Sync();
        catalogGrid.MouseWheel+=(_,e)=>{if(e is HandledMouseEventArgs h)h.Handled=true;if(catalogGrid.RowCount==0)return;catalogGrid.FirstDisplayedScrollingRowIndex=Math.Clamp(Math.Max(0,catalogGrid.FirstDisplayedScrollingRowIndex)-Math.Sign(e.Delta)*3,0,Math.Max(0,catalogGrid.RowCount-Math.Max(1,catalogGrid.DisplayedRowCount(false))));Sync();};
        t.Controls.Add(card,0,3);
        Style(catalogRefresh,T("Atualizar dados","Refresh data"),180,false);catalogRefresh.Click+=(_,_)=>RefreshCatalog();
        Style(catalogSource,"PortWatch",180,false);catalogSource.Click+=(_,_)=>OpenLink(CommunityCatalog.Source);
        Style(catalogRepo,T("Repositório selecionado","Selected repository"),180,false);catalogRepo.Enabled=false;catalogRepo.Click+=(_,_)=>{int i=catalogGrid.CurrentRow?.Index??-1;if(i>=0&&i<catalogEntries.Length)OpenLink("https://github.com/"+catalogEntries[i].Repo);};catalogGrid.SelectionChanged+=(_,_)=>{int i=catalogGrid.CurrentRow?.Index??-1;catalogRepo.Enabled=i>=0&&i<catalogEntries.Length;};t.Controls.Add(Actions(catalogRefresh,catalogSource,catalogRepo),0,4);
        catalogTimer.Tick+=(_,_)=>{if(!SessionActive&&currentPage=="catalog"&&WindowState!=FormWindowState.Minimized)RefreshCatalog();if(!SessionActive&&!managementBusy&&WindowState!=FormWindowState.Minimized)CheckReleases();};
        catalogTimer.Start();FormClosed+=(_,_)=>catalogTimer.Dispose();
    }
    async void RefreshCatalog()
    {
        if(catalogBusy||SessionActive||DateTimeOffset.UtcNow-catalogAttempt<TimeSpan.FromMinutes(1))return;
        catalogBusy=true;catalogAttempt=DateTimeOffset.UtcNow;catalogRefresh.Enabled=false;
        try{
            string vendor=CommunityCatalog.Vendor(gpuValue.Text);double? vram=double.TryParse(vramValue.Text.Split(' ')[0],out var g)?g:null;double? ram=null;
            try{ram=new Microsoft.VisualBasic.Devices.ComputerInfo().TotalPhysicalMemory/1073741824d;}catch{}
            catalogStatus.Text=T("Consultando fontes públicas…","Checking public sources…");using var ct=new CancellationTokenSource(TimeSpan.FromSeconds(60));
            var result=await CommunityCatalog.Fetch(vendor,vram,ram,ct.Token);if(IsDisposed)return;
            catalogEntries=result.Entries;catalogGrid.Rows.Clear();
            string F(double? v,string suffix="")=>v.HasValue?v.Value.ToString("0.0")+suffix:"—";
            foreach(var e in catalogEntries)catalogGrid.Rows.Add(e.Name,F(e.Score),F(e.VendorFps),e.VendorReports+" / "+e.Reports,F(e.Works*100,"%"),F(e.Vram," GB")+" / "+F(e.Ram," GB"));
            catalogRepo.Enabled=catalogGrid.CurrentRow!=null&&catalogEntries.Length>0;catalogStatus.Text=$"{gpuValue.Text} · {vramValue.Text} VRAM · {ram:0.#} GB RAM | "+T("Fonte: ","Source: ")+result.Updated+" | "+catalogEntries.Length+" "+T("repositórios públicos verificados","verified public repositories");
            catalogSummary.Text=catalogEntries.Length==0?T("Sem dados suficientes","Insufficient data"):T("Ver recomendações para seu PC","See recommendations for your PC");
        }catch(Exception){if(!IsDisposed)catalogStatus.Text=T("Fonte indisponível. Dados anteriores mantidos, se houver.","Source unavailable. Previous data retained, if any.");}
        finally{catalogBusy=false;if(!IsDisposed)catalogRefresh.Enabled=true;}
    }
}
