using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Threading;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Input;
using System.Windows.Interop;
using System.Windows.Media;
using System.Windows.Media.Animation;
using System.Windows.Media.Imaging;
using System.Windows.Shapes;
using System.Windows.Threading;

namespace MyDockGlass
{
    public class PadFolder
    {
        public string Name = L.T("Nova pasta"); public List<string> Ids = new List<string>();
        public string Line { get { return Name + "|" + string.Join("|", Ids.ToArray()); } }
        public static PadFolder Parse(string s) { string[] p = s.Split('|'); return new PadFolder { Name = p[0], Ids = p.Skip(1).Where(x => x.Length > 0).ToList() }; }
    }

    // Tela cheia com todos os apps. Arraste um app sobre outro para criar uma pasta.
    public class AppGrid : Window
    {
        class Cell { public AppEntry App; public PadFolder Folder; public Border Box; }

        const int Cols = 7, Rows = 5, PerPage = Cols * Rows;
        public readonly Grid Root = new Grid(); readonly Grid stage = new Grid { RenderTransformOrigin = new Point(.5, .5) };
        readonly ScaleTransform zoom = new ScaleTransform(1, 1); readonly Glass glass = new Glass();
        readonly UniformGrid grid = new UniformGrid { Columns = Cols, Rows = Rows };
        readonly StackPanel dots = new StackPanel { Orientation = Orientation.Horizontal, HorizontalAlignment = HorizontalAlignment.Center };
        readonly TextBox box = new TextBox(); readonly TextBlock hint = Ui.Text(L.T("Buscar"), 14, false), empty = Ui.Text("", 18, false);
        readonly Grid overlay = new Grid { Visibility = Visibility.Collapsed, Focusable = true, FocusVisualStyle = null };
        readonly Canvas air = new Canvas { IsHitTestVisible = false }; readonly Image ghost = new Image { Width = 80, Height = 80, Opacity = .95, Visibility = Visibility.Collapsed };

        List<AppEntry> apps = new List<AppEntry>(); readonly List<PadFolder> folders;
        readonly List<Cell> cells = new List<Cell>(), inner = new List<Cell>();
        static readonly Dictionary<string, BitmapSource> icons = new Dictionary<string, BitmapSource>();
        int page, gen, menus; bool open; DateTime loaded;

