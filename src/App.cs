using System;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Runtime.InteropServices;
using System.Threading;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Documents;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using System.Windows.Threading;
using Microsoft.Win32;

namespace ClawSleep
{
    public sealed class App : Application
    {
        const string ShowEventName = "Local\\ClawSleep.Show";
        const string QuitEventName = "Local\\ClawSleep.Quit";
        [DllImport("user32.dll")] static extern bool AllowSetForegroundWindow(int processId);

        [STAThread]
        public static int Main(string[] args)
        {
            if (Array.IndexOf(args, "--quit") >= 0)
            {
                if (EventWaitHandle.TryOpenExisting(QuitEventName, out var q)) q.Set();
                return 0;
            }

            int ai = Array.IndexOf(args, "--set-autostart");
            if (ai >= 0 && ai + 1 < args.Length)
            {
                if (args[ai + 1] == "on")
                {
                    Lang.Apply(null, SleepEngine.LoadConfig().Language);
                    string exe = Process.GetCurrentProcess().MainModule?.FileName ?? "";
                    if (!string.IsNullOrEmpty(exe))
                        return LogonTask.Create(exe, "--check", Lang.S("TaskDesc")) ? 0 : 1;
                    return 1;
                }
                LogonTask.Delete();
                return 0;
            }

            if (Array.IndexOf(args, "--apply") >= 0)
            {
                var cfg = SleepEngine.LoadConfig();
                var (ok, err) = SleepEngine.Apply(cfg.Settings);
                SleepEngine.Log($"Startup --apply ok={ok} err={err}");
                return ok ? 0 : 1;
            }

            if (Array.IndexOf(args, "--check") >= 0)
            {
                var cfg = SleepEngine.LoadConfig();
                var snap = SleepEngine.Query(cfg);
                if (snap.Ok && !snap.Live.Matches(cfg.Settings))
                {
                    var (ok, err) = SleepEngine.Apply(cfg.Settings);
                    SleepEngine.Log($"Startup --check restored drifted power settings ok={ok} err={err}");
                }
                var activeWake = snap.WakeSources.Where(w => !w.Ignored).ToList();
                if (activeWake.Count == 0)
                {
                    SleepEngine.Log("Startup --check clean (no unignored wake sources)");
                    return 0;
                }
                SleepEngine.Log($"Startup --check found {activeWake.Count} wake sources, opening UI");
            }

            int ri = Array.IndexOf(args, "--render");
            if (ri >= 0 && ri + 1 < args.Length)
            {
                bool? forceLight = null;
                if (Array.IndexOf(args, "--light") >= 0) forceLight = true;
                else if (Array.IndexOf(args, "--dark") >= 0) forceLight = false;
                string? forceLang = null;
                if (Array.IndexOf(args, "--ru") >= 0) forceLang = "ru";
                else if (Array.IndexOf(args, "--en") >= 0) forceLang = "en";
                RenderPreview(args[ri + 1], forceLight, forceLang);
                return 0;
            }

            using var mutex = new Mutex(true, "Local\\ClawSleep", out bool first);
            if (!first)
            {
                AllowSetForegroundWindow(-1);
                if (EventWaitHandle.TryOpenExisting(ShowEventName, out var ev)) ev.Set();
                return 0;
            }

            var app = new App();
            app.Resources.MergedDictionaries.Add(new ResourceDictionary
            {
                Source = new Uri("pack://application:,,,/ClawSleep;component/Theme.xaml")
            });
            Theme.Apply(app.Resources);
            Lang.Apply(app.Resources, SleepEngine.LoadConfig().Language);

            var showEvent = new EventWaitHandle(false, EventResetMode.AutoReset, ShowEventName);
            var quitEvent = new EventWaitHandle(false, EventResetMode.ManualReset, QuitEventName);
            var win = new MainWindow();
            app.MainWindow = win;

            SystemEvents.UserPreferenceChanged += (_, e) =>
                app.Dispatcher.BeginInvoke(new Action(() =>
                {
                    Theme.Apply(app.Resources);
                    if (e.Category == UserPreferenceCategory.Locale || Lang.Preference == "auto")
                    {
                        if (Lang.Apply(app.Resources, SleepEngine.LoadConfig().Language))
                            win.OnLanguageChanged();
                    }
                }));

            var waiter = new Thread(() =>
            {
                var handles = new WaitHandle[] { showEvent, quitEvent };
                while (true)
                {
                    int idx = WaitHandle.WaitAny(handles);
                    if (idx == 1)
                    {
                        app.Dispatcher.BeginInvoke(new Action(() => app.Shutdown()));
                        return;
                    }
                    app.Dispatcher.BeginInvoke(new Action(() =>
                    {
                        if (win.WindowState == WindowState.Minimized) win.WindowState = WindowState.Normal;
                        win.Topmost = true;
                        win.Show();
                        win.Activate();
                        win.Topmost = false;
                    }));
                }
            }) { IsBackground = true };
            waiter.Start();

            win.Show();
            return app.Run();
        }

        static void RenderPreview(string outputPath, bool? forceLight, string? forceLang = null)
        {
            var app = new App { ShutdownMode = ShutdownMode.OnExplicitShutdown };
            SynchronizationContext.SetSynchronizationContext(new DispatcherSynchronizationContext());
            app.Resources.MergedDictionaries.Add(new ResourceDictionary
            {
                Source = new Uri("pack://application:,,,/ClawSleep;component/Theme.xaml")
            });
            Theme.Apply(app.Resources, forceLight);
            Lang.Apply(app.Resources, forceLang ?? SleepEngine.LoadConfig().Language);
            var win = new MainWindow(previewOnly: true);
            win.SetPreviewState();
            var root = (FrameworkElement)win.Content;
            win.Content = null;
            var holder = new Border
            {
                Background = Brushes.Transparent,
                Child = root,
                Width = 840
            };
            holder.SetResourceReference(TextElement.ForegroundProperty, "Fg");
            holder.SetValue(TextElement.FontFamilyProperty, new FontFamily("Segoe UI Variable Text, Segoe UI"));
            holder.SetValue(TextElement.FontSizeProperty, 13.0);
            holder.Measure(new Size(840, double.PositiveInfinity));
            holder.Arrange(new Rect(holder.DesiredSize));
            holder.UpdateLayout();

            int w = (int)Math.Ceiling(holder.ActualWidth * 1.5);
            int h = (int)Math.Ceiling(holder.ActualHeight * 1.5);
            var rtb = new RenderTargetBitmap(w, h, 144, 144, PixelFormats.Pbgra32);
            rtb.Render(holder);

            string? dir = Path.GetDirectoryName(Path.GetFullPath(outputPath));
            if (!string.IsNullOrEmpty(dir)) Directory.CreateDirectory(dir);
            var enc = new PngBitmapEncoder();
            enc.Frames.Add(BitmapFrame.Create(rtb));
            using var fs = File.Create(outputPath);
            enc.Save(fs);
        }
    }
}
