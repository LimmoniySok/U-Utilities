using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Threading;
using Microsoft.Win32;

namespace Island;

class IslandWindow : Window
{
    const string RunKey = @"Software\Microsoft\Windows\CurrentVersion\Run";

    readonly IModule[] modules = { new MediaModule(), new AlarmModule(), new TimerModule(), new CalendarModule(), new NotesModule(), new ClickerModule(), new ClipboardModule(), new ToolsModule(), new SettingsModule() };
    bool hidden, closing;
    const double W = 540, H = 700;
    bool pinned, side;
    double offset;
    double cx, cy;
    readonly Border island, header;
    readonly StackPanel root = new();
    System.Windows.Forms.NotifyIcon? tray;
    readonly TextBlock pill = Ui.Text();
    readonly DockPanel panel = new() { Visibility = Visibility.Collapsed };
    readonly ContentControl content = new() { Focusable = false, Margin = new Thickness(0, 8, 0, 0) };

    public IslandWindow()
    {
        WindowStyle = WindowStyle.None; AllowsTransparency = true; Background = Brushes.Transparent;
        Topmost = true; ShowInTaskbar = false; ResizeMode = ResizeMode.NoResize;
        Width = W; Height = H; // окно не меняет размер: прозрачные места пропускают клики
        Resources = Ui.Styles;
        FontFamily = new FontFamily("Segoe UI Variable, Segoe UI");

        var tabs = new StackPanel { Width = 108, Margin = new Thickness(0, 0, 6, 0) };
        var buttons = new List<Button>();
        foreach (var m in modules)
        {
            Button b = null!;
            b = Ui.Button(m.Title, () =>
            {
                content.Content = m.View;
                foreach (var other in buttons) { other.ClearValue(BackgroundProperty); other.Foreground = Theme.Text; }
                b.Background = Theme.Accent; b.Foreground = Brushes.White;
            });
            buttons.Add(b);
            tabs.Children.Add(b);
        }
        buttons[0].Background = Theme.Accent; buttons[0].Foreground = Brushes.White;
        content.Content = modules[0].View;
        tabs.Children.Add(Ui.Button("— Скрыть", () => Toggle()));
        DockPanel.SetDock(tabs, Dock.Left);
        panel.Children.Add(tabs);
        panel.Children.Add(content);

        pill.HorizontalAlignment = HorizontalAlignment.Center;
        pill.FontSize = 14; pill.TextAlignment = TextAlignment.Center; pill.VerticalAlignment = VerticalAlignment.Center;
        header = new Border { Background = Brushes.Transparent, Height = 26, Child = pill, Cursor = Cursors.SizeAll };
        root.Children.Add(header);
        root.Children.Add(panel);
        island = new Border
        {
            Background = Theme.Back, BorderBrush = Theme.Edge, BorderThickness = new Thickness(1.5),
            CornerRadius = new CornerRadius(10), Padding = new Thickness(10, 6, 10, 6),
            Width = 240, Child = root, ContextMenu = BuildMenu()
        };

        island.MouseEnter += (_, _) => Expand(true);
        island.MouseLeave += (_, _) => { if (!pinned && !header.IsMouseCaptured && (Keyboard.FocusedElement is not TextBox || !IsActive)) Expand(false); };
        Deactivated += (_, _) => { if (!pinned && !island.IsMouseOver) Expand(false); };

        Point start = default, from = default;
        header.MouseLeftButtonDown += (_, e) => { start = Screen(e); from = new Point(cx, cy); header.CaptureMouse(); };
        header.MouseMove += (_, e) =>
        {
            if (!header.IsMouseCaptured) return;
            var d = Screen(e) - start;
            cx = from.X + d.X; cy = from.Y + d.Y;
            Place();
        };
        header.MouseLeftButtonUp += (_, _) =>
        {
            header.ReleaseMouseCapture();
            // клик без перетаскивания закрепляет или открепляет
            if ((new Point(cx, cy) - from).Length < 5) { pinned = !pinned; Expand(true); Refresh(); return; }
            var a = SystemParameters.WorkArea;
            if (cx - a.Left < 160) cx = a.Left + 120;
            if (a.Right - cx < 160) cx = a.Right - 120;
            if (cy - a.Top < 40) cy = a.Top + 2;
            if (a.Bottom - cy < 90) cy = a.Bottom - 48;
            Place();
            Theme.X = cx; Theme.Y = cy; Theme.Save();
        };
        cx = double.IsNaN(Theme.X) ? SystemParameters.PrimaryScreenWidth / 2 : Theme.X;
        cy = Theme.Y;
        Place();
        Content = island;
        SourceInitialized += (_, _) =>
        {
            var handle = new System.Windows.Interop.WindowInteropHelper(this).Handle;
            SetWindowLong(handle, -20, GetWindowLong(handle, -20) | 0x80); // нет в Alt+Tab
        };
        tray = new System.Windows.Forms.NotifyIcon
        {
            Icon = System.Drawing.Icon.ExtractAssociatedIcon(Environment.ProcessPath!),
            Text = "U-Utilits", Visible = true, ContextMenuStrip = new()
        };
        tray.MouseClick += (_, e) => { if (e.Button == System.Windows.Forms.MouseButtons.Left) Toggle(); };
        tray.ContextMenuStrip.Items.Add("Показать / скрыть", null, (_, _) => Toggle());
        tray.ContextMenuStrip.Items.Add("Выход", null, (_, _) => Quit());
        Application.Current.Exit += (_, _) => tray.Dispose();

        // Наведение раскрывает, уход мыши сворачивает (кроме момента набора текста)
        island.MouseEnter += (_, _) => Expand(true);
        Deactivated += (_, _) => { if (!pinned && !island.IsMouseOver) Expand(false); };

        var timer = new DispatcherTimer { Interval = TimeSpan.FromSeconds(1) };
        timer.Tick += (_, _) => Refresh();
        timer.Start();
        Loaded += (_, _) => Decor.Load();
        Refresh();
    }