        public AppGrid() : this(true) { }
        public AppGrid(bool load)
        {
            folders = Cfg.Folders.Select(PadFolder.Parse).ToList();
            Title = L.T("Grade de apps"); WindowStyle = WindowStyle.None; ResizeMode = ResizeMode.NoResize; Background = Brushes.Transparent; ShowInTaskbar = false; Topmost = true; Content = Root;
            Root.Children.Add(new Border { Background = Ui.Brush("#33000000"), IsHitTestVisible = false }); Root.Children.Add(stage); stage.RenderTransform = zoom;
            stage.RowDefinitions.Add(new RowDefinition { Height = new GridLength(96) }); stage.RowDefinitions.Add(new RowDefinition()); stage.RowDefinitions.Add(new RowDefinition { Height = new GridLength(168) });

            Plain(box, 14); System.Windows.Automation.AutomationProperties.SetName(box, L.T("Buscar apps"));
            DockPanel sp = new DockPanel(); TextBlock lens = Ui.Glyph("\uE721", 13); lens.Margin = new Thickness(11, 0, 7, 0); sp.Children.Add(lens);
            Grid tg = new Grid(); hint.Opacity = .6; hint.Margin = new Thickness(3, 0, 0, 1); hint.IsHitTestVisible = false; tg.Children.Add(hint); tg.Children.Add(box); sp.Children.Add(tg);
            Border search = new Border { Width = 270, Height = 34, CornerRadius = new CornerRadius(9), Background = Ui.Brush("#2EFFFFFF"), BorderBrush = Ui.Brush("#40FFFFFF"), BorderThickness = new Thickness(1), Child = sp, VerticalAlignment = VerticalAlignment.Bottom, HorizontalAlignment = HorizontalAlignment.Center };
            search.MouseLeftButtonUp += delegate(object s, MouseButtonEventArgs e) { e.Handled = true; }; stage.Children.Add(search);
            grid.Margin = new Thickness(130, 26, 130, 0); Grid.SetRow(grid, 1); stage.Children.Add(grid);
            empty.HorizontalAlignment = HorizontalAlignment.Center; empty.Opacity = .7; empty.Visibility = Visibility.Collapsed; Grid.SetRow(empty, 1); stage.Children.Add(empty);
            dots.VerticalAlignment = VerticalAlignment.Top; dots.Margin = new Thickness(0, 4, 0, 0); Grid.SetRow(dots, 2); stage.Children.Add(dots);
            Root.Children.Add(overlay); Root.Children.Add(air); air.Children.Add(ghost); RenderOptions.SetBitmapScalingMode(ghost, BitmapScalingMode.HighQuality);

            box.TextChanged += delegate { hint.Visibility = box.Text.Length == 0 ? Visibility.Visible : Visibility.Hidden; page = 0; Fill(); };
            PreviewKeyDown += OnKey;
            MouseWheel += delegate(object s, MouseWheelEventArgs e) { if (shown == null) Go(e.Delta < 0 ? 1 : -1); };
            Root.PreviewMouseMove += delegate(object s, MouseEventArgs e) { if (held != null && e.LeftButton == MouseButtonState.Pressed) MoveTo(e.GetPosition(Root)); };
            Root.PreviewMouseLeftButtonUp += delegate(object s, MouseButtonEventArgs e) { if (Release(e.GetPosition(Root))) e.Handled = true; };
            Root.MouseLeftButtonUp += delegate { Dismiss(); };
            Root.LostMouseCapture += delegate { if (dragging && Mouse.LeftButton == MouseButtonState.Pressed) CancelDrag(); };
            Deactivated += delegate { if (Program.Dock == null || menus == 0) Dismiss(); };
            SourceInitialized += delegate { N.MakeOverlay(this, false); N.GpuAlpha(this); };
            flip.Interval = TimeSpan.FromMilliseconds(650); flip.Tick += delegate { if (dragging && edge != 0) Go(edge); else flip.Stop(); };
            L.Tag(this); if (load) Reset();
        }
        public void Relabel() { L.Tag(this); Title = L.T("Grade de apps"); hint.Text = L.T("Buscar"); System.Windows.Automation.AutomationProperties.SetName(box, L.T("Buscar apps")); CloseFolder(); Fill(); }
        static void Plain(TextBox t, double size)
        {
            t.Background = Brushes.Transparent; t.BorderThickness = new Thickness(0); t.Foreground = Brushes.White; t.CaretBrush = Brushes.White; t.FontSize = size; t.FontFamily = Ui.Font; t.VerticalContentAlignment = VerticalAlignment.Center;
        }

        // ---------------------------------------------------------------- lista de apps
        // Le os apps instalados em segundo plano, para abrir na hora.
        public void Reset()
        {
            int g = ++gen; bool tile = Cfg.On("tiles", true); loaded = DateTime.Now;
            Thread t = new Thread(delegate()
            {
                try
                {
                    List<AppEntry> l = Shell.AllApps();
                    foreach (AppEntry a in l)
                    {
                        if (g != gen) return;
                        string key = tile + a.Id; BitmapSource b; lock (icons) icons.TryGetValue(key, out b);
                        if (b == null) { b = Shell.Icon(a.Id, tile); lock (icons) icons[key] = b; }
                        a.Icon = b;
                    }
                    Dispatcher.BeginInvoke(new Action(delegate { if (g != gen || dragging) return; apps = l; Fill(); if (!warm) Warm(); }));
                }
                catch (Exception ex) { Program.Log(ex); }
            });
            t.SetApartmentState(ApartmentState.STA); t.IsBackground = true; t.Priority = ThreadPriority.BelowNormal; t.Start();
        }
        public void LoadNow() { apps = Shell.AllApps(); foreach (AppEntry a in apps) a.Icon = Shell.Icon(a.Id, true); Fill(); Backdrop(16 / 9.0); }
        public List<AppEntry> Apps { get { return apps; } }

        public bool Visible(AppEntry a) { return Cfg.On("allapps", false) || (!a.System && !Cfg.Hidden.Contains(a.Id)); }
        List<AppEntry> Inside(PadFolder f) { return f.Ids.Select(id => apps.FirstOrDefault(a => a.Id == id)).Where(a => a != null).ToList(); }

