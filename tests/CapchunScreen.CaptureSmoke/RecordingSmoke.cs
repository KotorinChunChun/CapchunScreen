using System.Diagnostics;
using System.Globalization;
using System.Text.RegularExpressions;
using CapchunScreen.Capture;
using CapchunScreen.Input;
using CapchunScreen.Recording;
using CapchunScreen.Storage;

namespace CapchunScreen.CaptureSmoke;

internal static class RecordingSmoke
{
    private const int Fps = 15;
    private static readonly InputSample MarkerInput = new(10, 20, "L-Click", "Ctrl,C");

    internal static async Task RunAsync(Form window, CaptureTarget target, DesktopAccessGuard guard, string directory, string ffmpeg)
    {
        string recordings = Path.Combine(directory, "録画");
        if (Directory.Exists(recordings) && Directory.EnumerateFileSystemEntries(recordings).Any())
            throw new IOException("新しい証跡フォルダーを指定してください。録画済みのファイルは変更しません。");

        var limit = TimeSpan.FromSeconds(8);
        using var stop = new CancellationTokenSource(TimeSpan.FromSeconds(20));
        using var scene = new MarkedCapture(CaptureFactory.Create(target, exclusiveWindow: true, guard), target.WindowHandle);
        int previews = 0, markedPreviews = 0;
        bool requestedStop = false;
        var result = await new RecordingSession().RunAsync(scene, scene, target.WindowHandle, new RecordingOptions
        {
            FfmpegPath = ffmpeg,
            OutputDirectory = recordings,
            FramesPerSecond = Fps,
            MaximumDuration = limit,
            RecordInput = true
        }, stop.Token, preview =>
        {
            using (preview)
            {
                if (++previews == 3)
                    window.BeginInvoke((Action)(() => window.BackColor = Color.Magenta));
                if (IsMarker(preview.GetPixel(preview.Width / 2, preview.Height / 2)) && ++markedPreviews == 3)
                {
                    requestedStop = true;
                    stop.Cancel();
                }
            }
        });

        Require(requestedStop && result.InterruptionReason is null && result.DurationSeconds < limit.TotalSeconds,
            "上限や中断ではなく、専用窓の録画中に明示した停止要求で正常保存");
        string? tsv = result.TsvPath;
        var items = RecordingFiles.List(recordings);
        Require(items.Count == 1 && items[0].VideoPath == result.VideoPath && items[0].Bytes > 0 &&
            tsv is not null && items[0].TsvPath == tsv && File.Exists(tsv) && Directory.GetFiles(recordings).Length == 2,
            "完成MP4と同名TSVだけを通常の録画一覧へ反映");

        var lines = File.ReadAllLines(tsv!);
        var rows = lines.Skip(1).Select(line => line.Split('\t')).ToArray();
        Require(lines.FirstOrDefault() == "timestamp\tframe\tx\ty\tclick\tkeys" &&
            rows.LongLength == result.Frames && rows.Select((row, index) =>
                row.Length == 6 && row[0] == (index / (double)Fps).ToString("F3", CultureInfo.InvariantCulture) &&
                row[1] == index.ToString(CultureInfo.InvariantCulture)).All(valid => valid),
            "TSVの行数・フレーム番号・時刻が録画結果と一致");
        var eventFrames = rows.Select((row, index) => (row, index))
            .Where(item => item.row[4] != "None" || item.row[5] != "None").ToArray();
        Require(eventFrames.Length == 1 && eventFrames[0].row is [_, _, "10", "20", "L-Click", "Ctrl,C"],
            "専用窓だけに対応づけた合成イベントを1回記録");

        var (decoded, presentationTimes) = await DecodeCenterAsync(ffmpeg, result.VideoPath);
        const int bytesPerFrame = 2 * 2 * 3;
        Require(decoded.LongLength == result.Frames * bytesPerFrame, "MP4を全フレーム復号し、TSVとフレーム数が一致");
        Require(presentationTimes.Length == rows.Length && presentationTimes.Select((time, index) =>
            Math.Abs(time - double.Parse(rows[index][0], CultureInfo.InvariantCulture)) <= 0.00051).All(matches => matches),
            "復号MP4の表示時刻とTSV時刻が、TSVのミリ秒丸めの範囲内で一致");
        var colors = Enumerable.Range(0, rows.Length)
            .Select(index => Color.FromArgb(decoded[index * bytesPerFrame], decoded[index * bytesPerFrame + 1],
                decoded[index * bytesPerFrame + 2])).ToArray();
        int eventFrame = eventFrames[0].index;
        Require(eventFrame > 0 && eventFrame < colors.Length - 1 &&
            colors.Take(eventFrame).All(IsGreen) && colors.Skip(eventFrame).All(IsMarker),
            "復号MP4の緑→マゼンタへの切替フレームがTSVのイベント行と一致");
        Console.WriteLine($"WGC録画: {result.Frames}フレーム / 同期イベント: フレーム{eventFrame}、{rows[eventFrame][0]}秒");
        Console.WriteLine($"動画: {result.VideoPath}\n操作履歴: {tsv}");
    }