    [System.Runtime.InteropServices.DllImport("shell32.dll")]
    static extern int SHQueryUserNotificationState(out int state);

    [System.Runtime.InteropServices.DllImport("user32.dll")]
    static extern int GetWindowLong(IntPtr window, int index);
    [System.Runtime.InteropServices.DllImport("user32.dll")]
    static extern int SetWindowLong(IntPtr window, int index, int value);

    void Toggle() { hidden = !hidden; Expand(false); Refresh(); }

    // Прощание и плавное исчезновение за 2 секунды
    async void Quit()
    {
        if (closing || tray == null) return; // окно ещё не готово
        closing = true; hidden = false; Visibility = Visibility.Visible;
        Expand(false);
        IsHitTestVisible = false;
        pill.Text = "До встречи 👋";
        BeginAnimation(OpacityProperty, new System.Windows.Media.Animation.DoubleAnimation(0, TimeSpan.FromSeconds(1))
            { BeginTime = TimeSpan.FromSeconds(1) });
        await Task.Delay(2100);
        Application.Current.Shutdown();
    }

    void Expand(bool on)
    {
        panel.Visibility = on ? Visibility.Visible : Visibility.Collapsed;
        island.Width = on ? 526 : side ? 56 : 240;
        island.MinHeight = side ? (on ? offset + 150 : 150) : 0;
        island.Margin = new Thickness(0, side && !on ? offset : 0, 0, 0);
        header.Height = side && !on ? 130 : 26;
        if (side) Refresh();
    }

    Point Screen(MouseEventArgs e) =>
        PresentationSource.FromVisual(this)!.CompositionTarget.TransformFromDevice.Transform(PointToScreen(e.GetPosition(this)));

    // cx, cy — точка привязки; у боковых краёв островок становится вертикальным
    void Place()
    {
        double l = SystemParameters.VirtualScreenLeft, t = SystemParameters.VirtualScreenTop;
        double r = l + SystemParameters.VirtualScreenWidth, b = t + SystemParameters.VirtualScreenHeight;
        cx = Math.Clamp(cx, l + 120, r - 120);
        cy = Math.Clamp(cy, t, b - 48);
        side = (cx <= l + 121 || cx >= r - 121) && cy > t + 20 && cy < b - 90;
        var h = cx - l < W / 2 ? HorizontalAlignment.Left : r - cx < W / 2 ? HorizontalAlignment.Right : HorizontalAlignment.Center;
        bool bottom = !side && cy > t + (b - t) / 2;
        island.HorizontalAlignment = h;
        island.VerticalAlignment = bottom ? VerticalAlignment.Bottom : VerticalAlignment.Top;
        Left = h == HorizontalAlignment.Left ? cx - 120 : h == HorizontalAlignment.Right ? cx + 120 - W : cx - W / 2;
        Top = bottom ? cy + 46 - H : cy;
        if (side)
        {
            Top = Math.Clamp(cy - H / 2, t, Math.Max(t, b - H));
            offset = Math.Max(0, cy - 75 - Top);
        }
        if (root.Children.IndexOf(header) != (bottom ? 1 : 0))
        {
            root.Children.Remove(header);
            root.Children.Insert(bottom ? 1 : 0, header);
        }
        Expand(panel.Visibility == Visibility.Visible);
        if (!side) Refresh();
    }

    void Refresh()
    {
        if (closing) return;
        foreach (var m in modules) m.Tick();
        // Прячемся во время полноэкранных игр, видео и презентаций
        bool fullscreen = SHQueryUserNotificationState(out int state) == 0 && state is 2 or 3 or 4;
        Visibility = hidden || fullscreen ? Visibility.Hidden : Visibility.Visible;
        var status = modules.Select(m => m.Status).LastOrDefault(s => s != null);
        pill.Text = side && panel.Visibility != Visibility.Visible
            ? DateTime.Now.ToString("HH\nmm") + (status == null ? "" : "\n\n" + status.Split(' ')[0])
            : (pinned ? "📌 " : "") + DateTime.Now.ToString("HH:mm") + (status == null ? "" : "   " + status);
    }

    ContextMenu BuildMenu()
    {
        using var key = Registry.CurrentUser.OpenSubKey(RunKey);
        var auto = new MenuItem { Header = "Запускать вместе с Windows", IsCheckable = true, IsChecked = key?.GetValue("U-Utilits") != null };
        auto.Click += (_, _) =>
        {
            using var k = Registry.CurrentUser.CreateSubKey(RunKey);
            if (auto.IsChecked) k.SetValue("U-Utilits", $"\"{Environment.ProcessPath}\"");
            else k.DeleteValue("U-Utilits", false);
        };
        var exit = new MenuItem { Header = "Выход" };
        exit.Click += (_, _) => Quit();
        var menu = new ContextMenu();
        menu.Items.Add(auto);
        menu.Items.Add(exit);
        return menu;
    }
}