        // Pastas primeiro, depois os apps em ordem alfabetica. A busca procura em tudo, inclusive dentro das pastas.
        List<Cell> Found()
        {
            string q = box.Text.Trim();
            if (q.Length == 0)
            {
                HashSet<string> grouped = new HashSet<string>(folders.SelectMany(f => f.Ids));
                return folders.Where(f => Inside(f).Count > 0).Select(f => new Cell { Folder = f }).Concat(apps.Where(a => Visible(a) && !grouped.Contains(a.Id)).Select(a => new Cell { App = a })).ToList();
            }
            CompareInfo c = CultureInfo.CurrentCulture.CompareInfo; CompareOptions o = CompareOptions.IgnoreCase | CompareOptions.IgnoreNonSpace;
            return apps.Where(a => c.IndexOf(a.Name, q, o) >= 0).OrderBy(a => c.IsPrefix(a.Name, q, o) ? 0 : 1).Select(a => new Cell { App = a }).ToList();
        }
        void Go(int d)
        {
            int max = Math.Max(0, (Found().Count - 1) / PerPage), to = Math.Max(0, Math.Min(max, page + d));
            if (to != page) { page = to; Fill(); Slide(d * 60); }
        }
        public void Fill()
        {
            List<Cell> f = Found(); page = Math.Max(0, Math.Min(page, (f.Count - 1) / PerPage)); grid.Children.Clear(); dots.Children.Clear(); cells.Clear(); target = null;
            empty.Text = apps.Count == 0 ? L.T("Carregando apps…") : L.T("Nenhum app encontrado"); empty.Visibility = f.Count == 0 ? Visibility.Visible : Visibility.Collapsed;
            bool first = box.Text.Trim().Length > 0;
            foreach (Cell c in f.Skip(page * PerPage).Take(PerPage)) { Build(c, null, first); cells.Add(c); grid.Children.Add(c.Box); first = false; }
            int pages = (f.Count + PerPage - 1) / PerPage;
            if (pages > 1) for (int i = 0; i < pages; i++)
                {
                    int n = i; Border hit = new Border { Background = Ui.Brush("#01000000"), Padding = new Thickness(6), Child = new Ellipse { Width = 7, Height = 7, Fill = Brushes.White, Opacity = i == page ? 1 : .35 } };
                    System.Windows.Automation.AutomationProperties.SetName(hit, L.T("Página {0}", i + 1));
                    hit.MouseLeftButtonUp += delegate(object s, MouseButtonEventArgs e) { e.Handled = true; Go(n - page); }; dots.Children.Add(hit);
                }
        }

