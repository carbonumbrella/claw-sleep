using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using Microsoft.Win32;

namespace ClawSleep
{
    public partial class MainWindow : Window
    {
        bool _suppressEvents;
        bool _editingAc;
        SleepSettings _current = SleepEngine.Preset(SleepProfile.Portable);
        List<WakeSourceItem> _wakeSources = new List<WakeSourceItem>();
        readonly List<(CheckBox Box, WakeSourceItem Item)> _wakeCheckboxes = new List<(CheckBox, WakeSourceItem)>();

        public MainWindow(bool previewOnly = false)
        {
            InitializeComponent();
            if (!previewOnly)
            {
                Loaded += (_, _) => { FitToScreen(); _ = RefreshAllAsync(); };
                SystemEvents.PowerModeChanged += OnPowerModeChanged;
                SystemEvents.DisplaySettingsChanged += OnDisplayChanged;
                Closed += (_, _) =>
                {
                    SystemEvents.PowerModeChanged -= OnPowerModeChanged;
                    SystemEvents.DisplaySettingsChanged -= OnDisplayChanged;
                };
            }
        }

        public void SetPreviewState()
        {
            _suppressEvents = true;
            _editingAc = false;
            _current = SleepEngine.Preset(SleepProfile.Portable);
            SrcDc.IsChecked = true;
            ProfPortable.IsChecked = true;
            ApplyTimersToUi(_current);
            BtnSleep.IsChecked = true;
            NetSwitch.IsChecked = false;
            RtcSwitch.IsChecked = false;
            HybSwitch.IsChecked = false;
            AutostartSwitch.IsChecked = true;
            ApplyLangRadios(Lang.Preference);
            HeaderStatus.Text = Lang.S("PreviewHeader");
            ProfileDescription.Text = Lang.S("DescPortable");
            ApplyWakeLogToUi(new SleepTelemetry
            {
                Available = true,
                Timestamp = new DateTime(2026, 12, 6, 19, 23, 8),
                SleepSec = 656.7,
                HwDripsSec = 630.0,
                ActiveSec = 22.9,
                DripsTransitions = 23
            });
            FooterStatus.Text = Lang.S("Saved");
            RenderWakeList(new List<WakeSourceItem>
            {
                new WakeSourceItem { Kind = "device", Id = "device:Intel(R) Wi-Fi 7 BE201 320MHz", DisplayName = "Intel(R) Wi-Fi 7 BE201 320MHz" }
            });
            _suppressEvents = false;
        }

        public void OnLanguageChanged() => RefreshFromCacheOrLive();

        void OnPowerModeChanged(object sender, PowerModeChangedEventArgs e)
        {
            if (e.Mode == PowerModes.StatusChange)
                Dispatcher.BeginInvoke(new Action(() => _ = RefreshAllAsync()));
        }

        void OnDisplayChanged(object sender, EventArgs e)
        {
            Dispatcher.BeginInvoke(new Action(FitToScreen));
        }

        void FitToScreen()
        {
            Rect wa = SystemParameters.WorkArea;
            Width = Math.Min(840, wa.Width);
            UpdateLayout();
            Left = wa.Left + Math.Max(0, (wa.Width - ActualWidth) / 2);
            Top = wa.Top + Math.Max(0, (wa.Height - ActualHeight) / 2);
        }

        void RefreshFromCacheOrLive() => _ = RefreshAllAsync();

        public async Task RefreshAllAsync(string? note = null, bool isError = false)
        {
            var cfg = SleepEngine.LoadConfig();
            var snap = await Task.Run(() => SleepEngine.Query(cfg));
            ApplySnapshotToUi(cfg, snap, note, isError);
        }

        public void RefreshAll(string? note = null, bool isError = false)
        {
            var cfg = SleepEngine.LoadConfig();
            var snap = SleepEngine.Query(cfg);
            ApplySnapshotToUi(cfg, snap, note, isError);
        }

