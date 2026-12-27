using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Input;
using System.Windows.Interop;
using System.Windows.Markup;
using System.Windows.Media;

namespace MyDockGlass
{
    // Janela de ajustes. Cada mudanca vale na hora e fica salva no mydockglass.ini.
    public class SettingsWindow : Window
    {
        static SettingsWindow current;
        public static bool Focused { get { return current != null && current.IsActive; } }
        public static SettingsWindow Open()
        {
            if (current == null) { current = new SettingsWindow(); current.Show(); }
            if (current.WindowState == WindowState.Minimized) current.WindowState = WindowState.Normal;
            current.Activate(); N.SetForegroundWindow(new WindowInteropHelper(current).Handle);
            return current;
        }

        public readonly Grid Root = new Grid { Background = Ui.Brush("#1E1E21") };
        readonly StackPanel page = new StackPanel { Margin = new Thickness(26, 0, 26, 24) };
        readonly TextBlock title = Ui.Text("", 19, true); readonly ScrollViewer scroll = new ScrollViewer();
        readonly List<RadioButton> nav = new List<RadioButton>(); readonly List<TextBlock> navText = new List<TextBlock>(); readonly Button quit, min; readonly ResourceDictionary res = (ResourceDictionary)XamlReader.Parse(Xaml);
        StackPanel card; int section = -1; bool mine;

        static readonly string[,] Sections = {
            { "Dock", "\uE90C", "#0A84FF" }, { "Apps no Dock", "\uE71D", "#30B158" }, { "Aparência", "\uE790", "#BF5AF2" },
            { "Barras", "\uE737", "#FF9F0A" }, { "Geral", "\uE713", "#8E8E93" } };

        public SettingsWindow()
        {
            Width = 760; Height = 540; WindowStyle = WindowStyle.None; ResizeMode = ResizeMode.CanMinimize; WindowStartupLocation = WindowStartupLocation.CenterScreen;
            Background = Root.Background; Content = Root; FontFamily = Ui.Font; Foreground = Brushes.White; Icon = Shell.AppGridIcon(); Resources = res;
            Root.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(210) }); Root.ColumnDefinitions.Add(new ColumnDefinition());

            // ---- coluna da esquerda
            Border side = new Border { Background = Ui.Brush("#29292D"), BorderBrush = Ui.Brush("#3A3A3F"), BorderThickness = new Thickness(0, 0, 1, 0) }; Root.Children.Add(side);
            StackPanel sp = new StackPanel(); side.Child = sp;
            StackPanel lights = new StackPanel { Orientation = Orientation.Horizontal, Margin = new Thickness(16, 16, 0, 20) }; sp.Children.Add(lights);
            lights.Children.Add(quit = Light("#FF5F57", "\uE711", delegate { Close(); }));
            lights.Children.Add(min = Light("#FEBC2E", "\uE738", delegate { WindowState = WindowState.Minimized; }));
            for (int i = 0; i < Sections.GetLength(0); i++)
            {
                int n = i; StackPanel row = new StackPanel { Orientation = Orientation.Horizontal };
                TextBlock g = Ui.Glyph(Sections[i, 1], 13); g.HorizontalAlignment = HorizontalAlignment.Center;
                row.Children.Add(new Border { Width = 24, Height = 24, CornerRadius = new CornerRadius(6), Background = Ui.Brush(Sections[i, 2]), Child = g, Margin = new Thickness(0, 0, 9, 0) });
                TextBlock t = Ui.Text("", 13, false); navText.Add(t); row.Children.Add(t);
                RadioButton b = new RadioButton { Content = row, Style = (Style)res["nav"], GroupName = "nav" };
                b.Checked += delegate { Select(n); }; nav.Add(b); sp.Children.Add(b);
            }

