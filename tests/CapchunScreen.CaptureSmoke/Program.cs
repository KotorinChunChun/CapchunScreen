using System.Drawing.Imaging;
using CapchunScreen.Capture;
using CapchunScreen.UI;

namespace CapchunScreen.CaptureSmoke;

internal static class Program
{
    [STAThread]
    private static int Main(string[] args)
    {
        bool recordScene = args.Length == 3 && args[0] == "--record-scene";
        if (!recordScene && (args.Length != 1 || args[0].StartsWith("--") && args[0] is not ("--scene" or "--password-scene")))
        {
            Console.Error.WriteLine("使用方法: CapchunScreen.CaptureSmoke.exe <証跡フォルダー>、--scene または --password-scene");
            Console.Error.WriteLine("録画検証: CapchunScreen.CaptureSmoke.exe --record-scene <証跡フォルダー> <ffmpeg.exeの絶対パス>");
            return 2;
        }
        if (recordScene && (!Path.IsPathFullyQualified(args[2]) || !File.Exists(args[2])))
        {
            Console.Error.WriteLine("導入済みのffmpeg.exeを絶対パスで指定してください。");
            return 2;
        }
        Application.SetHighDpiMode(HighDpiMode.PerMonitorV2);
        Application.EnableVisualStyles();
        if (args[0] is "--scene" or "--password-scene")
        {
            using var scene = new SceneForm(password: args[0] == "--password-scene");
            Application.Run(scene);
            return 0;
        }
        var directory = Path.GetFullPath(recordScene ? args[1] : args[0]);
        Directory.CreateDirectory(directory);
        var guard = new DesktopAccessGuard(Path.Combine(directory, "diagnostics"));
        var access = guard.Check(force: true);
        if (!access.Available)
        {
            Console.Error.WriteLine($"デスクトップに接続できません: {access.SessionState} / {access.Operation} ({access.NativeError}) / 診断: {guard.DiagnosticPath}");
            return 3;
        }
        int exitCode = 1;
        using var target = new TestForm
        {
            Text = WindowTitle.Create("キャプチャ検証用"),
            BackColor = Color.FromArgb(30, 190, 70), ClientSize = new Size(480, 300),
            StartPosition = FormStartPosition.Manual, Location = new Point(80, 100),
            FormBorderStyle = FormBorderStyle.None, ShowInTaskbar = false
        };
        using var occluder = new TestForm
        {
            Text = WindowTitle.Create("重なり検証用"), BackColor = Color.Magenta,
            ClientSize = new Size(300, 180), StartPosition = FormStartPosition.Manual,
            Location = new Point(140, 150), FormBorderStyle = FormBorderStyle.None, ShowInTaskbar = false, TopMost = true
        };
        target.Shown += async (_, _) =>
        {
            try
            {
                var captureTarget = new CaptureTarget($"window:{target.Handle:X}", target.Text, CaptureKind.Window, target.Handle, target.Bounds);
                if (recordScene)
                {
                    await RecordingSmoke.RunAsync(target, captureTarget, guard, directory, args[2]);
                    exitCode = 0;
                    return;
                }
                using var source = CaptureFactory.Create(captureTarget, true, guard);
                using var cancellation = new CancellationTokenSource(TimeSpan.FromSeconds(20));
                await Task.Delay(200);
                using (var frame = await Task.Run(() => source.Capture(cancellation.Token)))
                {
                    RequireGreen(frame.Image, "初回WGC");
                    frame.Image.Save(Path.Combine(directory, "wgc-initial.png"), ImageFormat.Png);
                }
                occluder.Show();
                occluder.BringToFront();
                await Task.Delay(250);
                using (var exclusive = await Task.Run(() => source.Capture(cancellation.Token)))
                {
                    RequireGreen(exclusive.Image, "他窓が重なったWGC");
                    exclusive.Image.Save(Path.Combine(directory, "wgc-occluded.png"), ImageFormat.Png);
                }
                // 合成前の窓色と、表示環境の色変換を経たデスクトップの色を別々に照合する。
                var cover = new CaptureTarget("cover", occluder.Text, CaptureKind.Window, occluder.Handle, occluder.Bounds);
                using (var coverSource = CaptureFactory.Create(cover, true, guard))
                using (var raw = await Task.Run(() => coverSource.Capture(cancellation.Token)))
                {
                    var magenta = raw.Image.GetPixel(raw.Image.Width / 2, raw.Image.Height / 2);
                    if (magenta.R < 180 || magenta.B < 180 || magenta.G > 100)
                        throw new InvalidDataException($"対照窓のWGCがマゼンタではありません: {magenta}");
                }
                using (var desktop = CaptureFactory.Create(captureTarget, false, guard))
                using (var frame = desktop.Capture(cancellation.Token))
                {
                    var overlap = Rectangle.Intersect(frame.Bounds, occluder.Bounds);
                    if (overlap.IsEmpty) throw new InvalidDataException("GDI対照用の2窓が重なっていません。");
                    var color = frame.Image.GetPixel(overlap.Left - frame.Bounds.Left + overlap.Width / 2,
                        overlap.Top - frame.Bounds.Top + overlap.Height / 2);
                    // 対照窓の別の点と、重なっていない緑の領域でも画面上の色を独立に確認する。
                    using var reference = new Bitmap(1, 1, PixelFormat.Format32bppRgb);
                    using (var graphics = Graphics.FromImage(reference))
                        graphics.CopyFromScreen(overlap.Left + 30, overlap.Top + 30, 0, 0, reference.Size);
                    var expected = reference.GetPixel(0, 0);
                    var background = frame.Image.GetPixel(25, 25);
                    Console.WriteLine($"GDI 重なり={color} 対照点={expected} 背景={background}");
                    if (color.ToArgb() != expected.ToArgb() || color.R - color.G < 100 || color.B - color.G < 100 ||
                        Math.Abs(color.R - color.B) > 10 || background.G <= Math.Max(background.R, background.B))
                        throw new InvalidDataException($"GDI対照画像に重ねた窓がありません: {color} / 取得範囲: {frame.Bounds} / 重ねた窓: {occluder.Bounds}");
                    frame.Image.Save(Path.Combine(directory, "gdi-occluded.png"), ImageFormat.Png);
                }
                occluder.Hide();
                target.Location = new Point(180, 180);
                target.ClientSize = new Size(560, 340);
                await Task.Delay(300);
                CapturedFrame? resized = null;
                try
                {
                    for (int attempt = 0; attempt < 15; attempt++)
                    {
                        resized?.Dispose();
                        resized = await Task.Run(() => source.Capture(cancellation.Token));
                        if (resized.Image.Size == target.ClientSize) break;
                        await Task.Delay(50);
                    }
                    if (resized!.Image.Size != target.ClientSize || resized.Bounds.Location != target.Location)
                        throw new InvalidDataException("WGCのリサイズまたは位置追従が一致しません。");
                    RequireGreen(resized.Image, "リサイズWGC");
                    resized.Image.Save(Path.Combine(directory, "wgc-resized.png"), ImageFormat.Png);
                }
                finally { resized?.Dispose(); }
                // 再描画を続けない静止窓でも、縮小と再拡大の両方で新サイズを取得する。
                foreach (var size in new[] { new Size(360, 220), new Size(620, 380) })
                {
                    target.ClientSize = size;
                    await Task.Delay(180);
                    using var frame = await Task.Run(() => source.Capture(cancellation.Token));
                    if (frame.Image.Size != size) throw new InvalidDataException($"静止窓の再リサイズが反映されません: {frame.Image.Size} / {size}");
                    RequireGreen(frame.Image, "静止窓の再リサイズWGC");
                    frame.Image.Save(Path.Combine(directory, $"wgc-resized-{size.Width}x{size.Height}.png"), ImageFormat.Png);
                }
                target.WindowState = FormWindowState.Minimized;
                await Task.Delay(100);
                bool minimizedRejected = false;
                try { using var unexpected = await Task.Run(() => source.Capture(cancellation.Token)); }
                catch (InvalidOperationException) { minimizedRejected = true; }
                if (!minimizedRejected) throw new InvalidDataException("最小化時に明示エラーになりませんでした。");
                target.WindowState = FormWindowState.Normal;
                await Task.Delay(100);
                using var cancelled = new CancellationTokenSource();
                cancelled.Cancel();
                bool cancellationRejected = false;
                try { using var unexpected = source.Capture(cancelled.Token); }
                catch (OperationCanceledException) { cancellationRejected = true; }
                if (!cancellationRejected) throw new InvalidDataException("キャンセル要求が反映されませんでした。");
                using (var closedTarget = new TestForm { Text = WindowTitle.Create("終了検証用"), ClientSize = new Size(160, 120), ShowInTaskbar = false })
                {
                    closedTarget.Show();
                    var closedCaptureTarget = new CaptureTarget("closed", closedTarget.Text, CaptureKind.Window, closedTarget.Handle, closedTarget.Bounds);
                    using var closedSource = CaptureFactory.Create(closedCaptureTarget, true, guard);
                    closedTarget.Close();
                    await Task.Delay(100);
                    bool closedRejected = false;
                    try { using var unexpected = await Task.Run(() => closedSource.Capture(cancellation.Token)); }
                    catch (InvalidOperationException) { closedRejected = true; }
                    if (!closedRejected) throw new InvalidDataException("対象終了時に明示エラーになりませんでした。");
                }
                source.Dispose();
                bool disposedRejected = false;
                try { using var unexpected = source.Capture(CancellationToken.None); }
                catch (ObjectDisposedException) { disposedRejected = true; }
                if (!disposedRejected) throw new InvalidDataException("終了後に取得できてしまいました。");
                Console.WriteLine("PASS: WGC初回・他窓分離/GDI対照・移動/静止窓の拡大縮小・最小化拒否・キャンセル・対象終了・終了後拒否");
                exitCode = 0;
            }
            catch (Exception error) { Console.Error.WriteLine(error); }
            finally { target.Close(); }
        };
        Application.Run(target);
        return exitCode;
    }

    private sealed class TestForm : BrandedForm;

    private static void RequireGreen(Bitmap bitmap, string name)
    {
        var color = bitmap.GetPixel(bitmap.Width / 2, bitmap.Height / 2);
        if (color.G < 140 || color.R > 100 || color.B > 120)
            throw new InvalidDataException($"{name}の中心色が合成窓と一致しません: {color}");
    }
}