    private static async Task<(byte[] Pixels, double[] PresentationTimes)> DecodeCenterAsync(string ffmpeg, string video)
    {
        var start = new ProcessStartInfo(ffmpeg)
        {
            UseShellExecute = false, CreateNoWindow = true, RedirectStandardOutput = true, RedirectStandardError = true
        };
        foreach (string argument in new[] { "-nostdin", "-hide_banner", "-nostats", "-v", "info", "-xerror", "-i", video,
            "-map", "0:v:0", "-vf", "crop=2:2,showinfo,format=rgb24", "-fps_mode", "passthrough",
            "-c:v", "rawvideo", "-threads", "1", "-f", "rawvideo", "pipe:1" })
            start.ArgumentList.Add(argument);
        using var process = Process.Start(start) ?? throw new IOException("FFmpegを起動できません。");
        using var output = new MemoryStream();
        using var deadline = new CancellationTokenSource(TimeSpan.FromSeconds(30));
        var read = process.StandardOutput.BaseStream.CopyToAsync(output, deadline.Token);
        var error = process.StandardError.ReadToEndAsync(deadline.Token);
        try { await Task.WhenAll(process.WaitForExitAsync(deadline.Token), read, error); }
        catch (OperationCanceledException)
        {
            if (!process.HasExited) process.Kill(entireProcessTree: true);
            throw new TimeoutException("録画のデコードが時間内に完了しませんでした。");
        }
        string diagnostics = await error;
        if (process.ExitCode != 0) throw new IOException(diagnostics);
        var presentationTimes = Regex.Matches(diagnostics, @"\bpts_time:(-?\d+(?:\.\d+)?)\b")
            .Select(match => double.Parse(match.Groups[1].Value, CultureInfo.InvariantCulture)).ToArray();
        return (output.ToArray(), presentationTimes);
    }

    private static void Require(bool condition, string description)
    {
        if (!condition) throw new InvalidDataException("FAIL: " + description);
        Console.WriteLine("PASS: " + description);
    }

    private static bool IsMarker(Color color) => color.R > 160 && color.B > 160 && color.G < 90;
    private static bool IsGreen(Color color) => color.G > 140 && color.R < 100 && color.B < 120;

    // 実際にWGCで取得した色切替を合成入力に変える。OSへの入力注入・実入力の監視は行わない。
    private sealed class MarkedCapture(IFrameSource source, nint window) : IFrameSource, IInputSource
    {
        private bool marked;
        private bool emitted;

        public CapturedFrame Capture(CancellationToken cancellationToken)
        {
            var frame = source.Capture(cancellationToken);
            try
            {
                marked = IsMarker(frame.Image.GetPixel(frame.Image.Width / 2, frame.Image.Height / 2));
                return frame;
            }
            catch { frame.Dispose(); throw; }
        }

        public InputSample Consume(Rectangle bounds, nint targetWindow)
        {
            if (targetWindow != window) throw new InvalidOperationException("録画対象が専用窓と一致しません。");
            if (!marked || emitted) return new(-1, -1, "None", "None");
            emitted = true;
            return MarkerInput;
        }

        public void Dispose() => source.Dispose();
    }
}
