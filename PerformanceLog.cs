using System.Globalization;
using System.Text.RegularExpressions;
namespace Vexor;

public sealed record PerformanceSample(DateTimeOffset Time, double Fps, double FrameMs,
    double? P95Ms, double? P99Ms, int? GpuBusyPercent, int? PendingPipelines,
    int? VramUsedMb = null, int? VramBudgetMb = null);
public sealed record PerformanceReport(IReadOnlyList<PerformanceSample> Samples, string? ExitCode)
{
    public double? MeanFps => Samples.Count == 0 ? null : Samples.Average(x => x.Fps);
}
public static class PerformanceLog
{
    static readonly Regex Ansi = new(@"\x1B\[[0-?]*[ -/]*[@-~]", RegexOptions.Compiled);
    static readonly Regex Host = new(@"^(?<time>\S+)\s+INFO\s+larp_gpu::host:\s*(?<message>.*)$", RegexOptions.Compiled);
    static readonly Regex Fps = new(@"^(?<fps>\d+(?:\.\d+)?) fps, (?<ms>\d+(?:\.\d+)?) ms/frame", RegexOptions.Compiled);
    static readonly Regex Percentiles = new(@"^times between presents over \d+ frames:.*?95th percentile (?<p95>\d+(?:\.\d+)?), 99th (?<p99>\d+(?:\.\d+)?)", RegexOptions.Compiled);
    static readonly Regex Memory = new(@"^card memory, the system's count: the card's own in use (?<used>\d+) MB of a budget of (?<budget>\d+) MB", RegexOptions.Compiled);
    static readonly Regex Busy = new(@"the card about (?<n>\d+)% busy", RegexOptions.Compiled);
    static readonly Regex Pending = new(@"\((?<n>\d+) being made\)", RegexOptions.Compiled);
    static readonly Regex Exit = new(@"^Exit: 0x(?<code>[0-9A-Fa-f]{8})\s*$", RegexOptions.Compiled);
    static double Number(Match m, string name) => double.Parse(m.Groups[name].Value, CultureInfo.InvariantCulture);
    static int? Integer(Match m, string name) => int.TryParse(m.Groups[name].Value, NumberStyles.None, CultureInfo.InvariantCulture, out int n) ? n : null;
    public static PerformanceReport Read(string path)
    {
        using var stream = new FileStream(path, FileMode.Open, FileAccess.Read, FileShare.ReadWrite | FileShare.Delete);
        using var reader = new StreamReader(stream);
        IEnumerable<string> Lines(){string? line; while ((line=reader.ReadLine())!=null) yield return line;}
        return Parse(Lines());
    }
    public static PerformanceReport Parse(IEnumerable<string> lines)
    {
        var samples = new List<PerformanceSample>();
        (DateTimeOffset time,double p95,double p99)? pending = null;
        string? exit = null;
        foreach (var raw in lines)
        {
            var line = Ansi.Replace(raw, "");
            var end = Exit.Match(line);
            if (end.Success){exit=end.Groups["code"].Value.ToUpperInvariant();continue;}
            var host = Host.Match(line);
            if (!host.Success || !DateTimeOffset.TryParse(host.Groups["time"].Value, CultureInfo.InvariantCulture, DateTimeStyles.AssumeUniversal, out var time)) continue;
            var message = host.Groups["message"].Value;
            var p = Percentiles.Match(message);
            if(p.Success){pending=(time,Number(p,"p95"),Number(p,"p99"));continue;}
            var f=Fps.Match(message);
            if(f.Success)
            {
                var matched=pending is { } previous && time>=previous.time && time-previous.time<=TimeSpan.FromSeconds(1);
                var gpu=Integer(Busy.Match(message),"n");
                samples.Add(new(time,Number(f,"fps"),Number(f,"ms"),matched?pending!.Value.p95:null,matched?pending!.Value.p99:null,gpu is >=0 and <=100?gpu:null,Integer(Pending.Match(message),"n")));
                pending=null;
                continue;
            }
            var mem=Memory.Match(message);
            if(mem.Success && samples.Count>0 && time>=samples[^1].Time && time-samples[^1].Time<=TimeSpan.FromSeconds(1))
                samples[^1]=samples[^1] with {VramUsedMb=Integer(mem,"used"),VramBudgetMb=Integer(mem,"budget")};
        }
        return new(samples.AsReadOnly(),exit);
    }
}
