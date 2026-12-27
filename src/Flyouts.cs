using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Management;
using System.Runtime.InteropServices;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Input;
using System.Windows.Interop;
using System.Windows.Markup;
using System.Windows.Media;
using System.Windows.Media.Animation;
using System.Windows.Media.Effects;
using System.Windows.Threading;
using global::Windows.Devices.Bluetooth;
using global::Windows.Devices.Enumeration;
using global::Windows.Devices.Radios;
using global::Windows.Networking.Connectivity;
using AsyncStatus = global::Windows.Foundation.AsyncStatus;

namespace MyDockGlass
{
    // ================================================================== Painel que desce da barra superior
    public abstract class Flyout : Window
    {
        const double Shade = 14; // espaco para a sombra
        static Flyout current; public static Flyout Current { get { return current; } }
        protected static readonly ResourceDictionary Styles = (ResourceDictionary)XamlReader.Parse(SettingsWindow.Xaml), Own = (ResourceDictionary)XamlReader.Parse(Xaml);
        protected readonly StackPanel Body = new StackPanel(); readonly DispatcherTimer timer = new DispatcherTimer(); readonly TranslateTransform move = new TranslateTransform(); bool leaving;

        protected Flyout(string name, double seconds)
        {
            Title = name; L.Tag(this); WindowStyle = WindowStyle.None; ResizeMode = ResizeMode.NoResize; AllowsTransparency = true; Background = Brushes.Transparent; ShowInTaskbar = false; Topmost = true;
            Width = 330 + 2 * Shade; SizeToContent = SizeToContent.Height; FontFamily = Ui.Font; Foreground = Brushes.White;
            Border card = new Border { CornerRadius = new CornerRadius(14), Background = Ui.Brush("#F5262629"), BorderBrush = Ui.Brush("#3DFFFFFF"), BorderThickness = new Thickness(1), Padding = new Thickness(14), Child = Body };
            Border shadow = new Border { CornerRadius = card.CornerRadius, Background = Ui.Brush("#262629"), Margin = new Thickness(1), Effect = new DropShadowEffect { BlurRadius = 14, ShadowDepth = 2, Direction = 270, Opacity = .45 } };
            Grid all = new Grid { Margin = new Thickness(Shade), RenderTransform = move }; all.Children.Add(shadow); all.Children.Add(card); Content = all; // sombra separada: junto com o texto, ele fica borrado
            SourceInitialized += delegate { N.MakeOverlay(this, false); };
            Deactivated += delegate { Leave(null); };
            PreviewKeyDown += delegate(object s, KeyEventArgs e) { if (e.Key == Key.Escape) { e.Handled = true; Leave(null); } };
            timer.Interval = TimeSpan.FromSeconds(seconds); timer.Tick += delegate { Refresh(); };
        }
        protected abstract void Refresh();
        // Usado pela demonstracao: entrega o conteudo ja preenchido, sem mostrar a janela.
        public FrameworkElement Take() { Refresh(); FrameworkElement c = (FrameworkElement)Content; Content = null; return c; }

        // Clicar de novo no mesmo botao fecha.
        public static void Toggle<T>() where T : Flyout, new()
        {
            Flyout old = current; if (old != null) old.Leave(null);
            if (!(old is T) && Program.Bar != null) new T().Enter();
        }
        void Enter()
        {
            current = this; TopBar b = Program.Bar; Left = b.Left + b.Width - Width + Shade - 8; Top = b.Top + b.Height + 6 - Shade;
            Refresh(); Show(); Activate(); N.SetForegroundWindow(new WindowInteropHelper(this).Handle); timer.Start(); Fade(0, 1, 170, null);
        }
        public void Leave(Action after)
        {
            if (leaving) return;
            leaving = true; if (current == this) current = null; timer.Stop(); Fade(1, 0, 110, delegate { Close(); if (after != null) after(); });
        }
        void Fade(double a, double b, int ms, Action done)
        {
            CubicEase ez = new CubicEase { EasingMode = EasingMode.EaseOut }; Duration d = TimeSpan.FromMilliseconds(ms); DoubleAnimation o = new DoubleAnimation(a, b, d) { EasingFunction = ez };
            if (done != null) o.Completed += delegate { done(); };
            BeginAnimation(OpacityProperty, o); move.BeginAnimation(TranslateTransform.YProperty, new DoubleAnimation(-8 * (1 - a), -8 * (1 - b), d) { EasingFunction = ez });
        }

