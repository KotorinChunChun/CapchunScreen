using System.Diagnostics;
using System.IO.Pipes;
using System.Runtime.InteropServices;
using System.Text.Json;
using System.Xml.Linq;
using CapchunScreen.Storage;
using CapchunScreen.UI;
using KotorinToys.Integration;

namespace CapchunScreen.Tests;

internal static class VersionTests
{
    public static void Run(string output, string expected, Action<bool, string> check)
    {
        check(ProductVersion.Format(new Version(0, 1, 2, 0)) == "0.1.2" &&
            ProductVersion.Format(new Version(0, 1, 2, 1)) == "0.1.2.1" &&
            ProductVersion.Format(new Version(0, 1, 2, 2)) == "0.1.2.2",
            "3成分の初回版と4成分の訂正版を表記する");
        check(ProductVersion.Current == expected &&
            WindowTitle.Create() == $"CapchunScreen - ver {expected}" &&
            WindowTitle.Create("設定") == $"設定 - CapchunScreen - ver {expected}",
            "ビルドした版をメインと子画面のタイトルに反映する");
        var binary = Path.Combine(AppContext.BaseDirectory, "CapchunWindow.exe");
        var info = FileVersionInfo.GetVersionInfo(binary);
        check(info.ProductName == "CapchunWindow" && info.ProductVersion == expected &&
            ProductVersion.Format(new Version(info.FileMajorPart, info.FileMinorPart, info.FileBuildPart, info.FilePrivatePart)) == expected,
            "実EXEの製品版とファイル版が同じ訂正番号になる");
        CheckManifest(binary, expected, check);

        string settings = Path.Combine(output, "settings");
        var store = new SettingsStore(settings);
        if (!File.Exists(store.FilePath))
        {
            store.Save(new AppSettings { FramesPerSecond = 60, RecordMicrophone = false, CountdownSeconds = 7 });
            File.WriteAllText(Path.Combine(output, "履歴.tsv"), "timestamp\tframe\tx\ty\tclick\tkeys\n0.000\t0\t-1\t-1\tNone\tNone\n");
        }
        byte[] before = File.ReadAllBytes(store.FilePath);
        byte[] history = File.ReadAllBytes(Path.Combine(output, "履歴.tsv"));
        check(store.Load(out var warning) is { FramesPerSecond: 60, RecordMicrophone: false, CountdownSeconds: 7 } && warning is null,
            "前のビルドで保存した設定を同じパスから読み込む");
        CheckPipe(expected, check);
        check(before.AsSpan().SequenceEqual(File.ReadAllBytes(store.FilePath)) &&
            history.AsSpan().SequenceEqual(File.ReadAllBytes(Path.Combine(output, "履歴.tsv"))),
            "状態確認と正常終了で隔離した設定・履歴を書き換えない");
    }

    private static void CheckManifest(string executable, string expected, Action<bool, string> check)
    {
        nint module = LoadLibraryEx(executable, 0, 0x22);
        if (module == 0) throw new System.ComponentModel.Win32Exception(Marshal.GetLastWin32Error());
        try
        {
            nint resource = FindResource(module, 1, 24);
            if (resource == 0) throw new System.ComponentModel.Win32Exception(Marshal.GetLastWin32Error());
            nint data = LockResource(LoadResource(module, resource));
            byte[] bytes = new byte[checked((int)SizeofResource(module, resource))];
            Marshal.Copy(data, bytes, 0, bytes.Length);
            using var stream = new MemoryStream(bytes);
            var manifest = XDocument.Load(stream);
            XNamespace ns = "urn:schemas-microsoft-com:asm.v1";
            string? version = manifest.Root?.Element(ns + "assemblyIdentity")?.Attribute("version")?.Value;
            check(Version.TryParse(version, out var parsed) && ProductVersion.Format(parsed) == expected,
                "実EXEに埋め込まれたマニフェストも同じ訂正番号になる");
        }
        finally { _ = FreeLibrary(module); }
    }

    private static void CheckPipe(string expected, Action<bool, string> check)
    {
        string id = "capchun-screen-version-test-" + Guid.NewGuid().ToString("N");
        using var ready = new ManualResetEventSlim();
        Exception? failure = null;
        bool hidden = false, stopped = false;
        var thread = new Thread(() =>
        {
            try
            {
                using var window = new VersionTestForm { Text = WindowTitle.Create() };
                using var context = new ManagedToolContext(id, window, silent: true, () => null);
                hidden = !window.Visible;
                window.FormClosed += (_, _) => stopped = true;
                ready.Set();
                Application.Run(context);
            }
            catch (Exception ex) { failure = ex; ready.Set(); }
        }) { IsBackground = true };
        thread.SetApartmentState(ApartmentState.STA);
        thread.Start();
        if (!ready.Wait(TimeSpan.FromSeconds(10))) throw new TimeoutException("版確認用のIPCを準備できませんでした。");
        if (failure is not null) throw new InvalidOperationException("版確認用の起動が失敗しました。", failure);
        try
        {
            using var response = Request(id, "status");
            var root = response.RootElement;
            check(root.GetProperty("version").GetString() == expected &&
                root.GetProperty("pid").GetInt32() == Environment.ProcessId &&
                root.GetProperty("ready").GetBoolean() && root.GetProperty("protocolVersion").GetInt32() == 2 && hidden,
                "専用パイプの実status応答が非表示で版の末尾まで返す");
        }
        finally
        {
            using var response = Request(id, "stop");
            check(response.RootElement.GetProperty("result").GetString() == "accepted",
                "隔離した管理IPCの停止を正常受理する");
            if (!thread.Join(TimeSpan.FromSeconds(10))) throw new TimeoutException("版確認用のアプリが終了しませんでした。");
        }
        if (failure is not null) throw new InvalidOperationException("版確認用の終了が失敗しました。", failure);
        check(stopped, "隔離した管理IPCから画面の正常終了を確認する");
    }

    private static JsonDocument Request(string id, string command)
    {
        using var pipe = new NamedPipeClientStream(".", ManagementEndpoint.PipeName(id), PipeDirection.InOut,
            PipeOptions.Asynchronous | PipeOptions.CurrentUserOnly);
        pipe.Connect(5000);
        using var writer = new StreamWriter(pipe, leaveOpen: true) { AutoFlush = true };
        using var reader = new StreamReader(pipe, leaveOpen: true);
        writer.WriteLine(JsonSerializer.Serialize(new { command, expectedPid = Environment.ProcessId, requestId = "version-test" }));
        return JsonDocument.Parse(reader.ReadLineAsync().WaitAsync(TimeSpan.FromSeconds(5)).GetAwaiter().GetResult() ?? "");
    }

    private sealed class VersionTestForm : BrandedForm { }

    [DllImport("kernel32.dll", CharSet = CharSet.Unicode, SetLastError = true)]
    private static extern nint LoadLibraryEx(string path, nint file, uint flags);
    [DllImport("kernel32.dll", CharSet = CharSet.Unicode, SetLastError = true)]
    private static extern nint FindResource(nint module, nint name, nint type);
    [DllImport("kernel32.dll")] private static extern nint LoadResource(nint module, nint resource);
    [DllImport("kernel32.dll")] private static extern nint LockResource(nint resource);
    [DllImport("kernel32.dll")] private static extern uint SizeofResource(nint module, nint resource);
    [DllImport("kernel32.dll")] [return: MarshalAs(UnmanagedType.Bool)]
    private static extern bool FreeLibrary(nint module);
}
