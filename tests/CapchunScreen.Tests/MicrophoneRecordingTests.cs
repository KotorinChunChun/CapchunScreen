using System.Buffers.Binary;
using System.Globalization;
using System.Text.Json;
using CapchunScreen.Capture;
using CapchunScreen.Input;
using CapchunScreen.Recording;
using CapchunScreen.Storage;

namespace CapchunScreen.Tests;

internal static class MicrophoneRecordingTests
{
    private const int Fps = 15;
    private const int Rate = PcmTimeline.SampleRate;
    private const double ToneStart = 0.2;

    public static async Task RunAsync(string ffmpeg, string? ffprobe, string root, string silentVideo, Action<bool, string> check)
    {
        if (ffprobe is not null)
        {
            using var silent = await ProbeAsync(ffprobe, silentVideo, ["-show_entries", "stream=codec_type"]);
            check(!silent.RootElement.GetProperty("streams").EnumerateArray().Any(s => s.GetProperty("codec_type").GetString() == "audio"),
                "マイクOFFの既存録画経路では音声トラックがない");
        }

        string directory = Path.Combine(root, "マイク音声");
        using var scene = new Scene();
        var session = new RecordingSession();
        var options = new RecordingOptions
        {
            OutputDirectory = directory, FfmpegPath = ffmpeg, FramesPerSecond = Fps, RecordMicrophone = true,
            MaximumDuration = TimeSpan.FromSeconds(0.8)
        };
        foreach (string container in new[] { "mp4", "mkv" })
        {
            using var stop = new CancellationTokenSource();
            int displayed = 0;
            bool manualStop = container == "mkv";
            var result = await session.RunAsync(scene, scene, 0, options with { Container = container, MaximumDuration = manualStop ? TimeSpan.FromSeconds(10) : options.MaximumDuration }, stop.Token,
                image =>
                {
                    image.Dispose();
                    if (manualStop && ++displayed == 7)
                        stop.Cancel();
                }, InjectTone);
            var rows = File.ReadAllLines(result.TsvPath!);
            check(result.InterruptionReason is null && stop.IsCancellationRequested == manualStop &&
                rows[0] == "timestamp\tframe\tx\ty\tclick\tkeys" && rows.LongLength == result.Frames + 1 &&
                rows.Length > 4 && rows[4].StartsWith("0.200\t3\t", StringComparison.Ordinal), $"{container}の録画と6列TSVを同期して停止");
            string raw = Path.Combine(root, $"microphone-{container}.pcm");
            await Program.ProcessOutput(ffmpeg, ["-hide_banner", "-v", "error", "-i", result.VideoPath,
                "-map", "0:a:0", "-f", "s16le", raw]);
            byte[] pcm = File.ReadAllBytes(raw);
            int onset = 0;
            while (onset < pcm.Length / 2 && SampleAmplitude(pcm, onset) < 2000) onset++;
            check(Math.Abs(onset / (double)Rate - ToneStart) < .005 &&
                Amplitude(pcm, .21, .25) > 4000 && Amplitude(pcm, .34, .38) < 100,
                $"{container}の先頭音声トラックの合成音はTSVの0.200秒から±5ms以内に開始");
            check(Math.Abs(pcm.Length / 2d / Rate - result.DurationSeconds) <= 1024d / Rate + .001 &&
                Amplitude(pcm, .39, result.DurationSeconds) < 100, $"{container}の音声長を動画に揃え、停止後の音を含めない");
            if (ffprobe is not null)
            {
                using var probe = await ProbeAsync(ffprobe, result.VideoPath, ["-count_frames", "-show_entries",
                    "stream=codec_type,codec_name,start_time,nb_read_frames"]);
                var streams = probe.RootElement.GetProperty("streams");
                check(streams.GetArrayLength() == 2 && streams[0].GetProperty("codec_type").GetString() == "video" &&
                    long.Parse(streams[0].GetProperty("nb_read_frames").GetString()!, CultureInfo.InvariantCulture) == result.Frames &&
                    streams[1].GetProperty("codec_name").GetString() == (manualStop ? "pcm_s16le" : "aac") &&
                    streams.EnumerateArray().All(s => Math.Abs(double.Parse(s.GetProperty("start_time").GetString()!,
                        CultureInfo.InvariantCulture)) <= .001), $"{container}の映像と先頭音声トラックの開始時刻は0秒");
                using var frameProbe = await ProbeAsync(ffprobe, result.VideoPath, ["-select_streams", "v:0", "-show_frames",
                    "-show_entries", "frame=best_effort_timestamp_time"]);
                var frameTimes = frameProbe.RootElement.GetProperty("frames");
                check(frameTimes.GetArrayLength() == rows.Length - 1 && frameTimes.EnumerateArray().Select((frame, i) =>
                    Math.Abs(double.Parse(frame.GetProperty("best_effort_timestamp_time").GetString()!, CultureInfo.InvariantCulture) -
                        double.Parse(rows[i + 1].Split('\t')[0], CultureInfo.InvariantCulture)) <= .001).All(same => same),
                    $"{container}の各映像フレームの表示時刻はTSVと1ms以内で一致");
            }
        }
        check(RecordingFiles.List(directory).Count == 2 && Directory.GetFiles(directory).Length == 4,
            "停止後の一覧と保存先に完成動画と同名TSVの組だけが残る");

        string canceled = Path.Combine(root, "マイク録画取消");
        using var cancel = new CancellationTokenSource();
        bool canceledBeforeFrame = false;
        try
        {
            await session.RunAsync(scene, scene, 0, options with { OutputDirectory = canceled }, cancel.Token, null,
                (_, token) => { cancel.Cancel(); token.ThrowIfCancellationRequested(); });
        }
        catch (OperationCanceledException) { canceledBeforeFrame = true; }
        check(canceledBeforeFrame && !Directory.EnumerateFiles(canceled).Any(), "マイク準備中の取消で動画・TSVを公開しない");

        bool microphoneFailed = false;
        try
        {
            await session.RunAsync(scene, scene, 0, options with { OutputDirectory = canceled }, CancellationToken.None, null,
                (begin, _) => { begin(); throw new IOException("合成マイクの切断"); });
        }
        catch (InvalidOperationException ex) when (ex.InnerException is IOException) { microphoneFailed = true; }
        check(microphoneFailed && !Directory.EnumerateFiles(canceled).Any(), "マイク切断で映像だけの録画を成功として公開しない");
    }