        // ---------------------------------------------------------------- um item da grade
        static Image Pic(ImageSource s, double size) { Image im = new Image { Source = s, Width = size, Height = size }; RenderOptions.SetBitmapScalingMode(im, BitmapScalingMode.HighQuality); return im; }
        void Build(Cell c, PadFolder owner, bool selected)
        {
            StackPanel p = new StackPanel { VerticalAlignment = VerticalAlignment.Center, HorizontalAlignment = HorizontalAlignment.Center, Width = 128 }; string name = c.App != null ? c.App.Name : c.Folder.Name;
            if (c.App != null) p.Children.Add(Pic(c.App.Icon, 68));
            else
            {
                UniformGrid mini = new UniformGrid { Rows = 3, Columns = 3, Margin = new Thickness(8) };
                foreach (AppEntry a in Inside(c.Folder).Take(9)) mini.Children.Add(Pic(a.Icon, 14.5));
                p.Children.Add(new Border { Width = 62, Height = 62, Margin = new Thickness(3), CornerRadius = new CornerRadius(16), Background = Ui.Brush("#52FFFFFF"), BorderBrush = Ui.Brush("#40FFFFFF"), BorderThickness = new Thickness(1), Child = mini });
            }
            TextBlock t = Ui.Text(name, 13, false); t.TextTrimming = TextTrimming.CharacterEllipsis; t.TextAlignment = TextAlignment.Center; t.Margin = new Thickness(4, 6, 4, 0); p.Children.Add(t);
            Brush idle = selected ? Ui.Brush("#33FFFFFF") : Ui.Brush("#01000000");
            Border b = new Border { Child = p, CornerRadius = new CornerRadius(14), Padding = new Thickness(0, 8, 0, 8), Background = idle, HorizontalAlignment = HorizontalAlignment.Center, VerticalAlignment = VerticalAlignment.Center, ToolTip = name, RenderTransformOrigin = new Point(.5, .5) };
            if (dragging && c.App != null && c.App == held) b.Opacity = .25;
            System.Windows.Automation.AutomationProperties.SetName(b, c.App != null ? name : L.T("Pasta {0}", name)); c.Box = b;
            b.MouseEnter += delegate { if (!dragging) b.Background = Ui.Brush("#26FFFFFF"); }; b.MouseLeave += delegate { if (!dragging) b.Background = idle; };
            b.MouseLeftButtonDown += delegate(object s, MouseButtonEventArgs e) { if (c.App != null) Press(c.App, owner, e.GetPosition(Root)); };
            b.MouseLeftButtonUp += delegate(object s, MouseButtonEventArgs e) { e.Handled = true; if (c.App != null) Run(c.App); else OpenFolder(c.Folder, false); };
            b.MouseRightButtonUp += delegate(object s, MouseButtonEventArgs e) { e.Handled = true; ContextMenu m = Ui.Menu(); if (c.App != null) AppMenu(m, c.App); else FolderMenu(m, c.Folder); menus++; m.Closed += delegate { menus--; }; m.PlacementTarget = b; m.IsOpen = true; };
        }
        void AppMenu(ContextMenu m, AppEntry a)
        {
            PadFolder now = folders.FirstOrDefault(f => f.Ids.Contains(a.Id));
            Ui.Item(m, L.T("Abrir"), delegate { Run(a); }); Ui.Item(m, L.T("Adicionar ao Dock"), delegate { Program.Dock.Pin(a.Id); }); Ui.Sep(m);
            MenuItem to = Ui.Item(m, L.T("Mover para a pasta"), null);
            foreach (PadFolder f in folders.Where(x => x != now)) { PadFolder g = f; Ui.Item(to, g.Name, delegate { Put(a.Id, g); CloseFolder(); Fill(); }); }
            if (to.Items.Count > 0) Ui.Sep(to);
            Ui.Item(to, L.T("Nova pasta…"), delegate { PadFolder g = new PadFolder(); folders.Add(g); Put(a.Id, g); Fill(); OpenFolder(g, true); });
            if (now != null) Ui.Item(m, L.T("Tirar da pasta"), delegate { Put(a.Id, null); CloseFolder(); Fill(); });
            Ui.Sep(m); bool hid = Cfg.Hidden.Contains(a.Id);
            Ui.Item(m, hid ? L.T("Voltar a mostrar na grade de apps") : L.T("Ocultar da grade de apps"), delegate { if (hid) Cfg.Hidden.Remove(a.Id); else { Cfg.Hidden.Add(a.Id); Put(a.Id, null); } Cfg.Save(); CloseFolder(); Fill(); });
        }
        void FolderMenu(ContextMenu m, PadFolder f)
        {
            Ui.Item(m, L.T("Abrir"), delegate { OpenFolder(f, false); }); Ui.Item(m, L.T("Renomear"), delegate { OpenFolder(f, true); }); Ui.Sep(m);
            Ui.Item(m, L.T("Desfazer pasta"), delegate { folders.Remove(f); SaveFolders(); Fill(); });
        }
        void Run(AppEntry a) { Dismiss(); Shell.Launch(a.Id); }

        // ---------------------------------------------------------------- pastas
        void SaveFolders() { Cfg.Folders = folders.Select(f => f.Line).ToList(); Cfg.Save(); }
        // Coloca o app em uma pasta; com null, ele volta para a grade.
        void Put(string id, PadFolder to)
        {
            foreach (PadFolder f in folders) if (f != to) f.Ids.Remove(id);
            if (to != null && !to.Ids.Contains(id)) to.Ids.Add(id);
            folders.RemoveAll(f => f.Ids.Count == 0); SaveFolders();
        }

