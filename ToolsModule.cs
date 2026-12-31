using System.Diagnostics;
using System.IO;
using System.Runtime.InteropServices;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Threading;

namespace Island;

class ToolsModule : IModule
{
    [DllImport("kernel32.dll")] static extern uint SetThreadExecutionState(uint flags);
    [DllImport("user32.dll")] static extern short GetAsyncKeyState(int key);
    [DllImport("user32.dll")] static extern IntPtr GetForegroundWindow();
    [DllImport("user32.dll")] static extern int GetWindowLong(IntPtr w, int i);
    [DllImport("user32.dll")] static extern bool SetWindowPos(IntPtr w, IntPtr after, int x, int y, int cx, int cy, uint flags);
    [DllImport("user32.dll")] static extern bool GetCursorPos(out Pos p);
    [DllImport("user32.dll")] static extern IntPtr GetDC(IntPtr w);
    [DllImport("user32.dll")] static extern int ReleaseDC(IntPtr w, IntPtr dc);
    [DllImport("gdi32.dll")] static extern uint GetPixel(IntPtr dc, int x, int y);
    [DllImport("powrprof.dll")] static extern bool SetSuspendState(bool hibernate, bool force, bool noWake);
    struct Pos { public int X, Y; }

    static string Launch => Path.Combine(Store.Dir, "launcher.txt");
    public string Title => "Утилиты";
    public FrameworkElement View { get; }
    public string? Status { get; private set; }

    readonly TextBlock awakeText = Ui.Text("Компьютер засыпает как обычно", 12), powerText = Ui.Text("Не запланировано", 12), colorText = Ui.Text("Наведите курсор и нажмите Ctrl", 12);
    readonly Border swatch = new() { Width = 30, Height = 30, CornerRadius = new CornerRadius(6), Margin = new Thickness(4) };
    readonly WrapPanel apps = new();
    readonly StackPanel outputs = new();
    readonly Button mic;
    DateTime? awakeUntil, powerAt;
    string power = "";
    bool picking, topDown, micDown, muted, warned;

    public ToolsModule()
    {
        mic = Ui.Button("🎤 Микрофон включён", ToggleMic);
        var minutes = new TextBox { Text = "30", Width = 55 };
        var site = new TextBox { Width = 170, ToolTip = "Адрес сайта" };
        void Plan(string what)
        {
            if (!int.TryParse(minutes.Text, out var m) || m is < 1 or > 10000) return;
            power = what; powerAt = DateTime.Now.AddMinutes(m); warned = false;
        }
        var view = new StackPanel();
        view.Children.Add(Card("Звук и микрофон", mic, Ui.Text("Ctrl+Alt+M", 11), outputs));
        view.Children.Add(Card("Не спать", awakeText, Ui.Row(
            Ui.Button("Выкл", () => Awake(null)), Ui.Button("1 час", () => Awake(DateTime.Now.AddHours(1))), Ui.Button("Всегда", () => Awake(DateTime.MaxValue)))));
        view.Children.Add(Card("Поверх всех окон", Ui.Text("Щёлкните по окну и нажмите Ctrl+Alt+T", 12)));
        view.Children.Add(Card("Пипетка", Ui.Row(swatch, Ui.Primary("Взять цвет", () => picking = true)), colorText));
        view.Children.Add(Card("Таймер питания", Ui.Row(Ui.Text("Через минут "), minutes), Ui.Row(
            Ui.Button("Выключить", () => Plan("Выключение")), Ui.Button("Сон", () => Plan("Сон")),
            Ui.Button("Перезагрузка", () => Plan("Перезагрузка")), Ui.Button("Отмена", () => powerAt = null)), powerText));
        view.Children.Add(Card("Быстрый запуск (правый клик удаляет)", apps,
            Ui.Row(Ui.Button("+ Файл", () => { var d = new Microsoft.Win32.OpenFileDialog(); if (d.ShowDialog() == true) Add(d.FileName); }),
                   Ui.Button("+ Папка", () => { var d = new Microsoft.Win32.OpenFolderDialog(); if (d.ShowDialog() == true) Add(d.FolderName); })),
            Ui.Row(site, Ui.Button("+ Сайт", () => { var s = site.Text.Trim(); if (s != "") Add(s.Contains("://") ? s : "https://" + s); site.Text = ""; }))));
        View = new ScrollViewer { Content = view, MaxHeight = 500, VerticalScrollBarVisibility = ScrollBarVisibility.Auto };
        View.IsVisibleChanged += (_, _) => { if (View.IsVisible) Outputs(); };
        DrawApps();
        var timer = new DispatcherTimer { Interval = TimeSpan.FromMilliseconds(80) };
        timer.Tick += (_, _) => Safe(Poll);
        timer.Start();
    }

    static Border Card(string title, params UIElement[] items) => Ui.Card(new UIElement[] { Ui.Text(title, 14) }.Concat(items).ToArray());
    static void Safe(Action a) { try { a(); } catch (Exception ex) { Program.Log(ex); } }