    private static async Task<JsonDocument> ProbeAsync(string executable, string video, string[] arguments) =>
        JsonDocument.Parse(await Program.ProcessOutput(executable, ["-v", "error", ..arguments, "-of", "json", video]));

    private static void InjectTone(Func<PcmTimeline> begin, CancellationToken token)
    {
        PcmTimeline timeline = begin();
        byte[] tone = new byte[Rate * 2 * 8 / 100];
        for (int i = 0; i < tone.Length / 2; i++)
            BinaryPrimitives.WriteInt16LittleEndian(tone.AsSpan(i * 2), (short)(12000 * Math.Sin(2 * Math.PI * 1000 * i / Rate)));
        timeline.WritePacket(timeline.Origin - TimeSpan.FromSeconds(.12).Ticks, tone.Length / 2, tone);
        timeline.WritePacket(timeline.Origin + TimeSpan.FromSeconds(ToneStart).Ticks, tone.Length / 2, tone);
        token.WaitHandle.WaitOne();
        // 手動停止が0.9秒を超える場合も、停止後のパケットで切り捨てを検査する。
        long afterStop = (long)((Int128)System.Diagnostics.Stopwatch.GetTimestamp() *
            TimeSpan.TicksPerSecond / System.Diagnostics.Stopwatch.Frequency);
        timeline.WritePacket(afterStop, tone.Length / 2, tone);
    }

    private static int Amplitude(byte[] pcm, double from, double to)
    {
        int maximum = 0;
        for (int i = (int)(from * Rate); i < Math.Min((int)(to * Rate), pcm.Length / 2); i++)
            maximum = Math.Max(maximum, SampleAmplitude(pcm, i));
        return maximum;
    }

    private static int SampleAmplitude(byte[] pcm, int sample) =>
        Math.Abs((int)BinaryPrimitives.ReadInt16LittleEndian(pcm.AsSpan(sample * 2)));

    private sealed class Scene : IFrameSource, IInputSource
    {
        public CapturedFrame Capture(CancellationToken token)
        {
            token.ThrowIfCancellationRequested();
            var image = new Bitmap(96, 64);
            using var graphics = Graphics.FromImage(image);
            graphics.Clear(Color.Navy);
            return new(image, new Rectangle(0, 0, 96, 64));
        }

        public InputSample Consume(Rectangle bounds, nint targetWindow) => new(10, 20, "L-Click", "Ctrl,C");
        public void Dispose() { }
    }
}