        protected static Button Push(string style, object content, string name, Action act)
        {
            Button b = new Button { Style = (Style)Own[style], Content = content, ToolTip = name }; System.Windows.Automation.AutomationProperties.SetName(b, name);
            b.Click += delegate(object s, RoutedEventArgs e) { e.Handled = true; try { act(); } catch (Exception ex) { Program.Log(ex); } }; return b;
        }
        protected static TextBlock Dim(string s, double size) { TextBlock t = Ui.Text(s, size, false); t.Foreground = Ui.Brush("#A6A6AD"); t.TextTrimming = TextTrimming.CharacterEllipsis; return t; }
        protected Button Link(string glyph, string text, Action act)
        {
            StackPanel p = new StackPanel { Orientation = Orientation.Horizontal, HorizontalAlignment = HorizontalAlignment.Center }; TextBlock g = Ui.Glyph(glyph, 13); g.Margin = new Thickness(0, 0, 8, 0); p.Children.Add(g); p.Children.Add(Ui.Text(text, 12.5, false));
            Button b = Push("soft", p, text, delegate { Leave(act); }); b.Height = 32; return b;
        }

        const string Xaml = @"
<ResourceDictionary xmlns='http://schemas.microsoft.com/winfx/2006/xaml/presentation' xmlns:x='http://schemas.microsoft.com/winfx/2006/xaml'>
  <Style x:Key='focus'><Setter Property='Control.Template'><Setter.Value><ControlTemplate><Border BorderBrush='#0A84FF' BorderThickness='2' CornerRadius='10' Margin='-1'/></ControlTemplate></Setter.Value></Setter></Style>
  <Style x:Key='soft' TargetType='Button'>
    <Setter Property='Foreground' Value='White'/><Setter Property='FocusVisualStyle' Value='{StaticResource focus}'/>
    <Setter Property='Template'><Setter.Value><ControlTemplate TargetType='Button'>
      <Border x:Name='b' Background='#1FFFFFFF' CornerRadius='9'><ContentPresenter VerticalAlignment='Center'/></Border>
      <ControlTemplate.Triggers><Trigger Property='IsMouseOver' Value='True'><Setter TargetName='b' Property='Background' Value='#33FFFFFF'/></Trigger><Trigger Property='IsPressed' Value='True'><Setter TargetName='b' Property='Background' Value='#47FFFFFF'/></Trigger></ControlTemplate.Triggers>
    </ControlTemplate></Setter.Value></Setter>
  </Style>
  <Style x:Key='bare' TargetType='Button'>
    <Setter Property='Foreground' Value='White'/><Setter Property='FocusVisualStyle' Value='{StaticResource focus}'/>
    <Setter Property='Template'><Setter.Value><ControlTemplate TargetType='Button'>
      <Border x:Name='b' Background='#01FFFFFF' CornerRadius='8'><ContentPresenter HorizontalAlignment='Center' VerticalAlignment='Center'/></Border>
      <ControlTemplate.Triggers><Trigger Property='IsMouseOver' Value='True'><Setter TargetName='b' Property='Background' Value='#26FFFFFF'/></Trigger></ControlTemplate.Triggers>
    </ControlTemplate></Setter.Value></Setter>
  </Style>
</ResourceDictionary>";
    }