        void ApplySnapshotToUi(AppConfig cfg, SystemSnapshot snap, string? note = null, bool isError = false)
        {
            _wakeSources = snap.WakeSources;

            _suppressEvents = true;
            try
            {
                if (snap.Ok)
                {
                    _current = snap.Live;
                    cfg.Settings = _current.Clone();
                    SleepEngine.SaveConfig(cfg);
                }
                else
                {
                    _current = cfg.Settings.Clone();
                }

                if (SrcAc.IsChecked != true && SrcDc.IsChecked != true)
                {
                    _editingAc = snap.IsAcOnline;
                    SrcAc.IsChecked = _editingAc;
                    SrcDc.IsChecked = !_editingAc;
                }

                ApplyProfileToUi(snap.DetectedProfile);
                ApplyTimersToUi(_current);

                BtnSleep.IsChecked = _current.ButtonAction != 2;
                BtnHib.IsChecked = _current.ButtonAction == 2;
                NetSwitch.IsChecked = _current.Connectivity != 0;
                RtcSwitch.IsChecked = _current.RtcWake != 0;
                HybSwitch.IsChecked = _current.HybridSleep != 0;
                AutostartSwitch.IsChecked = LogonTask.Exists();
                ApplyLangRadios(cfg.Language);

                string src = snap.IsAcOnline ? Lang.S("HdrAc") : Lang.S("HdrDc");
                string bat = snap.BatteryPercent >= 0 ? $" · {snap.BatteryPercent}%" : "";
                string profName = snap.DetectedProfile switch
                {
                    SleepProfile.Portable => Lang.S("ProfPortable"),
                    SleepProfile.HibernateOnly => Lang.S("ProfHibernate"),
                    SleepProfile.SleepEverywhere => Lang.S("ProfSleepAll"),
                    _ => Lang.S("ProfCustom")
                };
                HeaderStatus.Text = $"{src}{bat} · {profName}";

                RenderWakeList(_wakeSources.Where(w => !w.Ignored).ToList());
                ApplyWakeLogToUi(snap.LastSleep);

                if (!string.IsNullOrEmpty(note))
                {
                    FooterStatus.Text = note;
                    FooterStatus.SetResourceReference(TextBlock.ForegroundProperty, isError ? "Danger" : "Sub");
                }
                else
                {
                    FooterStatus.Text = snap.Ok ? "" : (snap.Error ?? "Error");
                    FooterStatus.SetResourceReference(TextBlock.ForegroundProperty, snap.Ok ? "Sub" : "Danger");
                }
            }
            finally
            {
                _suppressEvents = false;
                FitToScreen();
            }
        }

        void ApplyWakeLogToUi(SleepTelemetry t)
        {
            if (t.Available)
            {
                int pct = t.SleepSec > 0 ? (int)Math.Round(100.0 * t.HwDripsSec / t.SleepSec) : 0;
                WakeLogSummary.Text = Lang.F(
                    "WakeLogSummaryFmt",
                    t.Timestamp.ToString("HH:mm"),
                    FormatDuration(t.SleepSec),
                    pct,
                    t.DripsTransitions,
                    t.ActiveSec);
            }
            else
            {
                WakeLogSummary.Text = Lang.S("NoSleepLog");
            }

            if (t.UnwantedWakes24h.Count == 0)
            {
                WakeLogDetail.Text = Lang.S("WakeLogClean");
                WakeLogDetail.SetResourceReference(TextBlock.ForegroundProperty, "Ok");
                WakeLogTimerAlert.Visibility = Visibility.Collapsed;
            }
            else
            {
                WakeLogDetail.Text = Lang.F("WakeLogAlertHdrFmt", t.UnwantedWakes24h.Count);
                WakeLogDetail.SetResourceReference(TextBlock.ForegroundProperty, "Danger");
                var lines = t.UnwantedWakes24h
                    .OrderByDescending(w => w.Timestamp)
                    .Take(3)
                    .Select(w =>
                    {
                        string kind = w.Kind == "device" ? Lang.S("WakeKindDevice") : Lang.S("WakeKindTimer");
                        return $"{w.Timestamp:HH:mm} · {kind}: {w.Source}";
                    });
                WakeLogTimerAlert.Text = string.Join(Environment.NewLine, lines);
                WakeLogTimerAlert.Visibility = Visibility.Visible;
            }
        }

        void ApplyProfileToUi(SleepProfile prof)
        {
            ProfPortable.IsChecked = prof == SleepProfile.Portable;
            ProfHibernate.IsChecked = prof == SleepProfile.HibernateOnly;
            ProfSleepAll.IsChecked = prof == SleepProfile.SleepEverywhere;
            ProfCustom.IsChecked = prof == SleepProfile.Custom;
            ProfileDescription.Text = prof switch
            {
                SleepProfile.Portable => Lang.S("DescPortable"),
                SleepProfile.HibernateOnly => Lang.S("DescHibernate"),
                SleepProfile.SleepEverywhere => Lang.S("DescSleepAll"),
                _ => Lang.S("DescCustom")
            };
        }

