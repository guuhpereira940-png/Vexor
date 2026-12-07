using Vexor;
static void Check(bool b,string name){if(!b)throw new Exception(name);Console.WriteLine("PASS "+name);}
Check(Management.Newer("v1.10.0","v1.2.0"),"numeric version");
Check(!Management.Newer("v1.2.0","v1.2.0"),"equal version");
Check(!Management.Newer("v2.0.0-beta","v1.2.0"),"prerelease rejected");
var n=Management.Recommend("NVIDIA GeForce RTX 3060",12288,32,61);
Check(n.Heap==2048 && n.Console=="Series S" && n.Upscaler=="dlss","RTX 3060");
Check(Management.Recommend("AMD Radeon",8192,16,20).Heap==0,"AMD no NVAPI");
Check(Management.Recommend("NVIDIA",4096,16,20).Heap==0,"low VRAM no override");
var a=new[]{new Asset("larp-v1.2.0-windows-amd-FULL.zip","https://github.com/a", "sha256:"+new string('a',64),1),new Asset("larp-v1.2.0-windows-FULL.zip","https://github.com/b","sha256:"+new string('b',64),1),new Asset("larp-v1.2.0-windows-UPDATE.zip","https://github.com/c","sha256:"+new string('c',64),1)};
Check(Management.SelectAsset(a,true)?.Name==a[1].Name,"NVIDIA full selection");
Check(Management.SelectAsset(a,false)?.Name==a[0].Name,"AMD full selection");
Check(Management.SelectAsset(new[]{a[1] with {Digest=""}},true)==null,"missing digest rejected");
Check(!Management.SafeEntry("../escape")&&!Management.SafeEntry("C:/evil")&&!Management.SafeEntry("Larp/../../evil")&&Management.SafeEntry("Larp/bin/larp.exe"),"ZIP path validation");
Check(Management.ValidRepo("owner/repo")&&!Management.ValidRepo("https://evil.test/a"),"repository validation");

Check(Management.Recommend("RTX 4090",24576,64,100).Console=="Series X","high memory profile");
var testDir=Path.Combine(Path.GetTempPath(),"Vexor-tests-"+Guid.NewGuid().ToString("N"));
Directory.CreateDirectory(testDir);
try{
var good=Path.Combine(testDir,"good.zip");
using(var z=System.IO.Compression.ZipFile.Open(good,System.IO.Compression.ZipArchiveMode.Create)){var e=z.CreateEntry("Larp/bin/test.txt");using var w=new StreamWriter(e.Open());w.Write("test");}
Management.Extract(good,Path.Combine(testDir,"valid"));
Check(File.ReadAllText(Path.Combine(testDir,"valid","Larp","bin","test.txt"))=="test","ZIP safe extraction");
var bad=Path.Combine(testDir,"bad.zip");
using(var z=System.IO.Compression.ZipFile.Open(bad,System.IO.Compression.ZipArchiveMode.Create)){z.CreateEntry("../outside.txt");}
bool rejected=false;try{Management.Extract(bad,Path.Combine(testDir,"invalid"));}catch(InvalidDataException){rejected=true;}
Check(rejected&&!File.Exists(Path.Combine(testDir,"outside.txt")),"ZIP traversal rejected before extraction");
}finally{Directory.Delete(testDir,true);}
if(args.Contains("--live")){var r=await Management.Latest(Management.Upstream);Check(!string.IsNullOrWhiteSpace(r.Tag)&&r.Assets.Length>0,"live GitHub API");Console.WriteLine("UPSTREAM "+r.Tag);}
var sample = new[]{
    "\u001b[2m2026-12-07T03:30:26.555465Z\u001b[0m INFO larp_gpu::host: times between presents over 153 frames: shortest 32.4 ms, median 33.3, 95th percentile 33.9, 99th 34.2, longest 34.3",
    "2026-12-07T03:30:26.555509Z INFO larp_gpu::host: 30.0 fps, 33.3 ms/frame (0.2 ms preparing), 11 draws/frame; dropped per frame: 0 without a host pipeline (91834 being made), 0 indirect executions; the card about 23% busy",
    "2026-12-07T03:30:26.555528Z INFO larp_gpu::host: card memory, the system's count: the card's own in use 840 MB of a budget of 11347 MB, the PC's shared with the card in use 497 MB of 15551 MB",
    "2026-12-07T03:30:31.655509Z INFO larp_gpu::host: 15.0 fps, 66.7 ms/frame; the card about 50% busy",
    "Exit: 0x00000000"
};
var priorCulture=System.Globalization.CultureInfo.CurrentCulture;
try{
    System.Globalization.CultureInfo.CurrentCulture=new("pt-BR");
    var perf=PerformanceLog.Parse(sample);
    Check(perf.Samples.Count==2 && perf.MeanFps==22.5,"performance window mean invariant culture");
    Check(perf.Samples[0].P99Ms==34.2 && perf.Samples[1].P99Ms==null,"window percentile not carried forward");
    Check(perf.Samples[0].VramUsedMb==840 && perf.Samples[1].VramUsedMb==null,"VRAM only observed window");
    Check(perf.Samples[0].PendingPipelines==91834 && perf.Samples[1].PendingPipelines==null,"pipeline counts not invented");
    Check(perf.ExitCode=="00000000" && perf.Samples[1].GpuBusyPercent==50,"exit and GPU");
    var empty=PerformanceLog.Parse(new[]{"unrecognized","Exit: 0xC0000005"});
    Check(empty.MeanFps==null && empty.ExitCode=="C0000005","no fabricated measurements");
    Check(PerformanceLog.Parse(new[]{"not telemetry 60 fps, 16.7 ms/frame"}).Samples.Count==0,"ignore unrelated lines");
}finally{System.Globalization.CultureInfo.CurrentCulture=priorCulture;}
if(args.Contains("--performance-live")){
    var logdir=Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),"Vexor","logs");
    foreach(var path in Directory.EnumerateFiles(logdir,"*.log").OrderBy(x=>x)){
        var p=PerformanceLog.Read(path);
        Console.WriteLine($"REAL {Path.GetFileName(path)} windows={p.Samples.Count} mean={p.MeanFps:F2} min={p.Samples.Select(x=>x.Fps).DefaultIfEmpty().Min():F1} max={p.Samples.Select(x=>x.Fps).DefaultIfEmpty().Max():F1} exit={p.ExitCode??"unknown"}");
    }
}

