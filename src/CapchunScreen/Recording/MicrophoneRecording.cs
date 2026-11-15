using System.Diagnostics;

namespace CapchunScreen.Recording;

internal delegate void CaptureMicrophone(Func<PcmTimeline> begin, CancellationToken stop);

internal sealed class MicrophoneRecording : IAsyncDisposable
{
    private readonly FileStream _pcm;
    private readonly CancellationTokenSource _stop;
    private readonly TaskCompletionSource _ready = new(TaskCreationOptions.RunContinuationsAsynchronously);
    private readonly TaskCompletionSource<long> _origin = new(TaskCreationOptions.RunContinuationsAsynchronously);
    private readonly Task _capture;

    public MicrophoneRecording(CancellationToken stop, CaptureMicrophone capture)
    {
        // 異常終了でもWindowsが一時音声を削除する。保存一覧や共有先には置かない。
        _pcm = new FileStream(Path.Combine(Path.GetTempPath(), $"capchunscreen-{Guid.NewGuid():N}.pcm"),
            FileMode.CreateNew, FileAccess.ReadWrite, FileShare.None, 65536, FileOptions.DeleteOnClose | FileOptions.SequentialScan);
        _stop = CancellationTokenSource.CreateLinkedTokenSource(stop);
        _capture = Task.Factory.StartNew(() => Capture(capture), CancellationToken.None,
            TaskCreationOptions.LongRunning, TaskScheduler.Default);
    }

    public Task Ready => _ready.Task;

    public void Begin(long stopwatchTimestamp) => _origin.SetResult(
        (long)((Int128)stopwatchTimestamp * TimeSpan.TicksPerSecond / Stopwatch.Frequency));

    public void CheckHealth()
    {
        if (_capture.IsFaulted)
            _capture.GetAwaiter().GetResult();
    }

    public async Task<Stream> CompleteAsync(long frames, int framesPerSecond, double stoppedAt)
    {
        _stop.Cancel();
        await _capture.ConfigureAwait(false);
        long samples = (long)Math.Round(frames * (double)PcmTimeline.SampleRate / framesPerSecond);
        long length = samples * PcmTimeline.BytesPerSample;
        long recordedLength = (long)(stoppedAt * PcmTimeline.SampleRate) * PcmTimeline.BytesPerSample;
        long keep = Math.Min(length, recordedLength);
        if (_pcm.Length > keep)
            _pcm.SetLength(keep);
        _pcm.Position = _pcm.Length;
        PcmTimeline.WriteSilence(_pcm, length - _pcm.Length);
        _pcm.Position = 0;
        return _pcm;
    }

    public async ValueTask DisposeAsync()
    {
        _stop.Cancel();
        // 本来の例外は Ready / CheckHealth / CompleteAsync が伝える。
        try { await _capture.ConfigureAwait(ConfigureAwaitOptions.SuppressThrowing); }
        finally
        {
            _stop.Dispose();
            await _pcm.DisposeAsync().ConfigureAwait(false);
        }
    }

    private void Capture(CaptureMicrophone capture)
    {
        try
        {
            _stop.Token.ThrowIfCancellationRequested();
            capture(() =>
            {
                _ready.TrySetResult();
                long origin = _origin.Task.WaitAsync(_stop.Token).GetAwaiter().GetResult();
                return new PcmTimeline(_pcm, origin);
            }, _stop.Token);
        }
        catch (OperationCanceledException) when (_stop.IsCancellationRequested)
        {
            _ready.TrySetCanceled(_stop.Token);
        }
        catch (Exception ex)
        {
            var failure = new InvalidOperationException(
                $"マイク音声を録音できませんでした。Windowsの既定の入力デバイスとマイクのアクセス許可を確認してください。{Environment.NewLine}{ex.Message}", ex);
            if (!_ready.TrySetException(failure))
                throw failure;
        }
    }
}

internal sealed class PcmTimeline(Stream output, long origin)
{
    public const int SampleRate = 48000;
    public const int BytesPerSample = sizeof(short);
    public long Origin { get; } = origin;
    private long _written;
    private bool _started;

    public void WritePacket(long? timestamp, int frames, ReadOnlySpan<byte> pcm)
    {
        if (!_started && timestamp is null)
            return;
        long position = timestamp is long time
            ? (long)Math.Round((time - Origin) * (double)SampleRate / TimeSpan.TicksPerSecond)
            : _written;
        // デバイスが返す数サンプルの揺れは連続音声として扱う。
        if (_started && Math.Abs(position - _written) <= SampleRate / 500)
            position = _written;
        if (position > _written)
            WriteSilence(output, (position - _written) * BytesPerSample);
        int skip = (int)Math.Min(frames, Math.Max(0, _written - position));
        int bytes = (frames - skip) * BytesPerSample;
        if (bytes == 0)
            return;
        if (pcm.IsEmpty)
            WriteSilence(output, bytes);
        else
            output.Write(pcm.Slice(skip * BytesPerSample, bytes));
        _written = Math.Max(position, _written) + frames - skip;
        _started = true;
    }

    internal static void WriteSilence(Stream output, long bytes)
    {
        Span<byte> silence = stackalloc byte[4096];
        silence.Clear();
        while (bytes > 0)
        {
            int count = (int)Math.Min(bytes, silence.Length);
            output.Write(silence[..count]);
            bytes -= count;
        }
    }
}