            // ---- conteudo
            DockPanel right = new DockPanel(); Grid.SetColumn(right, 1); Root.Children.Add(right);
            Border head = new Border { Height = 58, Background = Brushes.Transparent, Child = title }; title.Margin = new Thickness(28, 8, 0, 0); DockPanel.SetDock(head, System.Windows.Controls.Dock.Top); right.Children.Add(head);
            scroll.VerticalScrollBarVisibility = ScrollBarVisibility.Auto; scroll.Content = page; scroll.Focusable = false; right.Children.Add(scroll);
            MouseButtonEventHandler drag = delegate { if (Mouse.LeftButton == MouseButtonState.Pressed) DragMove(); };
            head.MouseLeftButtonDown += drag; side.MouseLeftButtonDown += drag;
            PreviewKeyDown += delegate(object s, KeyEventArgs e) { if (e.Key == Key.Escape) { e.Handled = true; Close(); } };

            Action changed = delegate { if (!mine) Dispatcher.BeginInvoke(new Action(Refill)); };
            SourceInitialized += delegate
            {
                IntPtr h = new WindowInteropHelper(this).Handle; int round = 2, border = 0x00504A4A;
                N.DwmSetWindowAttribute(h, 33, ref round, 4); N.DwmSetWindowAttribute(h, 34, ref border, 4); Cfg.Changed += changed;
            };
            Closed += delegate { Cfg.Changed -= changed; current = null; };
            nav[0].IsChecked = true;
        }

        static void Say(DependencyObject o, string s) { System.Windows.Automation.AutomationProperties.SetName(o, s); }
        Button Light(string color, string glyph, Action act)
        {
            TextBlock g = new TextBlock { Text = glyph, FontFamily = Ui.Glyphs, FontSize = 7, FontWeight = FontWeights.Bold, Foreground = Ui.Brush("#99000000"), HorizontalAlignment = HorizontalAlignment.Center, VerticalAlignment = VerticalAlignment.Center };
            Button b = new Button { Style = (Style)res["light"], Background = Ui.Brush(color), Content = g, Margin = new Thickness(0, 0, 8, 0) };
            b.Click += delegate { act(); }; return b;
        }

        // ---------------------------------------------------------------- blocos de montagem
        void Card(string heading)
        {
            if (heading != null) { TextBlock t = Ui.Text(heading, 13, true); t.Margin = new Thickness(4, page.Children.Count > 0 ? 18 : 0, 0, 7); page.Children.Add(t); }
            card = new StackPanel(); page.Children.Add(new Border { Background = Ui.Brush("#2A2A2E"), BorderBrush = Ui.Brush("#3A3A3F"), BorderThickness = new Thickness(1), CornerRadius = new CornerRadius(10), Child = card });
        }
        DockPanel Row(string text, string detail, FrameworkElement control)
        {
            if (card.Children.Count > 0) card.Children.Add(new Border { Height = 1, Background = Ui.Brush("#3A3A3F"), Margin = new Thickness(14, 0, 14, 0) });
            DockPanel d = new DockPanel { MinHeight = 46, Margin = new Thickness(14, 5, 14, 5) };
            if (control != null)
            {
                control.VerticalAlignment = VerticalAlignment.Center; control.Margin = new Thickness(14, 0, 0, 0); DockPanel.SetDock(control, System.Windows.Controls.Dock.Right); d.Children.Add(control);
                if (string.IsNullOrEmpty(System.Windows.Automation.AutomationProperties.GetName(control))) Say(control, text);
            }
            StackPanel sp = new StackPanel { VerticalAlignment = VerticalAlignment.Center }; TextBlock t = Ui.Text(text, 13, false); t.TextTrimming = TextTrimming.CharacterEllipsis; sp.Children.Add(t);
            if (detail != null) { TextBlock s = Ui.Text(detail, 11.5, false); s.Foreground = Ui.Brush("#A6A6AD"); s.TextWrapping = TextWrapping.Wrap; s.Margin = new Thickness(0, 1, 0, 0); sp.Children.Add(s); }
            d.Children.Add(sp); card.Children.Add(d); return d;
        }
        void Do(Action a) { mine = true; try { a(); } catch (Exception ex) { Program.Log(ex); } finally { mine = false; } }

        void Switch(string text, string detail, bool on, Action<bool> act)
        {
            CheckBox c = new CheckBox { Style = (Style)res["switch"], IsChecked = on };
            c.Checked += delegate { Do(delegate { act(true); }); }; c.Unchecked += delegate { Do(delegate { act(false); }); };
            Row(text, detail, c);
        }
        void Switch(string text, string detail, string key, bool def, Action after)
        {
            Switch(text, detail, Cfg.On(key, def), delegate(bool v) { Cfg.Set(key, v); if (after != null) after(); });
        }
        void Range(string text, string key, double def, double min, double max, double step, Func<double, string> show)
        {
            double v0 = Math.Max(min, Math.Min(max, Cfg.Num(key, def))); StackPanel p = new StackPanel { Orientation = Orientation.Horizontal };
            Slider s = new Slider { Style = (Style)res["slider"], Minimum = min, Maximum = max, Value = v0, TickFrequency = step, IsSnapToTickEnabled = true, SmallChange = step, LargeChange = step * 4, Width = 190 }; Say(s, text); Say(p, text);
            TextBlock t = Ui.Text(show(v0), 12.5, false); t.Width = 66; t.TextAlignment = TextAlignment.Right; t.Foreground = Ui.Brush("#C8C8CE");
            s.ValueChanged += delegate { t.Text = show(s.Value); Do(delegate { Cfg.Set(key, s.Value.ToString("0.##", CultureInfo.InvariantCulture)); Program.Dock.Reload(false); }); };
            p.Children.Add(s); p.Children.Add(t); Row(text, null, p);
        }
        void Choice(string text, string key, string def, string[] labels, string[] values)
        {
            StackPanel p = new StackPanel { Orientation = Orientation.Horizontal }; Say(p, text);
            for (int i = 0; i < labels.Length; i++)
            {
                string v = values[i]; RadioButton r = new RadioButton { Style = (Style)res["seg"], Content = labels[i], GroupName = key, IsChecked = Cfg.Get(key, def) == v };
                r.Checked += delegate { Do(delegate { Cfg.Set(key, v); Program.Dock.Reload(false); }); }; p.Children.Add(r);
            }
            Row(text, null, new Border { Background = Ui.Brush("#3A3A3F"), CornerRadius = new CornerRadius(7), Padding = new Thickness(2), Child = p });
        }
        Button Push(string text, Action act) { Button b = new Button { Style = (Style)res["push"], Content = text }; Say(b, text); b.Click += delegate { act(); }; return b; }

        // ---------------------------------------------------------------- paginas
        public void Go(int n) { nav[n].IsChecked = true; }
        void Select(int n) { if (n == section) return; section = n; scroll.ScrollToTop(); Refill(); }
        void Relabel()
        {
            L.Tag(this); Title = L.T("Ajustes do MyDockGlass"); quit.ToolTip = L.T("Fechar"); Say(quit, L.T("Fechar")); min.ToolTip = L.T("Minimizar"); Say(min, L.T("Minimizar"));
            for (int i = 0; i < nav.Count; i++) { navText[i].Text = L.T(Sections[i, 0]); Say(nav[i], navText[i].Text); }
        }
        // Lista de idiomas em um menu. Os nomes ficam no proprio idioma, para qualquer pessoa achar o seu.
        Button LangButton()
        {
            string now = Cfg.Get("lang", "auto"); bool auto = Array.IndexOf(L.Codes, now) < 0; Button b = null;
            b = Push((auto ? L.T("Automático") + " · " : "") + L.Name + "  ▾", delegate
            {
                ContextMenu m = Ui.Menu(); Ui.Item(m, L.T("Automático (idioma do Windows)"), delegate { SetLang("auto"); }, auto); Ui.Sep(m);
                for (int i = 0; i < L.Codes.Length; i++) { string c = L.Codes[i]; Ui.Item(m, L.Names[i], delegate { SetLang(c); }, c == now); }
                m.PlacementTarget = b; m.Placement = PlacementMode.Bottom; m.VerticalOffset = 4; m.IsOpen = true; LangMenu = m;
            });
            Say(b, L.T("Idioma") + ": " + L.Name); return b;
        }
        public ContextMenu LangMenu;
        public void SetLang(string code) { Do(delegate { Cfg.Set("lang", code); Program.Relabel(); }); Refill(); }
        void Refill()
        {
            Relabel(); page.Children.Clear(); title.Text = L.T(Sections[section, 0]);
            if (section == 0)
            {
                Card(null);
                Range(L.T("Tamanho dos ícones"), "size", 50, 32, 80, 2, v => v.ToString("0") + " px");
                Range(L.T("Zoom ao passar o mouse"), "mag", 1.75, 1, 2.5, .05, v => v <= 1 ? L.T("Desligado") : v.ToString("0.00") + "×");
                Card(L.T("Comportamento"));
                Choice(L.T("Ocultar o Dock"), "hide", "smart", new[] { L.T("Automático"), L.T("Sempre"), L.T("Nunca") }, new[] { "smart", "always", "never" });
                Switch(L.T("Prévias das janelas"), L.T("Mostra a janela ao vivo quando o mouse para em um app aberto."), "previews", true, null);
                Note(L.T("No automático, o Dock se esconde quando uma janela encosta nele. Leve o mouse até a borda de baixo da tela para chamá-lo."));
            }
            else if (section == 1)
            {
                Card(null); List<DockItem> pins = Program.Dock == null ? new List<DockItem>() : Program.Dock.Pins.ToList();
                for (int i = 0; i < pins.Count; i++)
                {
                    DockItem it = pins[i]; StackPanel p = new StackPanel { Orientation = Orientation.Horizontal };
                    p.Children.Add(Small("\uE70E", L.T("Mover {0} para a esquerda", it.Name), i > 0, delegate { Program.Dock.MovePin(it, -1); }));
                    p.Children.Add(Small("\uE70D", L.T("Mover {0} para a direita", it.Name), i < pins.Count - 1, delegate { Program.Dock.MovePin(it, 1); }));
                    p.Children.Add(Small("\uE711", L.T("Remover {0} do Dock", it.Name), true, delegate { Program.Dock.Unpin(it); }));
                    Image im = new Image { Source = it.Img.Source, Width = 30, Height = 30, Margin = new Thickness(0, 0, 11, 0) }; RenderOptions.SetBitmapScalingMode(im, BitmapScalingMode.HighQuality);
                    Row(it.Name, null, p).Children.Insert(1, im);
                }
                if (pins.Count == 0) Row(L.T("Nenhum app fixado"), null, null);
                Note(L.T("Para adicionar, abra a grade de apps, clique com o botão direito em um app e escolha “Adicionar ao Dock”. Também dá para arrastar um programa ou uma pasta até o Dock."));
            }
            else if (section == 2)
            {
                Card(null);
                Switch(L.T("Ícones em blocos arredondados"), L.T("Deixa todos os ícones com o mesmo formato."), "tiles", true, delegate { Program.Dock.Reload(true); Program.Pad.Reset(); });
                Switch(L.T("Ferramentas do sistema na grade de apps"), L.T("Mostra também utilitários internos do Windows e apps que você ocultou. A busca sempre encontra todos."), "allapps", false, delegate { Program.Pad.Fill(); });
                Switch(L.T("Fundo de vidro"), L.T("Usa as cores do papel de parede, desfocadas. Desligado, o fundo fica cinza."), "blur", true, delegate { Program.Dock.Reload(false); });
            }
            else if (section == 3)
            {
                Card(L.T("Barra superior"));
                Switch(L.T("Mostrar a barra superior"), null, "topbar", true, Program.ShowBar);
                Switch(L.T("Uso de CPU e memória"), null, "stats", true, null);
                Card(L.T("Barra de tarefas do Windows"));
                Switch(L.T("Esconder a barra do Windows"), L.T("Ela volta quando você desliga esta opção ou encerra o MyDockGlass."), "hidetaskbar", false, delegate { Taskbar.Apply(); Program.Dock.Reload(false); });
            }
            else
            {
                Card(null); Row(L.T("Idioma"), null, LangButton());
                Switch(L.T("Abrir com o Windows no lugar da barra"), L.T("Ao ligar o computador, o MyDockGlass já aparece e a barra convencional fica escondida."), Program.Replacing, delegate(bool v) { Program.Replace(v); Dispatcher.BeginInvoke(new Action(Refill)); });
                Switch(L.T("Iniciar com o Windows"), L.T("Só abre o MyDockGlass, sem mexer na barra convencional."), Program.AutoStart, delegate(bool v) { Program.AutoStart = v; Dispatcher.BeginInvoke(new Action(Refill)); });
                Row(L.T("Restaurar ajustes de fábrica"), L.T("Mantém o idioma, os apps fixados e as pastas da grade de apps."), Push(L.T("Restaurar…"), delegate
                {
                    if (MessageBox.Show(this, L.T("Voltar todos os ajustes ao padrão? Os apps fixados continuam no Dock."), "MyDockGlass", MessageBoxButton.YesNo, MessageBoxImage.Question, MessageBoxResult.No) != MessageBoxResult.Yes) return;
                    Do(delegate { Cfg.Reset(); Taskbar.Apply(); Program.Dock.Reload(true); Program.ShowBar(); Program.Pad.Reset(); }); Refill();
                }));
                Row(L.T("Encerrar o MyDockGlass"), L.T("Fecha o Dock e devolve a barra do Windows."), Push(L.T("Encerrar"), Program.Quit));
                Note(L.T("Versão {0}", System.Reflection.Assembly.GetExecutingAssembly().GetName().Version.ToString(3)));
            }
        }
        void Note(string s) { TextBlock t = Ui.Text(s, 11.5, false); t.Foreground = Ui.Brush("#A6A6AD"); t.TextWrapping = TextWrapping.Wrap; t.Margin = new Thickness(5, 9, 5, 0); page.Children.Add(t); }
        Button Small(string glyph, string name, bool on, Action act)
        {
            Button b = new Button { Style = (Style)res["push"], Content = new TextBlock { Text = glyph, FontFamily = Ui.Glyphs, FontSize = 10 }, MinWidth = 28, Padding = new Thickness(0), Margin = new Thickness(5, 0, 0, 0), IsEnabled = on, ToolTip = name };
            Say(b, name); b.Click += delegate { Do(act); Refill(); }; return b;
        }

        // Usado pelo modo de demonstracao para achar um controle da pagina aberta.
        public T Find<T>(int index) where T : DependencyObject { return Walk(page).OfType<T>().ElementAt(index); }
        static IEnumerable<DependencyObject> Walk(DependencyObject o)
        {
            foreach (object c in LogicalTreeHelper.GetChildren(o)) { DependencyObject d = c as DependencyObject; if (d == null) continue; yield return d; foreach (DependencyObject x in Walk(d)) yield return x; }
        }

        public const string Xaml = @"
