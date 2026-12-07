namespace Vexor;
sealed partial class Studio
{
    readonly DataGridView libraryGrid=new();
    readonly GlassScroll libraryScroll=new();
    readonly Label libraryHint=new BufferedLabel();
    readonly Label selectedName=new BufferedLabel();
    readonly GlassButton addGame=new(),removeGame=new(),launchGame=new();
    readonly List<LocalGame> localGames=new();
    readonly List<(LocalGame Game,bool Managed)> visibleGames=new();
    bool libraryReady,libraryReadFailed,localSession;
    string LibraryFile=>Path.Combine(state,"library.json");

    void BuildDashboard()
    {
        var t=Page("home",58,33,40,-100,84,35,112,28);
        t.Controls.Add(InlineActions(Txt(T("Biblioteca","Library"),25,true),IconAction("\uE710",T("Adicionar jogo","Add game"),AddLocalGame,addGame),IconAction("\uE721",T("Localizar jogos instalados","Discover installed games"),DiscoverGames),IconAction("\uE897",T("Guia de uso","User guide"),()=>OpenLink("https://github.com/guuhpereira940-png/Vexor#quick-start"))),0,0);
        t.Controls.Add(Txt(T("Seus jogos e aplicativos instalados, em um só lugar.","Your installed games and apps, in one place."),10,false,Muted),0,1);
        libraryHint.Dock=DockStyle.Fill;libraryHint.ForeColor=Muted;libraryHint.TextAlign=ContentAlignment.MiddleLeft;libraryHint.AutoEllipsis=true;
        t.Controls.Add(libraryHint,0,2);
        libraryGrid.Dock=DockStyle.Fill;libraryGrid.Margin=Padding.Empty;libraryGrid.BackgroundColor=PanelBg;libraryGrid.BorderStyle=BorderStyle.None;
        libraryGrid.GridColor=Crystal.Line;libraryGrid.CellBorderStyle=DataGridViewCellBorderStyle.SingleHorizontal;
        libraryGrid.ColumnHeadersBorderStyle=DataGridViewHeaderBorderStyle.None;libraryGrid.RowHeadersVisible=false;libraryGrid.ReadOnly=true;libraryGrid.AllowUserToAddRows=false;libraryGrid.AllowUserToDeleteRows=false;libraryGrid.AllowUserToResizeRows=false;libraryGrid.MultiSelect=false;libraryGrid.ScrollBars=ScrollBars.None;libraryGrid.SelectionMode=DataGridViewSelectionMode.FullRowSelect;libraryGrid.AutoSizeColumnsMode=DataGridViewAutoSizeColumnsMode.Fill;libraryGrid.EnableHeadersVisualStyles=false;libraryGrid.RowTemplate.Height=42;libraryGrid.ColumnHeadersHeight=38;
        libraryGrid.ColumnHeadersDefaultCellStyle=new(){BackColor=PanelBg,ForeColor=Muted,SelectionBackColor=PanelBg,SelectionForeColor=Muted};
        libraryGrid.DefaultCellStyle=new(){BackColor=PanelBg,ForeColor=Ink,SelectionBackColor=Color.FromArgb(38,38,38),SelectionForeColor=Ink};
        libraryGrid.Columns.Add("name",T("Jogo / aplicativo","Game / app"));libraryGrid.Columns.Add("mode",T("Execução","Launch mode"));libraryGrid.Columns.Add("state",T("Estado","Status"));
        libraryGrid.Columns[0].FillWeight=170;libraryGrid.Columns[1].FillWeight=85;libraryGrid.Columns[2].FillWeight=70;
        foreach(DataGridViewColumn col in libraryGrid.Columns)col.SortMode=DataGridViewColumnSortMode.NotSortable;
        libraryGrid.SelectionChanged+=(_,_)=>RefreshLibraryState();libraryGrid.CellDoubleClick+=(_,e)=>{if(e.RowIndex>=0)LaunchSelected();};
        libraryGrid.KeyDown+=(_,e)=>{if(e.KeyCode==Keys.Enter){e.Handled=true;e.SuppressKeyPress=true;LaunchSelected();}};
        var body=new BufferedTable{Dock=DockStyle.Fill,BackColor=PanelBg,Margin=Padding.Empty,ColumnCount=2,RowCount=1};
        body.ColumnStyles.Add(new ColumnStyle(SizeType.Percent,100));body.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute,14));body.RowStyles.Add(new RowStyle(SizeType.Percent,100));
        libraryScroll.Dock=DockStyle.Fill;libraryScroll.Margin=Padding.Empty;body.Controls.Add(libraryGrid,0,0);body.Controls.Add(libraryScroll,1,0);
        void Sync(){if(libraryGrid.RowCount==0){libraryScroll.Sync(0,0,1);return;}int page=Math.Max(1,libraryGrid.DisplayedRowCount(false));libraryScroll.Sync(Math.Max(0,libraryGrid.FirstDisplayedScrollingRowIndex),Math.Max(0,libraryGrid.RowCount-page),page);}
        libraryScroll.Moved+=v=>{if(v<libraryGrid.RowCount)libraryGrid.FirstDisplayedScrollingRowIndex=v;};
        libraryGrid.Resize+=(_,_)=>Sync();libraryGrid.Scroll+=(_,_)=>Sync();libraryGrid.RowsAdded+=(_,_)=>Sync();libraryGrid.RowsRemoved+=(_,_)=>Sync();
        libraryGrid.MouseWheel+=(_,e)=>{if(e is HandledMouseEventArgs h)h.Handled=true;if(libraryGrid.RowCount==0)return;libraryGrid.FirstDisplayedScrollingRowIndex=Math.Clamp(Math.Max(0,libraryGrid.FirstDisplayedScrollingRowIndex)-Math.Sign(e.Delta)*3,0,Math.Max(0,libraryGrid.RowCount-Math.Max(1,libraryGrid.DisplayedRowCount(false))));Sync();};
        var content=new BufferedPanel{Dock=DockStyle.Fill,BackColor=PanelBg};
        var empty=new BufferedTable{Dock=DockStyle.Fill,ColumnCount=1,RowCount=5,BackColor=PanelBg,Padding=new Padding(24)};
        empty.RowStyles.Add(new RowStyle(SizeType.Percent,50));empty.RowStyles.Add(new RowStyle(SizeType.Absolute,42));empty.RowStyles.Add(new RowStyle(SizeType.Absolute,54));empty.RowStyles.Add(new RowStyle(SizeType.Absolute,46));empty.RowStyles.Add(new RowStyle(SizeType.Percent,50));
        var emptyTitle=Txt(T("Sua biblioteca começa aqui","Your library starts here"),19,true);emptyTitle.TextAlign=ContentAlignment.MiddleCenter;empty.Controls.Add(emptyTitle,0,1);
        var emptyDetail=Txt(T("Use + para selecionar o executável de um jogo já instalado. Nenhum runtime é necessário para começar.","Use + to select an installed game's executable. No runtime is needed to get started."),11,false,Muted);emptyDetail.TextAlign=ContentAlignment.MiddleCenter;empty.Controls.Add(emptyDetail,0,2);
        var firstAdd=Nav(T("Adicionar jogo","Add game"),AddLocalGame,true);firstAdd.Dock=DockStyle.None;firstAdd.Anchor=AnchorStyles.None;firstAdd.Size=new Size(156,36);empty.Controls.Add(firstAdd,0,3);
        content.Controls.Add(body);content.Controls.Add(empty);empty.BringToFront();
        libraryGrid.RowsAdded+=(_,_)=>{empty.Visible=libraryGrid.RowCount==0;};libraryGrid.RowsRemoved+=(_,_)=>{empty.Visible=libraryGrid.RowCount==0;};
        t.Controls.Add(Surface(content,new Padding(12),new Padding(0,0,0,8)),0,3);
        var selected=new BufferedTable{Dock=DockStyle.Fill,ColumnCount=1,RowCount=2,Margin=Padding.Empty,BackColor=Color.Transparent};
        selected.RowStyles.Add(new RowStyle(SizeType.Absolute,29));selected.RowStyles.Add(new RowStyle(SizeType.Percent,100));
        selectedName.Font=new Font("Segoe UI Semibold",14);selectedName.ForeColor=Ink;selectedName.Dock=DockStyle.Fill;selectedName.AutoEllipsis=true;selected.Controls.Add(selectedName,0,0);
        subtitle.Dock=DockStyle.Fill;subtitle.ForeColor=Muted;subtitle.AutoEllipsis=true;selected.Controls.Add(subtitle,0,1);
        IconAction("\uE74D",T("Remover da biblioteca","Remove from library"),RemoveLocalGame,removeGame);
        IconAction("\uE768",T("Jogar","Play"),LaunchSelected,launchGame);
        t.Controls.Add(Surface(InlineActions(selected,IconAction("\uE713",T("Perfil do jogo","Game profile"),EditSelected,editGame),IconAction("\uE81C",T("Histórico do jogo","Game history"),ShowGameHistory,gameHistory),removeGame,launchGame),new Padding(14,10,10,10),new Padding(0,0,0,8)),0,4);
        t.Controls.Add(Txt(T("Seu computador","Your computer"),13,true),0,5);
        gpuValue.Text=vramValue.Text=heapValue.Text=disk.Text="—";
        var hardware=Grid(4,1);hardware.Controls.Add(MetricCard("GPU",gpuValue,"\uE950"),0,0);hardware.Controls.Add(MetricCard("VRAM",vramValue,"\uE964"),1,0);
        var systemRam=new BufferedLabel();try{systemRam.Text=(new Microsoft.VisualBasic.Devices.ComputerInfo().TotalPhysicalMemory/1073741824d).ToString("0.#")+" GB";}catch{systemRam.Text="—";}
        hardware.Controls.Add(MetricCard("RAM",systemRam,"\uE9F9"),2,0);hardware.Controls.Add(MetricCard(T("Espaço livre","Free storage"),disk,"\uEDA2"),3,0);t.Controls.Add(hardware,0,6);
        status.Text=T("Pronto","Ready");status.ForeColor=Muted;status.Dock=DockStyle.Fill;t.Controls.Add(status,0,7);
    }

    void LoadLibrary()
    {
        try{
            bool existed=File.Exists(LibraryFile);
            localGames.AddRange(GameLibrary.Load(LibraryFile));
            if(!existed&&directLaunch.Checked&&GameLibrary.IsExecutable(game.Text)&&File.Exists(game.Text)){
                localGames.AddRange(GameLibrary.Add([],game.Text));GameLibrary.Save(LibraryFile,localGames);
            }
        }catch(Exception){libraryReadFailed=true;status.Text=T("Biblioteca indisponível. Arquivo preservado.","Library unavailable. File preserved.");}
        libraryReady=true;RefreshDashboard();
    }
    (LocalGame Game,bool Managed)? SelectedGame()
    {
        int i=libraryGrid.CurrentRow?.Index??-1;return i>=0&&i<visibleGames.Count?visibleGames[i]:null;
    }
    void RefreshDashboard()
    {
        if(!libraryReady||IsDisposed)return;
        var previous=SelectedGame()?.Game.Executable;
        var next=localGames.Select(x=>(Game:x,Managed:false)).ToList();
        // The existing optional runtime configuration is retained as a separate entry.
        // Adding a new local game never changes that configuration.
        if(!directLaunch.Checked&&GameLibrary.IsExecutable(game.Text))
            next.Add((new LocalGame(Path.GetFileNameWithoutExtension(game.Text),game.Text),true));
        if(visibleGames.SequenceEqual(next)){for(int i=0;i<visibleGames.Count&&i<libraryGrid.Rows.Count;i++){var cell=libraryGrid.Rows[i].Cells[2];string value=File.Exists(visibleGames[i].Game.Executable)?T("Disponível","Available"):T("Não localizado","Not found");if(!Equals(cell.Value,value))cell.Value=value;}RefreshLibraryState();return;}
        visibleGames.Clear();visibleGames.AddRange(next);
        libraryGrid.Rows.Clear();
        foreach(var entry in visibleGames){
            int index=libraryGrid.Rows.Add(entry.Game.Name,entry.Managed?T("Runtime opcional","Optional runtime"):T("Local","Local"),File.Exists(entry.Game.Executable)?T("Disponível","Available"):T("Não localizado","Not found"));
            libraryGrid.Rows[index].Cells[0].ToolTipText=entry.Game.Executable;
        }
        int selected=visibleGames.FindIndex(x=>string.Equals(x.Game.Executable,previous,StringComparison.OrdinalIgnoreCase));
        if(selected>=0)libraryGrid.CurrentCell=libraryGrid.Rows[selected].Cells[0];
        RefreshLibraryState();
    }
    void RefreshLibraryState()
    {
        if(!libraryReady)return;
        var selected=SelectedGame();
        bool present=selected.HasValue&&File.Exists(selected.Value.Game.Executable);
        SetTextIfChanged(libraryHint,libraryReadFailed?T("Não foi possível ler a biblioteca; o arquivo original está preservado.","Unable to read library; original file preserved."):
            visibleGames.Count==0?T("Nenhum jogo adicionado","No games added"):visibleGames.Count==1?T("1 item na biblioteca","1 item in library"):visibleGames.Count+" "+T("itens na biblioteca","items in library"));
        SetTextIfChanged(selectedName,selected?.Game.Name??T("Nenhum jogo selecionado","No game selected"));
        SetTextIfChanged(subtitle,selected is null?T("Adicione um jogo local pelo ícone +.","Add a local game using the + icon."):!present?T("Executável não localizado.","Executable not found."):selected.Value.Managed?T("Configuração de runtime existente","Existing runtime configuration"):T("Execução direta • sem runtime adicional","Direct launch • no additional runtime"));
        bool canLaunch=present&&!running&&(!selected!.Value.Managed||(!managementBusy&&File.Exists(runner.Text)));if(launchGame.Enabled!=canLaunch)launchGame.Enabled=canLaunch;
        gameHistory.Enabled=selected.HasValue&&!selected.Value.Managed;editGame.Enabled=selected.HasValue&&!selected.Value.Managed&&!running&&!libraryReadFailed;addGame.Enabled=!running&&!libraryReadFailed;removeGame.Enabled=selected.HasValue&&!selected.Value.Managed&&!running&&!libraryReadFailed;
    }
    void AddLocalGame()
    {
        if(running||libraryReadFailed)return;
        using var dialog=new OpenFileDialog{Title=T("Selecionar jogo instalado","Select installed game"),Filter=T("Executáveis (*.exe)|*.exe","Executables (*.exe)|*.exe"),CheckFileExists=true,Multiselect=false};
        if(dialog.ShowDialog(this)!=DialogResult.OK)return;
        ImportGame(dialog.FileName);
    }
    void RemoveLocalGame()
    {
        if(running||libraryReadFailed||SelectedGame() is not {} selected||selected.Managed)return;
        if(MessageBox.Show(this,T("Remover apenas da biblioteca? Os arquivos do jogo não serão alterados.","Remove from library only? Game files will not be changed."),"VEXOR",MessageBoxButtons.YesNo)!=DialogResult.Yes)return;
        try{var next=localGames.Where(x=>!string.Equals(x.Executable,selected.Game.Executable,StringComparison.OrdinalIgnoreCase)).ToArray();GameLibrary.Save(LibraryFile,next);localGames.Clear();localGames.AddRange(next);RefreshDashboard();}catch(Exception ex){MessageBox.Show(this,ex.Message);}
    }
    void LaunchSelected()
    {
        if(running||SelectedGame() is not {} selected||!File.Exists(selected.Game.Executable))return;
        if(selected.Managed){if(!managementBusy)Launch();return;}
        LaunchLocal(selected.Game);
    }
}