    // ================================================================== Relogio e calendario
    public class CalendarPanel : Flyout
    {
        readonly TextBlock time = Ui.Text("", 34, true), date = Dim("", 13), label = Ui.Text("", 14, true); readonly UniformGrid days = new UniformGrid { Columns = 7, Rows = 7, Margin = new Thickness(0, 6, 0, 12) };
        DateTime month, drawn; public string Label { get { return label.Text; } }

        public CalendarPanel() : base(L.T("Calendário"), 1)
        {
            month = First(DateTime.Today); Body.Children.Add(time); date.Margin = new Thickness(1, 0, 0, 12); Body.Children.Add(date);
            DockPanel head = new DockPanel();
            foreach (int d in new[] { 1, -1 })
            {
                int n = d; Button b = Push("bare", Ui.Glyph(d > 0 ? "\uE76C" : "\uE76B", 11), d > 0 ? L.T("Próximo mês") : L.T("Mês anterior"), delegate { Move(n); }); b.Width = 30; b.Height = 28; DockPanel.SetDock(b, System.Windows.Controls.Dock.Right); head.Children.Add(b);
            }
            Button now = Push("bare", label, L.T("Voltar para hoje"), delegate { month = First(DateTime.Today); Fill(); }); now.HorizontalAlignment = HorizontalAlignment.Left; now.Height = 28; label.Margin = new Thickness(6, 0, 6, 1); now.Margin = new Thickness(-5, 0, 0, 0); head.Children.Add(now);
            Body.Children.Add(head); Body.Children.Add(days);
            Body.Children.Add(Link("\uEA8F", L.T("Notificações do Windows"), delegate { N.Keys(0x5B, 0x4E); }));
            MouseWheel += delegate(object s, MouseWheelEventArgs e) { Move(e.Delta < 0 ? 1 : -1); };
        }
        static DateTime First(DateTime d) { return new DateTime(d.Year, d.Month, 1); }
        public void Move(int n) { month = month.AddMonths(n); Fill(); }
        protected override void Refresh()
        {
            time.Text = L.Time(DateTime.Now); if (drawn == DateTime.Today) return;
            date.Text = L.Date(DateTime.Now, "dddd, d 'de' MMMM 'de' yyyy"); Fill();
        }
        void Fill()
        {
            drawn = DateTime.Today; label.Text = L.Date(month, "MMMM 'de' yyyy"); days.Children.Clear();
            int first = (int)L.FirstDay; string[] names = L.Culture.DateTimeFormat.ShortestDayNames;
            for (int i = 0; i < 7; i++) { string s = names[(first + i) % 7]; days.Children.Add(Day(L.Culture.Name == "pt-BR" ? s.Substring(0, 1).ToUpper() : s, "#8E8E93", false)); }
            DateTime d = month.AddDays(-(((int)month.DayOfWeek - first + 7) % 7));
            for (int i = 0; i < 42; i++, d = d.AddDays(1)) days.Children.Add(Day(d.Day.ToString(), d.Month != month.Month ? "#5E5E64" : "#FFFFFF", d == drawn));
        }
        static FrameworkElement Day(string s, string color, bool today)
        {
            TextBlock t = Ui.Text(s, 13, today); t.Foreground = Ui.Brush(today ? "#FFFFFF" : color); t.HorizontalAlignment = HorizontalAlignment.Center;
            Border b = new Border { Width = 32, Height = 32, CornerRadius = new CornerRadius(16), Child = t }; if (today) b.Background = Ui.Brush("#0A6CFF"); return b;
        }
    }

    // ================================================================== Rede, Bluetooth, som e brilho
    public class ControlPanel : Flyout
    {
        class Tile { public Border Dot; public TextBlock Icon, Name, Info; public Button Box; public void Set(bool on, string info) { Dot.Background = Ui.Brush(on ? "#0A6CFF" : "#3DFFFFFF"); Info.Text = info; System.Windows.Automation.AutomationProperties.SetHelpText(Box, info); } }