        PadFolder shown; TextBox title; Border panel;
        void OpenFolder(PadFolder f, bool rename)
        {
            shown = f; overlay.Children.Clear(); inner.Clear();
            Border shade = new Border { Background = Ui.Brush("#40000000") }; shade.MouseLeftButtonUp += delegate(object s, MouseButtonEventArgs e) { e.Handled = true; CloseFolder(); }; overlay.Children.Add(shade);
            title = new TextBox { Text = f.Name, MaxLength = 40, TextAlignment = TextAlignment.Center, Width = 420, Margin = new Thickness(0, 0, 0, 14), HorizontalAlignment = HorizontalAlignment.Center, ToolTip = L.T("Clique para renomear") }; Plain(title, 27);
            System.Windows.Automation.AutomationProperties.SetName(title, L.T("Nome da pasta")); TextBox mine = title; title.LostKeyboardFocus += delegate { Rename(f, mine); };
            List<AppEntry> l = Inside(f); WrapPanel wrap = new WrapPanel { Width = 146 * Math.Max(3, Math.Min(5, l.Count)) };
            foreach (AppEntry a in l) { Cell c = new Cell { App = a }; Build(c, f, false); c.Box.Margin = new Thickness(9, 6, 9, 6); inner.Add(c); wrap.Children.Add(c.Box); }
            panel = new Border { CornerRadius = new CornerRadius(34), Background = Ui.Brush("#4DFFFFFF"), BorderBrush = Ui.Brush("#40FFFFFF"), BorderThickness = new Thickness(1), Padding = new Thickness(22, 18, 22, 18), HorizontalAlignment = HorizontalAlignment.Center, Child = new ScrollViewer { VerticalScrollBarVisibility = ScrollBarVisibility.Hidden, MaxHeight = 420, Content = wrap, Focusable = false } };
            panel.MouseLeftButtonDown += delegate { overlay.Focus(); }; panel.MouseLeftButtonUp += delegate(object s, MouseButtonEventArgs e) { e.Handled = true; };
            title.MouseLeftButtonUp += delegate(object s, MouseButtonEventArgs e) { e.Handled = true; };
            StackPanel all = new StackPanel { VerticalAlignment = VerticalAlignment.Center, HorizontalAlignment = HorizontalAlignment.Center, RenderTransformOrigin = new Point(.5, .5), Margin = new Thickness(0, 0, 0, 70) }; all.Children.Add(title); all.Children.Add(panel); overlay.Children.Add(all);
            overlay.Visibility = Visibility.Visible; Pop(all, true, null);
            if (rename) { title.Focus(); title.SelectAll(); } else overlay.Focus();
        }
        void Rename(PadFolder f, TextBox t)
        {
            string s = t.Text.Replace("|", " ").Trim(); if (s.Length == 0) s = L.T("Pasta"); t.Text = s;
            if (s == f.Name) return; f.Name = s; SaveFolders(); Fill();
        }
        void CloseFolder()
        {
            if (shown == null) return;
            if (title != null) Rename(shown, title);
            shown = null; FrameworkElement all = (FrameworkElement)overlay.Children[1]; inner.Clear();
            Pop(all, false, delegate { if (shown == null) { overlay.Visibility = Visibility.Collapsed; overlay.Children.Clear(); } }); if (open) box.Focus();
        }
        void Pop(FrameworkElement e, bool show, Action done)
        {
            CubicEase ez = new CubicEase { EasingMode = show ? EasingMode.EaseOut : EasingMode.EaseIn }; Duration d = TimeSpan.FromMilliseconds(show ? 240 : 150);
            ScaleTransform s = new ScaleTransform(1, 1); e.RenderTransform = s; DoubleAnimation z = new DoubleAnimation(show ? .7 : 1, show ? 1 : .8, d) { EasingFunction = ez };
            s.BeginAnimation(ScaleTransform.ScaleXProperty, z); s.BeginAnimation(ScaleTransform.ScaleYProperty, z);
            DoubleAnimation o = new DoubleAnimation(show ? 0 : 1, show ? 1 : 0, d); if (done != null) o.Completed += delegate { done(); }; overlay.BeginAnimation(OpacityProperty, o);
            stage.BeginAnimation(OpacityProperty, new DoubleAnimation(show ? .06 : 1, d));
        }

        // ---------------------------------------------------------------- arrastar
        AppEntry held; PadFolder heldFrom; Point heldAt; bool dragging; Cell target; int edge; readonly DispatcherTimer flip = new DispatcherTimer();