    void Awake(DateTime? until)
    {
        awakeUntil = until;
        SetThreadExecutionState(until == null ? 0x80000000u : 0x80000003u);
        awakeText.Text = until == null ? "Компьютер засыпает как обычно" : until == DateTime.MaxValue ? "Не спит, пока не выключите" : $"Не спит до {until:HH:mm}";
    }

    void ToggleMic() => Safe(() =>
    {
        muted = !Volume.MicMuted();
        Volume.MuteMic(muted);
        ShowMic();
    });

    void ShowMic()
    {
        mic.Content = muted ? "🔇 Микрофон ВЫКЛЮЧЕН" : "🎤 Микрофон включён";
        mic.Background = muted ? Brushes.IndianRed : new SolidColorBrush(Color.FromArgb(20, 128, 128, 128));
    }

    void Outputs() => Safe(() =>
    {
        outputs.Children.Clear();
        var current = Volume.DefaultOutput();
        foreach (var (id, name) in Volume.Outputs())
        {
            void Select() => Safe(() => { Volume.SetOutput(id); Outputs(); });
            outputs.Children.Add(id == current ? Ui.Primary("✓ " + name, Select) : Ui.Button(name, Select));
        }
    });

    void Add(string target) => Safe(() => { File.AppendAllLines(Launch, new[] { target }); DrawApps(); });

    void DrawApps() => Safe(() =>
    {
        apps.Children.Clear();
        if (!File.Exists(Launch)) return;
        foreach (var target in File.ReadAllLines(Launch))
        {
            var name = target.Contains("://") ? new Uri(target).Host : Path.GetFileNameWithoutExtension(target.TrimEnd('\\'));
            var b = Ui.Button(name, () => Safe(() => Process.Start(new ProcessStartInfo(target) { UseShellExecute = true })));
            b.ToolTip = target;
            b.MouseRightButtonUp += (_, e) => { e.Handled = true; Safe(() => { File.WriteAllLines(Launch, File.ReadAllLines(Launch).Where(l => l != target).ToArray()); DrawApps(); }); };
            apps.Children.Add(b);
        }
    });

    // Горячие клавиши и пипетка
    void Poll()
    {
        bool Down(int k) => (GetAsyncKeyState(k) & 0x8000) != 0;
        bool chord = Down(0x11) && Down(0x12);
        bool top = chord && Down('T'), m = chord && Down('M');
        if (top && !topDown)
        {
            var w = GetForegroundWindow();
            bool on = (GetWindowLong(w, -20) & 8) != 0;
            SetWindowPos(w, new IntPtr(on ? -2 : -1), 0, 0, 0, 0, 3);
            Console.Beep(on ? 600 : 1000, 80);
        }
        if (m && !micDown) ToggleMic();
        topDown = top; micDown = m;
        if (!picking || !GetCursorPos(out var p)) return;
        var dc = GetDC(IntPtr.Zero);
        uint c = GetPixel(dc, p.X, p.Y);
        ReleaseDC(IntPtr.Zero, dc);
        var color = Color.FromRgb((byte)c, (byte)(c >> 8), (byte)(c >> 16));
        swatch.Background = new SolidColorBrush(color);
        var hex = $"#{color.R:X2}{color.G:X2}{color.B:X2}";
        colorText.Text = hex + " — нажмите Ctrl";
        if (!Down(0x11)) return;
        picking = false;
        Clipboard.SetText(hex);
        colorText.Text = hex + " скопирован";
    }

    public void Tick()
    {
        if (awakeUntil != null && DateTime.Now >= awakeUntil) Awake(null);
        try { bool now = Volume.MicMuted(); if (now != muted) { muted = now; ShowMic(); } }
        catch { /* микрофона нет: не пишем это в журнал каждую секунду */ }
        Status = muted ? "🔇 микрофон" : null;
        if (powerAt == null) { powerText.Text = "Не запланировано"; return; }
        var left = powerAt.Value - DateTime.Now;
        powerText.Text = $"{power} через {(int)left.TotalMinutes}:{Math.Max(0, left.Seconds):00}";
        Status = "⏻ " + powerText.Text;
        if (left.TotalSeconds <= 60 && !warned)
        {
            warned = true;
            var w = new Window { Title = "U-Utilits", Width = 320, Height = 130, Topmost = true, WindowStartupLocation = WindowStartupLocation.CenterScreen, Background = Theme.Back };
            w.Content = Ui.Card(Ui.Text(power + " через минуту"), Ui.Row(Ui.Primary("Отменить", () => { powerAt = null; w.Close(); })));
            w.Show();
        }
        if (left > TimeSpan.Zero) return;
        powerAt = null;
        if (power == "Сон") SetSuspendState(false, false, false);
        else Process.Start("shutdown", power == "Выключение" ? "/s /t 0" : "/r /t 0");
    }
}