Check(VexorPaths.RuntimeRoot("larp-community")==Path.Combine(VexorPaths.StateRoot,"runners","larp-community"),"independent runtime path"); bool invalidId=false;try{VexorPaths.RuntimeRoot("../escape");}catch(ArgumentException){invalidId=true;}Check(invalidId,"reject runtime path traversal"); Check(RuntimeCatalog.LarpCity.Repository=="larpcity/larp","official runtime repository");




const string trackerFixture="""{"efforts":[{"id":"blocked","repo":"example/removed","stats":{"missing":true}},{"id":"legal","repo":"example/dmca","stats":{"dmca":{"date":"2026-12-01"}}}],"flagged":[{"repo":"example/flagged"}]}""";
const string communityFixture="""{"updated":"2026-12-07T12:00:00Z","builds":{"a":{"name":"A","repo":"example/a","status":"testing","reports":20,"lab":{"score":80},"gta":{"vramGb":8,"ramGb":16},"byVendor":{"NVIDIA":{"reports":10,"fps":20},"AMD":{"reports":2,"fps":80}},"worksShare":0.9},"b":{"name":"B","repo":"example/b","status":"testing","reports":30,"lab":{"score":90},"gta":{"vramGb":24,"ramGb":64},"byVendor":{"NVIDIA":{"reports":10,"fps":20}}},"removed":{"name":"Removed","repo":"example/removed","status":"testing","reports":99,"lab":{"score":99}},"flagged":{"name":"Flagged","repo":"example/flagged","status":"testing","reports":99,"lab":{"score":99}},"dmca":{"name":"DMCA","repo":"example/dmca","status":"testing","reports":99,"lab":{"score":99}},"bad":{"name":"Bad","repo":"https://evil.example/a","status":"testing","reports":99,"lab":{"score":99}}}}""";
var entries=CommunityCatalog.Parse(trackerFixture,communityFixture,"NVIDIA",12,24);
Check(entries.Length==2,"catalog rejects removed flagged DMCA and invalid repositories");
Check(entries[0].Repo=="example/a","catalog penalizes observed memory exceeding hardware");
Check(CommunityCatalog.Parse(trackerFixture,communityFixture,"AMD",12,24).All(e=>e.VendorFps==null),"catalog no FPS estimate with insufficient reports");
Check(CommunityCatalog.Vendor("RTX 3060")=="NVIDIA"&&CommunityCatalog.Vendor("Radeon RX 6800")=="AMD","catalog detects hardware vendor");
if(args.Contains("--catalog-live")){
 using var ct=new CancellationTokenSource(TimeSpan.FromSeconds(60));
 var live=await CommunityCatalog.Fetch("NVIDIA",12,24,ct.Token);
 Console.WriteLine($"CATALOG {live.Updated} entries={live.Entries.Length} verified={live.Entries.Count(x=>x.RepositoryVerified)}");
 foreach(var e in live.Entries)Console.WriteLine($"{e.Name} | Lab {e.Score} | vendor FPS {e.VendorFps} | vendor reports {e.VendorReports}");
}
var libraryTest=Path.Combine(Path.GetTempPath(),"vexor-library-test-"+Guid.NewGuid().ToString("N"));
try{
 Directory.CreateDirectory(libraryTest);var file=Path.Combine(libraryTest,"library.json");var exe=Path.Combine(libraryTest,"Example.exe");File.WriteAllText(exe,"test fixture, never executed");
 Check(GameLibrary.Load(file).Length==0,"first launch empty library");
 var games=GameLibrary.Add([],exe);Check(games.Length==1&&games[0].Name=="Example","add installed executable");
 Check(GameLibrary.Add(games,exe).Length==1,"duplicate path ignored");
 GameLibrary.Save(file,games);Check(GameLibrary.Load(file).SequenceEqual(games),"persist local library");
 var configured=games[0] with {Arguments="--example",WorkingDirectory=libraryTest}; GameLibrary.Save(file,[configured]); var restored=GameLibrary.Load(file)[0]; Check(restored==configured,"per-game profile roundtrip"); var start=GameLibrary.StartInfo(restored); Check(start.Arguments=="--example"&&start.WorkingDirectory==libraryTest&&!start.UseShellExecute,"native launch respects profile without shell");
 var history=Path.Combine(libraryTest,"history.jsonl");var now=DateTimeOffset.UtcNow;LocalSessions.Append(history,new(exe,now,now.AddSeconds(10),0)); Check(LocalSessions.ForGame(history,exe).Length==1&&LocalSessions.ForGame(history,exe+".other").Length==0,"per-game session history isolated");
 GameLibrary.Save(file,[]);Check(GameLibrary.Load(file).Length==0&&File.Exists(exe),"remove library entry preserves executable");
 bool bad=false;try{GameLibrary.Add([],"not-an-executable.txt");}catch(ArgumentException){bad=true;}Check(bad,"reject invalid game path");
}finally{Directory.Delete(libraryTest,true);}
Console.WriteLine("ALL PASS");