        readonly UniformGrid tiles = new UniformGrid { Columns = 2, Margin = new Thickness(-4, -4, -4, 6) }; readonly Tile net, blue; readonly Slider volume, light; readonly TextBlock volIcon, volName = Dim("", 11.5); readonly FrameworkElement volRow, lightRow;
        Radio wifi, bt; bool busy, mine; DateTime wait; readonly Audio audio = Audio.Default();

        public ControlPanel() : base(L.T("Controles"), 2)
        {
            Body.Children.Add(tiles);
            net = Add("\uE839", L.T("Rede"), delegate { if (wifi != null) Flip(wifi, net); else Leave(delegate { Shell.Launch2("ms-settings:network"); }); }, delegate { Shell.Launch2(wifi != null ? "ms-availablenetworks:" : "ms-settings:network"); });
            blue = Add("\uE702", "Bluetooth", delegate { if (bt != null) Flip(bt, blue); }, delegate { Shell.Launch2("ms-settings:bluetooth"); }); blue.Box.Visibility = Visibility.Collapsed;
            net.Set(false, ""); blue.Set(false, "");

            volRow = Bar(L.T("Som"), "\uE767", out volume, out volIcon, delegate { if (audio != null) { audio.Mute = !audio.Mute; ShowSound(); } }, L.T("Ligar ou desligar o som")); volName.Margin = new Thickness(39, -3, 0, 8); Body.Children.Add(volName);
            volume.ValueChanged += delegate { if (mine || audio == null) return; audio.Level = (float)(volume.Value / 100); if (audio.Mute && volume.Value > 0) audio.Mute = false; ShowSound(); };
            TextBlock sun; lightRow = Bar(L.T("Brilho"), "\uE706", out light, out sun, delegate { Leave(delegate { Shell.Launch2("ms-settings:display"); }); }, L.T("Ajustes da tela")); lightRow.Visibility = Visibility.Collapsed;
            light.ValueChanged += delegate { if (!mine) { byte v = (byte)light.Value; Task.Run(delegate { Screen2.Set(v); }); } };
            if (audio == null) { volRow.Visibility = Visibility.Collapsed; volName.Visibility = Visibility.Collapsed; }

            UniformGrid row = new UniformGrid { Columns = 4, Margin = new Thickness(-4, 4, -4, 6) }; Body.Children.Add(row);
            row.Children.Add(Quick("\uE722", L.T("Captura"), delegate { Shell.Launch2("ms-screenclip:"); })); row.Children.Add(Quick("\uE7F4", L.T("Projetar"), delegate { N.Keys(0x5B, 0x50); }));
            row.Children.Add(Quick("\uE72E", L.T("Bloquear"), delegate { N.LockWorkStation(); })); row.Children.Add(Quick("\uE713", L.T("Ajustes"), delegate { SettingsWindow.Open(); }));
            Body.Children.Add(Link("\uE9E9", L.T("Mais opções do Windows"), delegate { N.Keys(0x5B, 0x41); }));
            Closed += delegate { if (audio != null) audio.Dispose(); };
        }