        void ApplyTimersToUi(SleepSettings s)
        {
            int slp = _editingAc ? s.AcSleepSec : s.DcSleepSec;
            int hib = _editingAc ? s.AcHibSec : s.DcHibSec;

            Slp0.IsChecked = slp == 0;
            Slp300.IsChecked = slp == 300;
            Slp600.IsChecked = slp == 600;
            Slp1800.IsChecked = slp == 1800;

            Hib0.IsChecked = hib == 0;
            Hib600.IsChecked = hib == 600;
            Hib1800.IsChecked = hib == 1800;
            Hib3600.IsChecked = hib == 3600;
            Hib7200.IsChecked = hib == 7200;
            Hib10800.IsChecked = hib == 10800;

            SleepAfterLabel.Text = $"{Lang.S("SleepAfter")}: {FormatShortSec(slp)}";
            HibAfterLabel.Text = $"{Lang.S("HibAfter")}: {FormatShortSec(hib)}";
        }

        void RenderWakeList(List<WakeSourceItem> active)
        {
            WakeListPanel.Children.Clear();
            _wakeCheckboxes.Clear();
            if (active.Count == 0)
            {
                WakeAlertCard.Visibility = Visibility.Collapsed;
                return;
            }

            foreach (var item in active)
            {
                string prefix = item.Kind == "device" ? Lang.S("DevPrefix") : Lang.S("TaskPrefix");
                var cb = new CheckBox
                {
                    IsChecked = true,
                    Margin = new Thickness(0, 2, 0, 2),
                    Content = new TextBlock
                    {
                        Text = $"{prefix}: {item.DisplayName}",
                        TextWrapping = TextWrapping.Wrap,
                        FontSize = 12
                    }
                };
                cb.SetResourceReference(ForegroundProperty, "Fg");
                WakeListPanel.Children.Add(cb);
                _wakeCheckboxes.Add((cb, item));
            }
            WakeAlertCard.Visibility = Visibility.Visible;
        }

        async void ApplyAndPersist(SleepSettings next)
        {
            var (ok, err) = await Task.Run(() => SleepEngine.Apply(next));
            if (ok)
            {
                var cfg = SleepEngine.LoadConfig();
                cfg.Settings = next.Clone();
                SleepEngine.SaveConfig(cfg);
                await RefreshAllAsync(Lang.S("Saved"), isError: false);
            }
            else
            {
                await RefreshAllAsync(err ?? "Error", isError: true);
            }
        }

        void Profile_Checked(object sender, RoutedEventArgs e)
        {
            if (_suppressEvents) return;
            if (sender is RadioButton rb && rb.Tag is string tag && Enum.TryParse(tag, out SleepProfile prof))
                ApplyAndPersist(SleepEngine.Preset(prof));
        }

        void PowerSource_Checked(object sender, RoutedEventArgs e)
        {
            if (_suppressEvents) return;
            _editingAc = SrcAc.IsChecked == true;
            _suppressEvents = true;
            ApplyTimersToUi(_current);
            _suppressEvents = false;
        }

        void SleepTimer_Checked(object sender, RoutedEventArgs e)
        {
            if (_suppressEvents) return;
            if (sender is RadioButton rb && rb.Tag is string tag && int.TryParse(tag, out int sec))
            {
                var next = _current.Clone();
                if (_editingAc) next.AcSleepSec = sec;
                else next.DcSleepSec = sec;
                ApplyAndPersist(next);
            }
        }

        void HibTimer_Checked(object sender, RoutedEventArgs e)
        {
            if (_suppressEvents) return;
            if (sender is RadioButton rb && rb.Tag is string tag && int.TryParse(tag, out int sec))
            {
                var next = _current.Clone();
                if (_editingAc) next.AcHibSec = sec;
                else next.DcHibSec = sec;
                ApplyAndPersist(next);
            }
        }

        void ButtonAction_Checked(object sender, RoutedEventArgs e)
        {
            if (_suppressEvents) return;
            if (sender is RadioButton rb && rb.Tag is string tag && int.TryParse(tag, out int val))
            {
                var next = _current.Clone();
                next.ButtonAction = val;
                ApplyAndPersist(next);
            }
        }

        void ProtectionSwitch_Changed(object sender, RoutedEventArgs e)
        {
            if (_suppressEvents) return;
            var next = _current.Clone();
            next.Connectivity = NetSwitch.IsChecked == true ? 1 : 0;
            next.RtcWake = RtcSwitch.IsChecked == true ? 1 : 0;
            next.HybridSleep = HybSwitch.IsChecked == true ? 1 : 0;
            ApplyAndPersist(next);
        }

