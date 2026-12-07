using System.Diagnostics;
using System.Text.Json;
using System.Text.RegularExpressions;
namespace Vexor;
sealed partial class Studio
{
    const string StudioVersion="0.4.0";
    readonly Label updateLabel=new(), advisorLabel=new(), selfLabel=new();
    readonly TextBox repoInput=new(), publisherInput=new(); readonly CheckBox autoStudio=new();
    readonly Button installRunner=new GlassButton(), applyAdvice=new GlassButton(), applyProfile=new GlassButton(), installSelf=new GlassButton();
    Release? available, selfRelease;
    Advice? advice;
    bool managementBusy, nvidia, amd, selfChecked; bool RunnerUpdateNeeded(Release r)=>!File.Exists(DefaultRunner)&&string.IsNullOrEmpty(InstalledTag())||Management.Newer(r.Tag,InstalledTag());
    string RepoPath=>Path.Combine(state,"update-repository.txt"); string PublisherPath=>Path.Combine(state,"update-publisher.txt"); string AutoPath=>Path.Combine(state,"update-auto.txt");
    string Repo=>File.Exists(RepoPath)?File.ReadAllText(RepoPath).Trim():"";
    bool SessionActive=>running||Process.GetProcessesByName("larp").Length>0;
    bool ManagedRunner{get{try{return !directLaunch.Checked&&string.Equals(Path.GetFullPath(runner.Text),Path.GetFullPath(DefaultRunner),StringComparison.OrdinalIgnoreCase);}catch{return false;}}}
    string InstalledTag(){try{using var j=JsonDocument.Parse(File.ReadAllText(Path.Combine(root,"runner.json")));return j.RootElement.GetProperty("version").GetString()??"";}catch{return "";}}
    void BuildManagementPage()
    {
        var t=Page("management",65,178,178,122,-100);Heading(t,T("Atualizações","Updates"));
        var releaseBody=new BufferedTable{ColumnCount=1,RowCount=2,Dock=DockStyle.Fill,BackColor=Color.Transparent,Margin=Padding.Empty};
        releaseBody.RowStyles.Add(new RowStyle(SizeType.Percent,100));releaseBody.RowStyles.Add(new RowStyle(SizeType.Absolute,46));releaseBody.ColumnStyles.Add(new ColumnStyle(SizeType.Percent,100));
        updateLabel.ForeColor=Muted;updateLabel.Dock=DockStyle.Fill;updateLabel.TextAlign=ContentAlignment.MiddleLeft;releaseBody.Controls.Add(updateLabel,0,0);
        Style(installRunner,T("Instalar pacote FULL","Install FULL package"),220,false);installRunner.Enabled=false;installRunner.Click+=async(_,_)=>await InstallRunner();
        releaseBody.Controls.Add(Actions(Nav(T("Consultar releases","Check releases"),()=>CheckReleases()),installRunner),0,1);
        t.Controls.Add(SectionCard("Runtime",T("LarpCity • releases oficiais do GitHub","LarpCity • official GitHub releases"),releaseBody),0,1);
        var advisorBody=new BufferedTable{ColumnCount=1,RowCount=2,Dock=DockStyle.Fill,BackColor=Color.Transparent,Margin=Padding.Empty};
        advisorBody.RowStyles.Add(new RowStyle(SizeType.Percent,100));advisorBody.RowStyles.Add(new RowStyle(SizeType.Absolute,46));advisorBody.ColumnStyles.Add(new ColumnStyle(SizeType.Percent,100));
        advisorLabel.ForeColor=Muted;advisorLabel.Dock=DockStyle.Fill;advisorLabel.TextAlign=ContentAlignment.MiddleLeft;advisorBody.Controls.Add(advisorLabel,0,0);
        Style(applyAdvice,T("Aplicar perfil adaptativo","Apply adaptive profile"),220,false);applyAdvice.Click+=(_,_)=>ApplyAdvice();
        Style(applyProfile,T("Aplicar perfil NVIDIA","Apply NVIDIA profile"),220,false);applyProfile.Click+=async(_,_)=>await ApplyNvidia();
        advisorBody.Controls.Add(Actions(applyAdvice,applyProfile),0,1);
        t.Controls.Add(SectionCard("Advisor",T("Recomendações iniciais de configuração para o hardware detectado.","Initial settings suggestions for detected hardware."),advisorBody),0,2);
        t.Controls.Add(SectionCard(T("Manutenção","Maintenance"),T("Alterações bloqueadas durante uma sessão de jogo.","Changes are blocked during a game session."),Actions(Nav(T("Atualizar VEXOR","Update VEXOR"),()=>ShowPage("selfupdate")),Nav(T("Restaurar runtime anterior","Restore previous runtime"),()=>RestoreRunner()))),0,3);
        var s=Page("selfupdate",65,38,48,38,48,42,52,65,55,-100);Heading(s,T("Atualização do VEXOR","VEXOR update"));
        s.Controls.Add(Txt(T("GitHub público (proprietário/repositório)","Public GitHub (owner/repository)"),10,true),0,1);
        repoInput.BorderStyle=BorderStyle.None;repoInput.Dock=DockStyle.Fill;repoInput.BackColor=PanelBg;repoInput.ForeColor=Ink;repoInput.PlaceholderText="usuario/Vexor";s.Controls.Add(repoInput,0,2);
        s.Controls.Add(Txt(T("Thumbprint do certificado do publicador","Publisher certificate thumbprint"),10,true),0,3);
        publisherInput.BorderStyle=BorderStyle.None;publisherInput.Dock=DockStyle.Fill;publisherInput.BackColor=PanelBg;publisherInput.ForeColor=Ink;publisherInput.PlaceholderText="SHA-1 do certificado Authenticode";s.Controls.Add(publisherInput,0,4);
        autoStudio.Text=T("Instalar atualizações assinadas automaticamente ao abrir","Install signed updates automatically at startup");autoStudio.Dock=DockStyle.Fill;s.Controls.Add(autoStudio,0,5);
        s.Controls.Add(Nav(T("Salvar e verificar","Save and check"),()=>{var v=repoInput.Text.Trim();var cert=publisherInput.Text.Trim().Replace(" ","").ToUpperInvariant();if(!Management.ValidRepo(v)||!Regex.IsMatch(cert,@"^[A-F0-9]{40}$"))throw new ArgumentException("Informe repositório e thumbprint válidos.");Directory.CreateDirectory(state);File.WriteAllText(RepoPath,v);File.WriteAllText(PublisherPath,cert);File.WriteAllText(AutoPath,autoStudio.Checked?"1":"0");selfChecked=false;CheckReleases();}),0,6);
        selfLabel.Dock=DockStyle.Fill;selfLabel.ForeColor=Muted;s.Controls.Add(selfLabel,0,7);
        Style(installSelf,T("Instalar atualização assinada","Install signed update"),240,false);installSelf.Dock=DockStyle.Fill;installSelf.Enabled=false;installSelf.Click+=async(_,_)=>await DownloadSelf(false);s.Controls.Add(installSelf,0,8);
        s.Controls.Add(Txt("Versão "+StudioVersion+". Exige MSI assinado, certificado fixado e SHA-256 da release.",10,false,Muted),0,9);
        try{repoInput.Text=Repo;if(File.Exists(PublisherPath))publisherInput.Text=File.ReadAllText(PublisherPath);autoStudio.Checked=File.Exists(AutoPath)&&File.ReadAllText(AutoPath)=="1";}catch{}
    }
    async void CheckReleases()
    {
        if(managementBusy)return;managementBusy=true;available=null;selfRelease=null;updateLabel.Text=T("Consultando GitHub…","Checking GitHub…");installRunner.Enabled=false;installSelf.Enabled=false;
        try{available=await Management.Latest(Management.Upstream);updateLabel.Text=$"Larp instalado: {InstalledTag()} · GitHub: {available.Tag}\r\n"+(RunnerUpdateNeeded(available)?T("Atualização disponível. FULL preserva dados externos.","Update available. FULL preserves external data."):T("Nenhuma versão estável mais recente identificada.","No newer stable version found."));}
        catch(Exception ex){updateLabel.Text="Consulta Larp: "+ex.Message;}
        try{var repo=Repo;if(Management.ValidRepo(repo)){selfRelease=await Management.Latest(repo);selfLabel.Text=$"VEXOR {StudioVersion} · GitHub {selfRelease.Tag}";installSelf.Enabled=Management.Newer(selfRelease.Tag,StudioVersion)&&SelfAsset()!=null;}else selfLabel.Text=T("Defina o repositório público para ativar a consulta automática.","Set the public repository to enable automatic checks.");}
        catch(Exception ex){selfLabel.Text="Consulta Studio: "+ex.Message;}
        finally{managementBusy=false;RefreshManagement();}
    if(!selfChecked){selfChecked=true;if(autoStudio.Checked&&installSelf.Enabled&&!SessionActive)await DownloadSelf(true);}
    }
    Asset? SelfAsset()=>selfRelease?.Assets.FirstOrDefault(a=>Regex.IsMatch(a.Name,@"^Vexor-[\d.]+-win-x64\.msi$",RegexOptions.IgnoreCase)&&Management.HasDigest(a));
    void RefreshManagement()
    {
        var gpu=gpuValue.Text;
        nvidia=gpu.Contains("RTX",StringComparison.OrdinalIgnoreCase)||gpu.Contains("NVIDIA",StringComparison.OrdinalIgnoreCase)||gpu.Contains("GTX",StringComparison.OrdinalIgnoreCase);
        amd=gpu.Contains("AMD",StringComparison.OrdinalIgnoreCase)||gpu.Contains("Radeon",StringComparison.OrdinalIgnoreCase);
        double mb=0;if(double.TryParse(vramValue.Text.Split(' ')[0],out var gb))mb=gb*1024;
        double free=0;try{free=new DriveInfo(Path.GetPathRoot(root)!).AvailableFreeSpace/1073741824d;}catch{}
        double ram=0;try{ram=new Microsoft.VisualBasic.Devices.ComputerInfo().TotalPhysicalMemory/1073741824d;}catch{}
        advice=Management.Recommend(gpu,mb,ram,free);
        advisorLabel.Text=$"{advice.Console} · {advice.Fps} FPS · {advice.Upscaler.ToUpperInvariant()} {advice.Mode} · Heap {advice.Heap} MiB\r\n{advice.Reason}";
        applyAdvice.Enabled=!managementBusy&&!SessionActive&&ManagedRunner&&(nvidia||amd);
        applyProfile.Enabled=!managementBusy&&!SessionActive&&nvidia&&advice.Heap>0&&ManagedRunner;
        installSelf.Enabled=!managementBusy&&!SessionActive&&selfRelease!=null&&Management.Newer(selfRelease.Tag,StudioVersion)&&SelfAsset()!=null; installRunner.Enabled=!managementBusy&&!SessionActive&&ManagedRunner&&(nvidia||amd)&&available!=null&&RunnerUpdateNeeded(available)&&Management.SelectAsset(available.Assets,nvidia)!=null;
    }
    void ApplyAdvice()
    {
        if(SessionActive||advice==null||managementBusy||!ManagedRunner)return;
        if(MessageBox.Show(this,advisorLabel.Text+"\r\n\r\nAplicar configurações conservadoras e criar backup?","Perfil adaptativo",MessageBoxButtons.YesNo)!=DialogResult.Yes)return;
        try{
            var a=advice;var manifest=System.Xml.Linq.XDocument.Load(Path.Combine(Path.GetDirectoryName(game.Text)!,"MicrosoftGame.Config"));var id=manifest.Descendants().FirstOrDefault(x=>x.Name.LocalName=="TitleId")?.Value??"";if(!Regex.IsMatch(id,@"^[A-Fa-f0-9]{8}$"))throw new InvalidDataException("TitleId não reconhecido.");var f=Path.Combine(DataDir,id.ToUpperInvariant(),"settings.ini");
            if(!File.Exists(f))throw new FileNotFoundException("Configuração existente não encontrada; abra o menu F10 após a primeira sessão.");
            var old=File.ReadAllText(f);var next=old;
            foreach(var kv in new Dictionary<string,string>{{"upscaler",a.Upscaler},{"upscaler_mode",a.Mode},{"reflex","off"},{"nvapi_cvv","off"},{"frame_generation","off"}}){var pattern=@"(?m)^"+kv.Key+@"\s*=[^\r\n]*";if(Regex.Matches(next,pattern).Count!=1)throw new InvalidDataException("Configuração desconhecida: "+kv.Key);next=Regex.Replace(next,pattern,kv.Key+" = "+kv.Value);}
            File.Copy(f,f+".backup-"+DateTime.Now.ToString("yyyyMMdd-HHmmss-fff"));var tmp=f+".new";File.WriteAllText(tmp,next);File.Move(tmp,f,true);
            console.SelectedItem=a.Console;fps.SelectedItem=a.Fps;budget.SelectedItem=a.Budget;dred.Checked=true;SavePreferences();MessageBox.Show(this,"Perfil aplicado. Teste antes de elevar a qualidade.");
        }catch(Exception ex){MessageBox.Show(this,ex.Message);}
    }
    async Task ApplyNvidia()
    {
        if(SessionActive||!ManagedRunner||advice==null||advice.Heap==0)return;
        if(MessageBox.Show(this,$"Configurar perfil do Larp com {advice.Heap} MiB? O Windows solicitará elevação.","NVIDIA",MessageBoxButtons.YesNo)!=DialogResult.Yes)return;
        managementBusy=true;RefreshManagement();
        try{var si=new ProcessStartInfo(DefaultRunner){UseShellExecute=true,Verb="runas"};si.ArgumentList.Add("nv-profile");si.ArgumentList.Add("--mb");si.ArgumentList.Add(advice.Heap.ToString());using var p=Process.Start(si)??throw new Exception("Falha ao iniciar comando.");await p.WaitForExitAsync();if(p.ExitCode!=0)throw new Exception("Código "+p.ExitCode);RefreshHardware();MessageBox.Show(this,"Comando concluído. Consulte o valor verificado na tela inicial.");}catch(Exception ex){MessageBox.Show(this,ex.Message);}finally{managementBusy=false;RefreshManagement();}
    }
    async Task InstallRunner()
    {
        if(SessionActive||!ManagedRunner||available==null||!RunnerUpdateNeeded(available))return;
        var release=available;var asset=Management.SelectAsset(release.Assets,nvidia);if(asset==null)return;
        if(MessageBox.Show(this,$"Instalar {release.Tag} usando {asset.Name}?\r\nPode exigir recompilação de shaders. A versão anterior será mantida para rollback.","Atualização",MessageBoxButtons.YesNo)!=DialogResult.Yes)return;
        managementBusy=true;RefreshManagement();string work=Path.Combine(root,"update-stage-"+Guid.NewGuid().ToString("N"));
        try{Directory.CreateDirectory(work);var zip=Path.Combine(work,"release.zip");updateLabel.Text="Baixando e validando SHA-256…";await Management.Download(asset,zip,Management.Upstream);await Task.Run(()=>Management.Extract(zip,Path.Combine(work,"payload")));
            var payload=Path.Combine(work,"payload","Larp");if(!File.Exists(Path.Combine(payload,"bin","larp.exe")))throw new InvalidDataException("Estrutura FULL não reconhecida.");
            var build=File.ReadAllText(Path.Combine(payload,"BUILD.txt"));var hash=Regex.Match(build,@"(?im)^larp\.exe SHA-256:\s*([a-f0-9]{64})");using(var f=File.OpenRead(Path.Combine(payload,"bin","larp.exe"))){if(!hash.Success||!Convert.ToHexString(System.Security.Cryptography.SHA256.HashData(f)).Equals(hash.Groups[1].Value,StringComparison.OrdinalIgnoreCase))throw new InvalidDataException("Hash interno do executável divergente.");}
            if(SessionActive)throw new InvalidOperationException("Sessão iniciada durante download; instalação cancelada.");
            // No exclusions or bypasses. Real-time protection must stay enabled; leave the staged package for inspection.
            var scan=new ProcessStartInfo("powershell.exe"){UseShellExecute=false,CreateNoWindow=true,RedirectStandardOutput=true,RedirectStandardError=true};
            scan.ArgumentList.Add("-NoProfile");scan.ArgumentList.Add("-Command");scan.ArgumentList.Add("$ErrorActionPreference='Stop'; if(-not (Get-MpComputerStatus).RealTimeProtectionEnabled){exit 2}; Start-MpScan -ScanType CustomScan -ScanPath '"+work.Replace("'","''")+"'; if(Get-MpThreatDetection | Where-Object {($_.Resources -join ' ') -like '*"+work.Replace("'","''")+"*'}){exit 3}");
            using(var p=Process.Start(scan)??throw new Exception("Defender indisponível.")){var o=p.StandardOutput.ReadToEndAsync();var e=p.StandardError.ReadToEndAsync();await p.WaitForExitAsync();await o;await e;if(p.ExitCode!=0)throw new Exception("Verificação Defender não concluída sem detecções.");}
            if(SessionActive)throw new InvalidOperationException("Sessão ativa; instalação cancelada."); using(var verified=File.OpenRead(Path.Combine(payload,"bin","larp.exe"))){if(!Convert.ToHexString(System.Security.Cryptography.SHA256.HashData(verified)).Equals(hash.Groups[1].Value,StringComparison.OrdinalIgnoreCase))throw new InvalidDataException("Executável alterado após verificação.");}
            var app=Path.Combine(root,"app","Larp");var meta=Path.Combine(root,"runner.json");var backup=Path.Combine(root,"rollback-"+Guid.NewGuid().ToString("N"));bool hadApp=Directory.Exists(app);bool hadMeta=File.Exists(meta);if(hadApp!=hadMeta)throw new InvalidDataException("Instalação anterior incompleta. Faça backup manual.");Directory.CreateDirectory(Path.GetDirectoryName(app)!);if(hadApp)Directory.CreateDirectory(backup);
            foreach(var n in new[]{"options.ini","controls.ini","game-dir.txt"}){var from=Path.Combine(app,n);if(File.Exists(from))File.Copy(from,Path.Combine(payload,n),true);}
            if(hadApp){File.Copy(meta,Path.Combine(backup,"runner.json"));Directory.Move(app,Path.Combine(backup,"Larp"));}
            try{Directory.Move(payload,app);File.WriteAllText(meta,JsonSerializer.Serialize(new{executable="Larp/bin/larp.exe",id="larp-community",source="github.com/"+Management.Upstream,version=release.Tag,installedAt=DateTime.UtcNow}));}
            catch{if(Directory.Exists(app))Directory.Move(app,Path.Combine(work,"failed-install"));if(hadApp){Directory.Move(Path.Combine(backup,"Larp"),app);File.Copy(Path.Combine(backup,"runner.json"),meta,true);}else if(File.Exists(meta))File.Delete(meta);throw;}
            updateLabel.Text="Instalado "+release.Tag+(hadApp?" · rollback em "+Path.GetFileName(backup):" · instalação inicial");RefreshHardware();
        }catch(Exception ex){updateLabel.Text="Atualização interrompida: "+ex.Message;MessageBox.Show(this,ex.Message);}
        finally{managementBusy=false;RefreshManagement();}
    }
    void RestoreRunner()
    {
        if(SessionActive||managementBusy||!ManagedRunner)return;
        try{
            if(!Directory.Exists(root))throw new InvalidOperationException("Nenhuma instalação existente.");
            var b=Directory.EnumerateDirectories(root,"rollback-*").Where(x=>File.Exists(Path.Combine(x,"runner.json"))&&File.Exists(Path.Combine(x,"Larp","bin","larp.exe"))).OrderByDescending(Directory.GetLastWriteTimeUtc).FirstOrDefault();
            if(b==null)throw new InvalidOperationException("Nenhum rollback disponível.");
            using var rollbackMeta=JsonDocument.Parse(File.ReadAllText(Path.Combine(b,"runner.json")));var rollbackTag=rollbackMeta.RootElement.GetProperty("version").GetString();var pending=Directory.Exists(Path.Combine(state,"backups","pending-verification","larp-community"))?"\r\nUm backup histórico ainda está isolado para verificação.":"";if(MessageBox.Show(this,$"Restaurar {rollbackTag}? O cache da versão atual pode ser incompatível.{pending}","Rollback",MessageBoxButtons.YesNo)!=DialogResult.Yes)return;
            var app=Path.Combine(root,"app","Larp");var meta=Path.Combine(root,"runner.json");var current=Path.Combine(root,"rollback-"+Guid.NewGuid().ToString("N"));Directory.CreateDirectory(current);
            File.Copy(meta,Path.Combine(current,"runner.json"));Directory.Move(app,Path.Combine(current,"Larp"));
            try{Directory.Move(Path.Combine(b,"Larp"),app);File.Copy(Path.Combine(b,"runner.json"),meta,true);}
            catch{if(Directory.Exists(app))Directory.Move(app,Path.Combine(b,"Larp"));Directory.Move(Path.Combine(current,"Larp"),app);File.Copy(Path.Combine(current,"runner.json"),meta,true);throw;}
            updateLabel.Text="Restaurado "+InstalledTag();RefreshHardware();RefreshManagement();
        }catch(Exception ex){MessageBox.Show(this,ex.Message);}
    }
    async Task DownloadSelf(bool automatic)
    {
        var a=SelfAsset();if(a==null||SessionActive||managementBusy||selfRelease==null||!Management.Newer(selfRelease.Tag,StudioVersion))return;
        string publisher=File.Exists(PublisherPath)?File.ReadAllText(PublisherPath).Trim():"";
        if(!Regex.IsMatch(publisher,@"^[A-Fa-f0-9]{40}$")){selfLabel.Text="Configure o certificado do publicador antes de instalar.";return;}
        if(!automatic&&MessageBox.Show(this,"Baixar e instalar o MSI assinado da release configurada?",T("Atualização do VEXOR","VEXOR update"),MessageBoxButtons.YesNo)!=DialogResult.Yes)return;
        managementBusy=true;RefreshManagement();
        try{
            var folder=Path.Combine(state,"updates",Guid.NewGuid().ToString("N"));Directory.CreateDirectory(folder);var path=Path.Combine(folder,a.Name);await Management.Download(a,path,Repo);
            var check=new ProcessStartInfo("powershell.exe"){UseShellExecute=false,CreateNoWindow=true,RedirectStandardOutput=true,RedirectStandardError=true};check.ArgumentList.Add("-NoProfile");check.ArgumentList.Add("-Command");check.ArgumentList.Add("$s=Get-AuthenticodeSignature -LiteralPath '"+path.Replace("'","''")+"'; if($s.Status -ne 'Valid' -or $s.SignerCertificate.Thumbprint -ne '"+publisher+"'){exit 3}");
            using(var v=Process.Start(check)??throw new Exception("Verificação de assinatura indisponível.")){var stdout=v.StandardOutput.ReadToEndAsync();var stderr=v.StandardError.ReadToEndAsync();await v.WaitForExitAsync();await stdout;await stderr;if(v.ExitCode!=0)throw new InvalidDataException("Assinatura inválida ou publicador diferente do configurado.");}
            if(SessionActive)throw new InvalidOperationException("Jogo ativo: instalação adiada.");
            selfLabel.Text="SHA-256 e assinatura validados. Iniciando instalador.";
            var install=new ProcessStartInfo("msiexec.exe"){UseShellExecute=true};install.ArgumentList.Add("/i");install.ArgumentList.Add(path);install.ArgumentList.Add("/passive");install.ArgumentList.Add("/norestart");
            SavePreferences();Process.Start(install);managementBusy=false;Close();
        }catch(Exception ex){selfLabel.Text="Atualização interrompida: "+ex.Message;if(!automatic)MessageBox.Show(this,ex.Message);}
        finally{managementBusy=false;if(!IsDisposed)RefreshManagement();}
    }
}