        public void Press(AppEntry a, PadFolder from, Point p) { held = a; heldFrom = from; heldAt = p; }
        public void MoveTo(Point p)
        {
            if (held == null) return;
            if (!dragging)
            {
                if ((p - heldAt).Length < 8 || box.Text.Trim().Length > 0) return;
                dragging = true; Root.CaptureMouse(); ghost.Source = held.Icon; ghost.Visibility = Visibility.Visible;
                foreach (Cell c in cells.Concat(inner)) if (c.App == held) c.Box.Opacity = .25;
            }
            Canvas.SetLeft(ghost, p.X - 40); Canvas.SetTop(ghost, p.Y - 40);
            if (shown != null) { if (Bounds(panel).Contains(p)) return; CloseFolder(); } // saiu da pasta: continua arrastando na grade
            Cell over = cells.FirstOrDefault(c => c.App != held && Bounds(c.Box).Contains(p));
            if (over != target) { Mark(target, false); target = over; Mark(target, true); }
            int e = p.X < 70 ? -1 : p.X > Root.ActualWidth - 70 ? 1 : 0; if (e != edge) { edge = e; flip.Stop(); if (e != 0) flip.Start(); }
        }
        // Devolve true quando o gesto foi um arraste, para nao contar como clique.
        public bool Release(Point p)
        {
            bool was = dragging; AppEntry a = held; PadFolder from = heldFrom; Cell t = target; bool still = shown != null;
            EndDrag(); if (!was) return false;
            if (still) { foreach (Cell c in inner) c.Box.Opacity = 1; return true; } // soltou dentro da propria pasta
            PadFolder made = null;
            if (t == null) { if (from != null) Put(a.Id, null); }
            else if (t.Folder != null) Put(a.Id, t.Folder);
            else { made = new PadFolder(); made.Ids.Add(t.App.Id); folders.Add(made); Put(a.Id, made); page = 0; }
            Fill(); if (made != null) OpenFolder(made, true);
            return true;
        }
        void EndDrag() { Mark(target, false); held = null; heldFrom = null; target = null; dragging = false; edge = 0; flip.Stop(); ghost.Visibility = Visibility.Collapsed; if (Root.IsMouseCaptured) Root.ReleaseMouseCapture(); }
        void CancelDrag() { EndDrag(); Fill(); }
        static void Mark(Cell c, bool on)
        {
            if (c == null) return; c.Box.Background = on ? Ui.Brush("#59FFFFFF") : Ui.Brush("#01000000"); c.Box.RenderTransform = on ? new ScaleTransform(1.08, 1.08) : null;
        }
        Rect Bounds(FrameworkElement e) { return e.IsVisible && Root.IsAncestorOf(e) ? e.TransformToAncestor(Root).TransformBounds(new Rect(e.RenderSize)) : Rect.Empty; }
        // Usado pela demonstracao: posicao de um app ou de uma pasta na tela.
        public Point Spot(string name)
        {
            UpdateLayout(); Cell c = (shown != null ? inner : cells).First(x => (x.App != null ? x.App.Name : x.Folder.Name) == name); Rect r = Bounds(c.Box); if (r.IsEmpty) throw new InvalidOperationException("Grade fechada: " + name); return new Point(r.X + r.Width / 2, r.Y + r.Height / 2);
        }
        public void DemoDrag(string app, Point to)
        {
            Cell c = (shown != null ? inner : cells).First(x => x.App != null && x.App.Name == app); Point a = Spot(app); Press(c.App, shown, a);
            for (int i = 1; i <= 10; i++) MoveTo(new Point(a.X + (to.X - a.X) * i / 10, a.Y + (to.Y - a.Y) * i / 10));
        }
        public void DemoOpen(string folder) { OpenFolder(folders.First(f => f.Name == folder), false); }
        public void DemoName(string s) { title.Text = s; CloseFolder(); }
        public string Summary { get { return string.Join("; ", folders.Select(f => f.Name + " [" + string.Join(", ", Inside(f).Select(a => a.Name).ToArray()) + "]").ToArray()); } }

        // ---------------------------------------------------------------- teclado
        void OnKey(object s, KeyEventArgs e)
        {
            if (shown != null)
            {
                if (e.Key == Key.Escape) { e.Handled = true; CloseFolder(); }
                else if (e.Key == Key.Enter && title.IsKeyboardFocused) { e.Handled = true; overlay.Focus(); }
                return;
            }
            if (e.Key == Key.Escape) { e.Handled = true; if (dragging) CancelDrag(); else if (box.Text.Length > 0) box.Clear(); else Dismiss(); }
            else if (e.Key == Key.Enter) { e.Handled = true; Cell a = Found().FirstOrDefault(); if (a != null && a.App != null && box.Text.Trim().Length > 0) Run(a.App); }
            else if (e.Key == Key.PageDown || (e.Key == Key.Right && box.Text.Length == 0)) { e.Handled = true; Go(1); }
            else if (e.Key == Key.PageUp || (e.Key == Key.Left && box.Text.Length == 0)) { e.Handled = true; Go(-1); }
        }