<ResourceDictionary xmlns='http://schemas.microsoft.com/winfx/2006/xaml/presentation' xmlns:x='http://schemas.microsoft.com/winfx/2006/xaml'>
  <Style x:Key='focus'><Setter Property='Control.Template'><Setter.Value><ControlTemplate><Border BorderBrush='#0A84FF' BorderThickness='2' CornerRadius='8' Margin='-3'/></ControlTemplate></Setter.Value></Setter></Style>
  <Style x:Key='nav' TargetType='RadioButton'>
    <Setter Property='Margin' Value='10,1'/><Setter Property='FocusVisualStyle' Value='{StaticResource focus}'/>
    <Setter Property='Template'><Setter.Value><ControlTemplate TargetType='RadioButton'>
      <Border x:Name='b' Background='Transparent' CornerRadius='7' Padding='8,5'><ContentPresenter/></Border>
      <ControlTemplate.Triggers>
        <Trigger Property='IsMouseOver' Value='True'><Setter TargetName='b' Property='Background' Value='#14FFFFFF'/></Trigger>
        <Trigger Property='IsChecked' Value='True'><Setter TargetName='b' Property='Background' Value='#0A6CFF'/></Trigger>
      </ControlTemplate.Triggers></ControlTemplate></Setter.Value></Setter>
  </Style>
  <Style x:Key='seg' TargetType='RadioButton'>
    <Setter Property='Foreground' Value='White'/><Setter Property='FontSize' Value='12.5'/><Setter Property='FocusVisualStyle' Value='{StaticResource focus}'/>
    <Setter Property='Template'><Setter.Value><ControlTemplate TargetType='RadioButton'>
      <Border x:Name='b' Background='Transparent' CornerRadius='5' Padding='12,3,12,4'><ContentPresenter/></Border>
      <ControlTemplate.Triggers><Trigger Property='IsChecked' Value='True'><Setter TargetName='b' Property='Background' Value='#0A6CFF'/></Trigger></ControlTemplate.Triggers></ControlTemplate></Setter.Value></Setter>
  </Style>
  <Style x:Key='push' TargetType='Button'>
    <Setter Property='Foreground' Value='White'/><Setter Property='FontSize' Value='12.5'/><Setter Property='MinWidth' Value='90'/><Setter Property='Height' Value='27'/><Setter Property='Padding' Value='12,0'/><Setter Property='FocusVisualStyle' Value='{StaticResource focus}'/>
    <Setter Property='Template'><Setter.Value><ControlTemplate TargetType='Button'>
      <Border x:Name='b' Background='#48484E' CornerRadius='6' Padding='{TemplateBinding Padding}'><ContentPresenter HorizontalAlignment='Center' VerticalAlignment='Center'/></Border>
      <ControlTemplate.Triggers>
        <Trigger Property='IsMouseOver' Value='True'><Setter TargetName='b' Property='Background' Value='#5A5A61'/></Trigger>
        <Trigger Property='IsPressed' Value='True'><Setter TargetName='b' Property='Background' Value='#6B6B73'/></Trigger>
        <Trigger Property='IsEnabled' Value='False'><Setter Property='Opacity' Value='0.35'/></Trigger>
      </ControlTemplate.Triggers></ControlTemplate></Setter.Value></Setter>
  </Style>
  <Style x:Key='light' TargetType='Button'>
    <Setter Property='Width' Value='13'/><Setter Property='Height' Value='13'/><Setter Property='FocusVisualStyle' Value='{StaticResource focus}'/>
    <Setter Property='Template'><Setter.Value><ControlTemplate TargetType='Button'>
      <Grid><Ellipse Fill='{TemplateBinding Background}'/><ContentPresenter x:Name='c' Visibility='Hidden' HorizontalAlignment='Center' VerticalAlignment='Center'/></Grid>
      <ControlTemplate.Triggers><Trigger Property='IsMouseOver' Value='True'><Setter TargetName='c' Property='Visibility' Value='Visible'/></Trigger></ControlTemplate.Triggers></ControlTemplate></Setter.Value></Setter>
  </Style>
  <Style x:Key='switch' TargetType='CheckBox'>
    <Setter Property='FocusVisualStyle' Value='{StaticResource focus}'/>
    <Setter Property='Template'><Setter.Value><ControlTemplate TargetType='CheckBox'>
      <Border x:Name='t' Width='40' Height='23' CornerRadius='11.5' Background='#55555C'>
        <Ellipse x:Name='k' Width='19' Height='19' Fill='White' HorizontalAlignment='Left' Margin='2,0,0,0'/></Border>
      <ControlTemplate.Triggers><Trigger Property='IsChecked' Value='True'>
        <Setter TargetName='t' Property='Background' Value='#30B158'/>
        <Trigger.EnterActions><BeginStoryboard><Storyboard><ThicknessAnimation Storyboard.TargetName='k' Storyboard.TargetProperty='Margin' To='19,0,0,0' Duration='0:0:0.14'/></Storyboard></BeginStoryboard></Trigger.EnterActions>
        <Trigger.ExitActions><BeginStoryboard><Storyboard><ThicknessAnimation Storyboard.TargetName='k' Storyboard.TargetProperty='Margin' To='2,0,0,0' Duration='0:0:0.14'/></Storyboard></BeginStoryboard></Trigger.ExitActions>
      </Trigger></ControlTemplate.Triggers></ControlTemplate></Setter.Value></Setter>
  </Style>
  <Style x:Key='flat' TargetType='RepeatButton'><Setter Property='Focusable' Value='False'/><Setter Property='Template'><Setter.Value><ControlTemplate TargetType='RepeatButton'><Border Background='Transparent'/></ControlTemplate></Setter.Value></Setter></Style>
  <Style x:Key='slider' TargetType='Slider'>
    <Setter Property='IsMoveToPointEnabled' Value='True'/><Setter Property='VerticalAlignment' Value='Center'/><Setter Property='FocusVisualStyle' Value='{StaticResource focus}'/>
    <Setter Property='Template'><Setter.Value><ControlTemplate TargetType='Slider'>
      <Grid Height='24' Background='Transparent'><Border Height='4' CornerRadius='2' Background='#55555C' VerticalAlignment='Center'/>
        <Track x:Name='PART_Track'>
          <Track.DecreaseRepeatButton><RepeatButton Command='Slider.DecreaseLarge' Focusable='False'><RepeatButton.Template><ControlTemplate TargetType='RepeatButton'><Grid Background='Transparent'><Border Height='4' CornerRadius='2' Background='#0A84FF' VerticalAlignment='Center'/></Grid></ControlTemplate></RepeatButton.Template></RepeatButton></Track.DecreaseRepeatButton>
          <Track.IncreaseRepeatButton><RepeatButton Command='Slider.IncreaseLarge' Style='{StaticResource flat}'/></Track.IncreaseRepeatButton>
          <Track.Thumb><Thumb><Thumb.Template><ControlTemplate TargetType='Thumb'><Ellipse Width='18' Height='18' Fill='White'/></ControlTemplate></Thumb.Template></Thumb></Track.Thumb>
        </Track></Grid></ControlTemplate></Setter.Value></Setter>
  </Style>
  <Style TargetType='ScrollBar'>
    <Setter Property='Width' Value='10'/><Setter Property='Background' Value='Transparent'/>
    <Setter Property='Template'><Setter.Value><ControlTemplate TargetType='ScrollBar'>
      <Track x:Name='PART_Track' IsDirectionReversed='True'>
        <Track.DecreaseRepeatButton><RepeatButton Command='ScrollBar.PageUpCommand' Style='{StaticResource flat}'/></Track.DecreaseRepeatButton>
        <Track.IncreaseRepeatButton><RepeatButton Command='ScrollBar.PageDownCommand' Style='{StaticResource flat}'/></Track.IncreaseRepeatButton>
        <Track.Thumb><Thumb><Thumb.Template><ControlTemplate TargetType='Thumb'><Border Background='#66FFFFFF' CornerRadius='3' Margin='2'/></ControlTemplate></Thumb.Template></Thumb></Track.Thumb>
      </Track></ControlTemplate></Setter.Value></Setter>
  </Style>
</ResourceDictionary>";
    }
}