        // ---- montagem
        Tile Add(string glyph, string name, Action click, Action more)
        {
            Tile t = new Tile { Icon = Ui.Glyph(glyph, 15), Name = Ui.Text(name, 13, true), Info = Dim("", 11.5) }; t.Icon.HorizontalAlignment = HorizontalAlignment.Center;
            t.Dot = new Border { Width = 32, Height = 32, CornerRadius = new CornerRadius(16), Child = t.Icon, Margin = new Thickness(10, 0, 9, 0) };
            DockPanel d = new DockPanel(); d.Children.Add(t.Dot); Button go = Push("bare", Ui.Glyph("\uE76C", 9), L.T("Mais opções de {0}", name), delegate { Leave(more); }); go.Width = 22; go.Height = 32; go.Margin = new Thickness(0, 0, 3, 0); DockPanel.SetDock(go, System.Windows.Controls.Dock.Right); d.Children.Add(go);
            StackPanel s = new StackPanel { VerticalAlignment = VerticalAlignment.Center }; s.Children.Add(t.Name); s.Children.Add(t.Info); d.Children.Add(s);
            t.Box = Push("soft", d, name, click); t.Box.Height = 54; t.Box.Margin = new Thickness(4); tiles.Children.Add(t.Box); return t;
        }
        FrameworkElement Bar(string name, string glyph, out Slider s, out TextBlock icon, Action click, string tip)
        {
            DockPanel d = new DockPanel { Height = 32 }; icon = Ui.Glyph(glyph, 16); Button b = Push("bare", icon, tip, click); b.Width = 30; b.Margin = new Thickness(0, 0, 9, 0); d.Children.Add(b);
            s = new Slider { Style = (Style)Styles["slider"], Minimum = 0, Maximum = 100, SmallChange = 2, LargeChange = 10 }; System.Windows.Automation.AutomationProperties.SetName(s, name); d.Children.Add(s); Body.Children.Add(d);
            Slider me = s; d.MouseWheel += delegate(object o, MouseWheelEventArgs e) { me.Value += e.Delta > 0 ? 2 : -2; }; return d;
        }
        Button Quick(string glyph, string name, Action act)
        {
            StackPanel p = new StackPanel(); TextBlock g = Ui.Glyph(glyph, 16), t = Ui.Text(name, 11, false); g.HorizontalAlignment = t.HorizontalAlignment = HorizontalAlignment.Center; t.Margin = new Thickness(0, 5, 0, 0); p.Children.Add(g); p.Children.Add(t);
            Button b = Push("soft", p, name, delegate { Leave(act); }); b.Height = 54; b.Margin = new Thickness(4); return b;
        }

        // ---- estado
        void ShowSound()
        {
            if (audio == null) return; double v = Math.Round(audio.Level * 100); bool off = audio.Mute || v == 0;
            mine = true; if (!volume.IsMouseCaptureWithin) volume.Value = v; mine = false; volIcon.Text = off ? "\uE74F" : v < 34 ? "\uE993" : v < 67 ? "\uE994" : "\uE767"; volName.Text = (audio.Mute ? L.T("Sem som") : v + "%") + (audio.Name.Length > 0 ? "  ·  " + audio.Name : "");
        }
        protected override async void Refresh()
        {
            try
            {
                ShowSound(); if (busy) return; busy = true;
                try
                {
                    if (wait < DateTime.Now)
                    {
                        Radio[] r = await Radios.All(); wifi = r.FirstOrDefault(x => x.Kind == RadioKind.WiFi); bt = r.FirstOrDefault(x => x.Kind == RadioKind.Bluetooth);
                        string who = await Task.Run(() => Radios.Network());
                        bool wlan = wifi != null; net.Icon.Text = wlan ? "\uE701" : "\uE839"; net.Name.Text = wlan ? "Wi-Fi" : L.T("Rede"); System.Windows.Automation.AutomationProperties.SetName(net.Box, net.Name.Text);
                        if (wlan && wifi.State != RadioState.On) net.Set(false, L.T("Desligado")); else net.Set(who != null, who ?? L.T("Sem conexão"));
                        blue.Box.Visibility = bt != null ? Visibility.Visible : Visibility.Collapsed;
                        if (bt != null) { bool on = bt.State == RadioState.On; string with = on ? await Radios.Devices() : ""; blue.Set(on, !on ? L.T("Desligado") : with.Length > 0 ? with : L.T("Ligado")); }
                    }
                    int l = await Task.Run(() => Screen2.Get()); lightRow.Visibility = l >= 0 ? Visibility.Visible : Visibility.Collapsed;
                    if (l >= 0 && !light.IsMouseCaptureWithin) { mine = true; light.Value = l; mine = false; }
                }
                finally { busy = false; }
            }
            catch (Exception ex) { Program.Log(ex); }
        }
        async void Flip(Radio r, Tile t)
        {
            try
            {
                bool on = r.State != RadioState.On; t.Set(on, on ? L.T("Ligando…") : L.T("Desligando…")); wait = DateTime.Now.AddSeconds(2);
                if (await Radios.Wait(r.SetStateAsync(on ? RadioState.On : RadioState.Off)) != RadioAccessStatus.Allowed) Leave(delegate { Shell.Launch2(r.Kind == RadioKind.Bluetooth ? "ms-settings:bluetooth" : "ms-settings:network-wifi"); });
                wait = DateTime.MinValue; Refresh();
            }
            catch (Exception ex) { Program.Log(ex); }
        }