        // ---------------------------------------------------------------- animacao
        // Troca de pagina: desliza e clareia.
        void Slide(double dx)
        {
            CubicEase ez = new CubicEase { EasingMode = EasingMode.EaseOut }; Duration d = TimeSpan.FromMilliseconds(260); TranslateTransform tr = new TranslateTransform(); grid.RenderTransform = tr;
            grid.BeginAnimation(OpacityProperty, new DoubleAnimation(0, 1, d) { EasingFunction = ez }); tr.BeginAnimation(TranslateTransform.XProperty, new DoubleAnimation(dx, 0, d) { EasingFunction = ez });
        }

        // Abrir e fechar usam um unico valor (0 a 1) para o fundo e os icones, entao nada aparece antes da hora.
        // Se o usuario clicar no meio do caminho, a animacao volta de onde estava.
        double prog, goal; bool moving, warm; int rest; TimeSpan prev; public readonly List<double> Frames = new List<double>();
        const double InTime = .32, OutTime = .24;
        public bool Opened { get { return open; } }
        void Pose() { double e = prog * prog * (3 - 2 * prog); Root.Opacity = e; zoom.ScaleX = zoom.ScaleY = 1 + .14 * (1 - e); }
        double Dpi() { PresentationSource s = PresentationSource.FromVisual(this); return s == null ? 1.25 : s.CompositionTarget.TransformToDevice.M11; }
        void Animate(double to)
        {
            goal = to; rest = 0; if (moving) return;
            moving = true; prev = TimeSpan.Zero; stage.CacheMode = new BitmapCache(Dpi()); CompositionTarget.Rendering += Step;
        }
        void Step(object s, EventArgs a)
        {
            TimeSpan now = ((RenderingEventArgs)a).RenderingTime; if (now == prev) return;
            double dt = prev == TimeSpan.Zero ? 0 : (now - prev).TotalSeconds; prev = now; if (dt > 0 && Frames.Count < 500) Frames.Add(dt * 1000);
            dt = Math.Min(dt, .034); // um quadro atrasado nao faz a animacao pular
            if (prog != goal) { prog = goal > prog ? Math.Min(1, prog + dt / InTime) : Math.Max(0, prog - dt / OutTime); Pose(); return; }
            if (rest++ < 1) return; // garante que o ultimo quadro foi desenhado
            CompositionTarget.Rendering -= Step; moving = false; stage.CacheMode = null;
            if (goal > 0) return;
            Hide(); if (page != 0 || box.Text.Length > 0) { page = 0; box.Clear(); Fill(); } // ja deixa pronto para a proxima vez
            if ((DateTime.Now - loaded).TotalSeconds > 60) Reset(); // apps instalados ou removidos aparecem na proxima abertura
        }
        void Backdrop(double aspect) { if (glass.Refresh(aspect) || Root.Background == null) Root.Background = glass.Brush != null ? (Brush)glass.Brush : Ui.Brush("#26262B"); }
        IntPtr Fit()
        {
            MONITORINFO m = N.Primary(); IntPtr h = new WindowInteropHelper(this).EnsureHandle(); double k = HwndSource.FromHwnd(h).CompositionTarget.TransformToDevice.M11;
            if (Width != m.Mon.W / k || Height != m.Mon.H / k) { Left = m.Mon.L / k; Top = m.Mon.T / k; Width = m.Mon.W / k; Height = m.Mon.H / k; }
            Backdrop((double)m.Mon.W / m.Mon.H); return h;
        }
        // Monta a janela uma vez, invisivel, para o primeiro clique ja ser suave.
        void Warm()
        {
            warm = true; if (open || IsVisible) return;
            Fit(); prog = 0; Pose(); ShowActivated = false; Show(); ShowActivated = true; Animate(0);
        }
        public void Toggle()
        {
            if (open) { Dismiss(); return; }
            open = true; warm = true; IntPtr h = Fit(); if (!moving) { prog = 0; Pose(); }
            if (!IsVisible) Show();
            Activate(); N.SetForegroundWindow(h); box.Focus(); Program.Dock.Raise(); Animate(1);
        }
        public void Dismiss() { if (!open) return; open = false; if (dragging) CancelDrag(); CloseFolder(); Animate(0); }
    }
}
