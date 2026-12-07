namespace Vexor;
sealed partial class Studio
{
    readonly GlassButton editGame=new(),gameHistory=new();
    LocalGame? EditProfile(LocalGame game,bool adding)
    {
        using var f=new Form{Text=adding?T("Adicionar jogo","Add game"):T("Perfil do jogo","Game profile"),StartPosition=FormStartPosition.CenterParent,ClientSize=new Size(650,440),MinimumSize=new Size(650,440),BackColor=Bg,ForeColor=Ink,Font=Font,ShowInTaskbar=false};
        var t=new BufferedTable{Dock=DockStyle.Fill,Padding=new Padding(22),ColumnCount=1,RowCount=10,BackColor=Bg};
        foreach(var h in new[]{42,25,36,25,36,25,36,25,36,55})t.RowStyles.Add(new RowStyle(SizeType.Absolute,h));
        t.Controls.Add(Txt(T("Execução nativa no Windows","Native Windows launch"),17,true),0,0);
        TextBox Field(string label,string value,int row,bool readOnly=false){
            t.Controls.Add(Txt(label,10,false,Muted),0,row);var b=new TextBox{Text=value,Dock=DockStyle.Fill,BackColor=PanelBg,ForeColor=Ink,BorderStyle=BorderStyle.None,ReadOnly=readOnly,Margin=new Padding(0,4,0,4)};t.Controls.Add(b,0,row+1);return b;
        }
        var name=Field(T("Nome","Name"),game.Name,1);
        Field(T("Executável selecionado","Selected executable"),game.Executable,3,true);
        var args=Field(T("Argumentos (opcional)","Arguments (optional)"),game.Arguments??"",5);
        var dir=Field(T("Diretório de trabalho","Working directory"),game.WorkingDirectory??Path.GetDirectoryName(game.Executable)!,7);
        var save=Nav(adding?T("Adicionar","Add"):T("Salvar","Save"),()=>{},true);
        save.Click+=(_,_)=>{if(string.IsNullOrWhiteSpace(name.Text)||!Path.IsPathFullyQualified(dir.Text)||!Directory.Exists(dir.Text)){MessageBox.Show(f,T("Informe um nome e diretório existente.","Enter a name and existing directory."));return;}f.DialogResult=DialogResult.OK;};
        t.Controls.Add(save,0,9);f.Controls.Add(t);f.AcceptButton=save;
        return f.ShowDialog(this)==DialogResult.OK?game with{Name=name.Text.Trim(),Arguments=args.Text,WorkingDirectory=dir.Text}:null;
    }
    void ShowGameHistory()
    {
        if(SelectedGame() is not {} selected||selected.Managed)return;
        try{
            var sessions=LocalSessions.ForGame(Path.Combine(state,"local-sessions.jsonl"),selected.Game.Executable);
            using var f=new Form{Text=T("Histórico do jogo","Game history")+" · "+selected.Game.Name,StartPosition=FormStartPosition.CenterParent,ClientSize=new Size(650,420),BackColor=Bg,ForeColor=Ink,Font=Font,ShowInTaskbar=false};
            var text=new RichTextBox{ReadOnly=true,Dock=DockStyle.Fill,BackColor=PanelBg,ForeColor=Ink,BorderStyle=BorderStyle.None,Text=sessions.Length==0?T("Nenhuma sessão encerrada registrada.","No completed sessions recorded."):string.Join(Environment.NewLine,sessions.Select(x=>$"{x.Started:g}  |  {(x.Ended-x.Started):g}  |  {T("Saída","Exit")} 0x{unchecked((uint)x.ExitCode):X8}"))};
            f.Controls.Add(text);f.ShowDialog(this);
        }catch(Exception ex){MessageBox.Show(this,ex.Message);}
    }
    void EditSelected()
    {
        if(running||libraryReadFailed||SelectedGame() is not {} selected||selected.Managed)return;
        var updated=EditProfile(selected.Game,false);if(updated==null)return;
        try{var next=localGames.Select(x=>x.Executable.Equals(updated.Executable,StringComparison.OrdinalIgnoreCase)?updated:x).ToArray();GameLibrary.Save(LibraryFile,next);localGames.Clear();localGames.AddRange(next);RefreshDashboard();}catch(Exception ex){MessageBox.Show(this,ex.Message);}
    }
    async void DiscoverGames()
    {
        if(running||libraryReadFailed)return;
        var found=await Task.Run(InstalledGames.Find);if(IsDisposed)return;
        if(found.Count==0){MessageBox.Show(this,T("Nenhuma instalação Steam/Epic localizada. Você pode adicionar manualmente.","No Steam/Epic installations found. You can add manually."));return;}
        using var f=new Form{Text=T("Jogos instalados","Installed games"),StartPosition=FormStartPosition.CenterParent,ClientSize=new Size(600,410),BackColor=Bg,ForeColor=Ink,Font=Font,ShowInTaskbar=false};
        var t=new BufferedTable{Dock=DockStyle.Fill,Padding=new Padding(16),ColumnCount=1,RowCount=3};
        t.RowStyles.Add(new RowStyle(SizeType.Absolute,45));t.RowStyles.Add(new RowStyle(SizeType.Percent,100));t.RowStyles.Add(new RowStyle(SizeType.Absolute,50));
        t.Controls.Add(Txt(T("Selecione uma instalação. Confirme o executável antes de importar.","Select an installation. Confirm its executable before importing."),10,false,Muted),0,0);
        var list=new ListBox{Dock=DockStyle.Fill,BackColor=PanelBg,ForeColor=Ink,BorderStyle=BorderStyle.None};list.Items.AddRange(found.Cast<object>().ToArray());list.SelectedIndex=0;t.Controls.Add(list,0,1);
        t.Controls.Add(Nav(T("Selecionar","Select"),()=>{f.DialogResult=DialogResult.OK;},true),0,2);f.Controls.Add(t);
        if(f.ShowDialog(this)!=DialogResult.OK||list.SelectedItem is not InstalledTitle title)return;
        using var d=new OpenFileDialog{InitialDirectory=title.Folder,FileName=title.Executable??"",Filter="Executable (*.exe)|*.exe",CheckFileExists=true};
        if(d.ShowDialog(this)!=DialogResult.OK)return;
        ImportGame(d.FileName,title.Name);
    }
    void ImportGame(string path,string? suggested=null)
    {
        try{
            if(localGames.Any(x=>x.Executable.Equals(path,StringComparison.OrdinalIgnoreCase))){MessageBox.Show(this,T("Este executável já está na biblioteca.","This executable is already in the library."));return;}
            var game=GameLibrary.Describe(path);if(suggested!=null)game=game with{Name=suggested};
            var profile=EditProfile(game,true);if(profile==null)return;
            var next=localGames.Append(profile).ToArray();GameLibrary.Save(LibraryFile,next);localGames.Clear();localGames.AddRange(next);RefreshDashboard();
            int i=visibleGames.FindIndex(x=>!x.Managed&&x.Game.Executable.Equals(path,StringComparison.OrdinalIgnoreCase));if(i>=0)libraryGrid.CurrentCell=libraryGrid.Rows[i].Cells[0];
        }catch(Exception ex){MessageBox.Show(this,ex.Message);}
    }
}