        // Usado pela demonstracao: confere leitura e gravacao sem mudar nada de verdade.
        public async Task<string> Check()
        {
            string s = "rede: " + net.Info.Text + "; bluetooth: " + blue.Info.Text;
            if (bt != null) s += "; permissao do bluetooth: " + await Radios.Wait(bt.SetStateAsync(bt.State));
            if (audio == null) return s + "; sem saida de som";
            float v = audio.Level; bool m = audio.Mute; float other = v > .5f ? v - .02f : v + .02f; volume.Value = other * 100; float got = audio.Level; audio.Level = v; audio.Mute = m; ShowSound();
            return s + "; volume obedece: " + (Math.Abs(got - other) < .011) + "; volume devolvido: " + (Math.Abs(audio.Level - v) < .001 && audio.Mute == m) + "; brilho: " + lightRow.Visibility;
        }
    }

    // Wi-Fi e Bluetooth pela API do Windows. Fica separado para o resto do painel funcionar se ela faltar.
    static class Radios
    {
        static bool asked;
        // O compilador que vem no Windows nao sabe usar await direto nas chamadas do WinRT.
        public static Task<T> Wait<T>(global::Windows.Foundation.IAsyncOperation<T> op)
        {
            TaskCompletionSource<T> t = new TaskCompletionSource<T>();
            op.Completed = delegate(global::Windows.Foundation.IAsyncOperation<T> o, AsyncStatus s) { try { if (s == AsyncStatus.Canceled) t.TrySetCanceled(); else t.TrySetResult(o.GetResults()); } catch (Exception ex) { t.TrySetException(ex); } };
            return t.Task;
        }
        public static async Task<Radio[]> All()
        {
            if (!asked) { asked = true; await Wait(Radio.RequestAccessAsync()); }
            return (await Wait(Radio.GetRadiosAsync())).ToArray();
        }
        public static string Network() { ConnectionProfile p = NetworkInformation.GetInternetConnectionProfile(); return p == null ? null : p.ProfileName; }
        public static async Task<string> Devices()
        {
            List<string> l = new List<string>();
            foreach (string q in new[] { BluetoothDevice.GetDeviceSelectorFromConnectionStatus(BluetoothConnectionStatus.Connected), BluetoothLEDevice.GetDeviceSelectorFromConnectionStatus(BluetoothConnectionStatus.Connected) })
                foreach (DeviceInformation d in await Wait(DeviceInformation.FindAllAsync(q))) if (d.Name.Length > 0 && !l.Contains(d.Name)) l.Add(d.Name);
            return l.Count > 1 ? L.T("{0} conectados", l.Count) : l.FirstOrDefault() ?? "";
        }
    }

    // Brilho da tela de notebooks. Monitores externos nao respondem e o controle some.
    static class Screen2
    {
        static bool none;
        public static int Get()
        {
            if (none) return -1;
            try { using (ManagementObjectSearcher s = new ManagementObjectSearcher("root\\wmi", "SELECT CurrentBrightness FROM WmiMonitorBrightness WHERE Active=TRUE")) foreach (ManagementObject o in s.Get()) return (byte)o["CurrentBrightness"]; }
            catch (ManagementException) { }
            none = true; return -1;
        }
        public static void Set(byte v)
        {
            try { using (ManagementObjectSearcher s = new ManagementObjectSearcher("root\\wmi", "SELECT * FROM WmiMonitorBrightnessMethods WHERE Active=TRUE")) foreach (ManagementObject o in s.Get()) o.InvokeMethod("WmiSetBrightness", new object[] { (uint)0, v }); }
            catch (Exception ex) { Program.Log(ex); }
        }
    }

