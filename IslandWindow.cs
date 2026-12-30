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

    readonly IModule[] modules = { new MediaModule(), new AlarmModule(), new TimerModule(), new CalendarModule(), new NotesModule(), new SettingsModule() };
    bool hidden, closing;
    System.Windows.Forms.NotifyIcon? tray;
    readonly TextBlock pill = Ui.Text();
    readonly StackPanel panel = new() { Visibility = Visibility.Collapsed, Width = 440 };
    readonly ContentControl content = new() { Focusable = false, Margin = new Thickness(0, 8, 0, 0) };

    public IslandWindow()
    {
        WindowStyle = WindowStyle.None; AllowsTransparency = true; Background = Brushes.Transparent;
        Topmost = true; ShowInTaskbar = false; ResizeMode = ResizeMode.NoResize;
        SizeToContent = SizeToContent.WidthAndHeight; Top = 4;
        FontFamily = new FontFamily("Segoe UI Variable, Segoe UI");
        SizeChanged += (_, _) => Left = (SystemParameters.PrimaryScreenWidth - ActualWidth) / 2;

        var tabs = new WrapPanel { HorizontalAlignment = HorizontalAlignment.Center };
        foreach (var m in modules) tabs.Children.Add(Ui.Button(m.Title, () => content.Content = m.View));
        var hide = Ui.Button("—", () => Toggle());
        hide.ToolTip = "Скрыть (вернуть можно из трея)";
        tabs.Children.Add(hide);
        content.Content = modules[0].View;
        panel.Children.Add(tabs);
        panel.Children.Add(content);

        pill.HorizontalAlignment = HorizontalAlignment.Center;
        pill.MaxWidth = 360;
        var root = new StackPanel();
        root.Children.Add(pill);
        root.Children.Add(panel);
        var island = new Border
        {
            Background = Theme.Back, BorderBrush = Theme.Accent, BorderThickness = new Thickness(1.5),
            CornerRadius = new CornerRadius(20), Padding = new Thickness(18, 8, 18, 10),
            MinWidth = 180, Child = root, ContextMenu = BuildMenu()
        };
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
        island.MouseLeave += (_, _) => { if (Keyboard.FocusedElement is not TextBox || !IsActive) Expand(false); };
        Deactivated += (_, _) => { if (!island.IsMouseOver) Expand(false); };

        var timer = new DispatcherTimer { Interval = TimeSpan.FromSeconds(1) };
        timer.Tick += (_, _) => Refresh();
        timer.Start();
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
        if (closing) return;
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
        pill.Margin = new Thickness(0, 0, 0, on ? 8 : 0);
    }

    void Refresh()
    {
        if (closing) return;
        foreach (var m in modules) m.Tick();
        // Прячемся во время полноэкранных игр, видео и презентаций
        bool fullscreen = SHQueryUserNotificationState(out int state) == 0 && state is 2 or 3 or 4;
        Visibility = hidden || fullscreen ? Visibility.Hidden : Visibility.Visible;
        var status = modules.Select(m => m.Status).LastOrDefault(s => s != null);
        pill.Text = DateTime.Now.ToString("HH:mm") + (status == null ? "" : "   " + status);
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