        void AutostartSwitch_Changed(object sender, RoutedEventArgs e)
        {
            if (_suppressEvents) return;
            bool enable = AutostartSwitch.IsChecked == true;
            if (enable)
            {
                string exe = Process.GetCurrentProcess().MainModule?.FileName ?? "";
                if (!string.IsNullOrEmpty(exe))
                    LogonTask.Create(exe, "--check", Lang.S("TaskDesc"));
            }
            else
            {
                LogonTask.Delete();
            }
            RefreshAll(Lang.S("Saved"));
        }

        void Lang_Checked(object sender, RoutedEventArgs e)
        {
            if (_suppressEvents) return;
            string pref = LangRu.IsChecked == true ? "ru" : LangEn.IsChecked == true ? "en" : "auto";
            var cfg = SleepEngine.LoadConfig();
            cfg.Language = pref;
            SleepEngine.SaveConfig(cfg);
            Lang.Apply(Application.Current.Resources, pref);
            RefreshAll();
        }

        void ApplyLangRadios(string? pref)
        {
            string norm = Lang.Normalize(pref);
            LangAuto.IsChecked = norm == "auto";
            LangRu.IsChecked = norm == "ru";
            LangEn.IsChecked = norm == "en";
        }

        async void DisableWakeBtn_Click(object sender, RoutedEventArgs e)
        {
            var selected = _wakeCheckboxes.Where(x => x.Box.IsChecked == true).Select(x => x.Item).ToList();
            if (selected.Count == 0) return;
            var (ok, err) = await Task.Run(() => SleepEngine.DisableWakeSourcesElevated(selected));
            await RefreshAllAsync(ok ? Lang.S("WakeDisabled") : (err ?? "Error"), isError: !ok);
        }

        void IgnoreWakeBtn_Click(object sender, RoutedEventArgs e)
        {
            var cfg = SleepEngine.LoadConfig();
            foreach (var item in _wakeCheckboxes.Where(x => x.Box.IsChecked == true).Select(x => x.Item))
            {
                if (!cfg.IgnoredWakeSources.Contains(item.Id, StringComparer.OrdinalIgnoreCase))
                    cfg.IgnoredWakeSources.Add(item.Id);
            }
            SleepEngine.SaveConfig(cfg);
            RefreshAll(Lang.S("WakeIgnored"));
        }

        void ExportBtn_Click(object sender, RoutedEventArgs e)
        {
            var dlg = new SaveFileDialog
            {
                Filter = "PowerShell script (*.ps1)|*.ps1",
                FileName = "ClawSleep-Setup.ps1",
                DefaultExt = ".ps1"
            };
            if (dlg.ShowDialog(this) != true) return;

            var script = SleepEngine.GenerateScript(_current, _wakeSources);
            File.WriteAllText(dlg.FileName, script, new UTF8Encoding(true));
            RefreshAll(Lang.F("Exported", Path.GetFileName(dlg.FileName)));
        }

        void RefreshBtn_Click(object sender, RoutedEventArgs e) => _ = RefreshAllAsync();
        void CloseBtn_Click(object sender, RoutedEventArgs e) => Close();

        void TitleBar_MouseDown(object sender, MouseButtonEventArgs e)
        {
            if (e.LeftButton == MouseButtonState.Pressed) DragMove();
        }

        string FormatShortSec(int sec)
        {
            if (sec <= 0) return Lang.S("Off");
            if (sec >= 3600 && sec % 3600 == 0) return $"{sec / 3600} {(Lang.IsRu ? "ч" : "h")}";
            if (sec >= 60) return $"{sec / 60} {(Lang.IsRu ? "мин" : "min")}";
            return $"{sec} {(Lang.IsRu ? "с" : "s")}";
        }

        string FormatDuration(double sec)
        {
            int total = (int)Math.Round(sec);
            int m = total / 60;
            int s = total % 60;
            if (m >= 60)
            {
                int h = m / 60;
                int rm = m % 60;
                return Lang.IsRu ? $"{h}ч {rm}м" : $"{h}h {rm}m";
            }
            if (m > 0) return Lang.IsRu ? $"{m}м {s}с" : $"{m}m {s}s";
            return Lang.IsRu ? $"{s}с" : $"{s}s";
        }
    }
}