    // ================================================================== Volume da saida de som padrao
    [ComImport, Guid("A95664D2-9614-4F35-A746-DE8DB63617E6"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
    interface IMMDeviceEnumerator { [PreserveSig] int EnumAudioEndpoints(int flow, int mask, out IntPtr l); [PreserveSig] int GetDefaultAudioEndpoint(int flow, int role, out IMMDevice d); }
    [ComImport, Guid("D666063F-1587-4E43-81F1-B948E807363F"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
    interface IMMDevice { [PreserveSig] int Activate(ref Guid iid, int ctx, IntPtr p, [MarshalAs(UnmanagedType.IUnknown)] out object o); [PreserveSig] int OpenPropertyStore(int access, out IPropertyStore s); }
    [ComImport, Guid("5CDF2C82-841E-4546-9722-0CF74078229A"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
    interface IAudioEndpointVolume
    {
        void RegisterControlChangeNotify(IntPtr p); void UnregisterControlChangeNotify(IntPtr p); void GetChannelCount(out uint n);
        void SetMasterVolumeLevel(float db, ref Guid ctx); void SetMasterVolumeLevelScalar(float v, ref Guid ctx); void GetMasterVolumeLevel(out float db); void GetMasterVolumeLevelScalar(out float v);
        void SetChannelVolumeLevel(uint c, float db, ref Guid ctx); void SetChannelVolumeLevelScalar(uint c, float v, ref Guid ctx); void GetChannelVolumeLevel(uint c, out float db); void GetChannelVolumeLevelScalar(uint c, out float v);
        void SetMute([MarshalAs(UnmanagedType.Bool)] bool m, ref Guid ctx); void GetMute([MarshalAs(UnmanagedType.Bool)] out bool m);
    }
    class Audio : IDisposable
    {
        IAudioEndpointVolume v; Guid ctx = Guid.Empty; public string Name = "";
        public static Audio Default()
        {
            try
            {
                IMMDeviceEnumerator e = (IMMDeviceEnumerator)Activator.CreateInstance(Type.GetTypeFromCLSID(new Guid("BCDE0395-E52F-467C-8E3D-C4579291692E"))); IMMDevice d; object o; Guid g = typeof(IAudioEndpointVolume).GUID;
                if (e.GetDefaultAudioEndpoint(0, 1, out d) != 0 || d.Activate(ref g, 1, IntPtr.Zero, out o) != 0) return null; // sem saida de som
                Audio a = new Audio { v = (IAudioEndpointVolume)o }; IPropertyStore ps; PKEY k = new PKEY("A45C254E-DF1C-4EFD-8020-67D146A850E0", 2); PROPVARIANT p; // 2 = nome curto, como "Alto-falantes"
                if (d.OpenPropertyStore(0, out ps) == 0 && ps.GetValue(ref k, out p) == 0) { if (p.vt == 31) a.Name = Marshal.PtrToStringUni(p.p) ?? ""; N.PropVariantClear(ref p); }
                return a;
            }
            catch (Exception ex) { Program.Log(ex); return null; }
        }
        public float Level { get { float x; v.GetMasterVolumeLevelScalar(out x); return x; } set { v.SetMasterVolumeLevelScalar(Math.Max(0, Math.Min(1, value)), ref ctx); } }
        public bool Mute { get { bool m; v.GetMute(out m); return m; } set { v.SetMute(value, ref ctx); } }
        public void Dispose() { if (v != null) { Marshal.ReleaseComObject(v); v = null; } }
    }
}
