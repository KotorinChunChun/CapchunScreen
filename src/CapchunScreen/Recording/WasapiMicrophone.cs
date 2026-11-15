using System.Runtime.InteropServices;

namespace CapchunScreen.Recording;

internal static class WasapiMicrophone
{
    private const int CaptureEndpoint = 1, ConsoleRole = 0, InProcessServer = 1;
    private const uint AutoConvertPcm = 0x80000000, SrcDefaultQuality = 0x08000000;
    private const uint Silent = 0x2, TimestampError = 0x4;

    public static void Capture(Func<PcmTimeline> begin, CancellationToken stop)
    {
        object? enumerator = null, device = null, client = null, service = null;
        try
        {
            enumerator = new MMDeviceEnumerator();
            ((IMMDeviceEnumerator)enumerator).GetDefaultAudioEndpoint(CaptureEndpoint, ConsoleRole, out var endpoint);
            device = endpoint;
            endpoint.Activate(typeof(IAudioClient).GUID, InProcessServer, 0, out client);
            var audio = (IAudioClient)client;
            var format = new WaveFormat
            {
                FormatTag = 1, Channels = 1, SamplesPerSecond = PcmTimeline.SampleRate,
                BytesPerSecond = PcmTimeline.SampleRate * PcmTimeline.BytesPerSample,
                BlockAlignment = PcmTimeline.BytesPerSample, BitsPerSample = PcmTimeline.BytesPerSample * 8
            };
            audio.Initialize(0, AutoConvertPcm | SrcDefaultQuality, TimeSpan.TicksPerSecond / 2, 0, in format, 0);
            audio.GetService(typeof(IAudioCaptureClient).GUID, out service);
            var capture = (IAudioCaptureClient)service;
            PcmTimeline timeline = begin();
            stop.ThrowIfCancellationRequested();
            audio.Start();
            try
            {
                while (!stop.WaitHandle.WaitOne(10))
                    Drain(capture, timeline, stop);
                Drain(capture, timeline, CancellationToken.None);
            }
            finally { audio.Stop(); }
        }
        finally
        {
            if (service is not null) Marshal.ReleaseComObject(service);
            if (client is not null) Marshal.ReleaseComObject(client);
            if (device is not null) Marshal.ReleaseComObject(device);
            if (enumerator is not null) Marshal.ReleaseComObject(enumerator);
        }
    }

    private static unsafe void Drain(IAudioCaptureClient capture, PcmTimeline timeline, CancellationToken stop)
    {
        // 最大1秒相当のパケットを処理し、停止・他のエラーの確認を遅らせない。
        for (int remaining = PcmTimeline.SampleRate; remaining > 0 && !stop.IsCancellationRequested;)
        {
            capture.GetNextPacketSize(out uint next);
            if (next == 0)
                break;
            capture.GetBuffer(out nint data, out uint frames, out uint flags, out _, out ulong qpc);
            if (frames == 0)
                break;
            try
            {
                int count = checked((int)frames);
                ReadOnlySpan<byte> pcm = (flags & Silent) != 0
                    ? default : new ReadOnlySpan<byte>((void*)data, checked(count * PcmTimeline.BytesPerSample));
                timeline.WritePacket((flags & TimestampError) != 0 ? null : checked((long)qpc), count, pcm);
                remaining -= count;
            }
            finally { capture.ReleaseBuffer(frames); }
        }
    }

    [StructLayout(LayoutKind.Sequential, Pack = 2)]
    private struct WaveFormat
    {
        public ushort FormatTag, Channels;
        public uint SamplesPerSecond, BytesPerSecond;
        public ushort BlockAlignment, BitsPerSample, ExtraSize;
    }

    [ComImport, Guid("BCDE0395-E52F-467C-8E3D-C4579291692E")]
    private class MMDeviceEnumerator { }

    [ComImport, Guid("A95664D2-9614-4F35-A746-DE8DB63617E6"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
    private interface IMMDeviceEnumerator
    {
        void EnumAudioEndpoints(int flow, uint state, out nint devices);
        void GetDefaultAudioEndpoint(int flow, int role, out IMMDevice endpoint);
    }

    [ComImport, Guid("D666063F-1587-4E43-81F1-B948E807363F"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
    private interface IMMDevice
    {
        void Activate(in Guid id, uint context, nint parameters, [MarshalAs(UnmanagedType.IUnknown)] out object instance);
    }

    [ComImport, Guid("1CB9AD4C-DBFA-4C32-B178-C2F568A703B2"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
    private interface IAudioClient
    {
        void Initialize(int shareMode, uint flags, long bufferDuration, long periodicity, in WaveFormat format, nint session);
        void GetBufferSize(out uint frames);
        void GetStreamLatency(out long latency);
        void GetCurrentPadding(out uint frames);
        void IsFormatSupported(int shareMode, in WaveFormat format, out nint closest);
        void GetMixFormat(out nint format);
        void GetDevicePeriod(out long defaultPeriod, out long minimumPeriod);
        void Start();
        void Stop();
        void Reset();
        void SetEventHandle(nint handle);
        void GetService(in Guid id, [MarshalAs(UnmanagedType.IUnknown)] out object service);
    }

    [ComImport, Guid("C8ADBD64-E71E-48A0-A4DE-185C395CD317"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
    private interface IAudioCaptureClient
    {
        void GetBuffer(out nint data, out uint frames, out uint flags, out ulong position, out ulong qpc);
        void ReleaseBuffer(uint frames);
        void GetNextPacketSize(out uint frames);
    }
}
