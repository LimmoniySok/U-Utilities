using System.Diagnostics;
using System.Globalization;
using System.IO;
using System.Runtime.InteropServices;
using System.Text.Json;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Threading;

namespace Island;

class Clicker
{
    public List<int> Action { get; set; } = new() { 1 };
    public List<int> Hotkey { get; set; } = new() { 0x75 }; // F6
    public string Programs { get; set; } = ""; // пусто = весь компьютер
    public double Value { get; set; } = 1;
    public bool PerSecond { get; set; } = true;
    internal bool Running, WasDown;
    internal DateTime Next;
}

class ClickerModule : IModule
{
    [DllImport("user32.dll")] static extern short GetAsyncKeyState(int key);
    [DllImport("user32.dll")] static extern void keybd_event(byte vk, byte scan, uint flags, UIntPtr extra);
    [DllImport("user32.dll")] static extern void mouse_event(uint flags, int dx, int dy, int data, UIntPtr extra);
    [DllImport("user32.dll")] static extern uint MapVirtualKey(uint code, uint type);
    [DllImport("user32.dll")] static extern IntPtr GetForegroundWindow();
    [DllImport("user32.dll")] static extern uint GetWindowThreadProcessId(IntPtr window, out int pid);

    static string FilePath => Path.Combine(Store.Dir, "clicker.json");
    public string Title => "Кликер";
    public FrameworkElement View { get; }
    public string? Status => items.Any(c => c.Running) ? "🖱 Кликер (Ctrl+Alt+Q — стоп)" : null;
    public void Tick() { }

    List<Clicker> items = new() { new() };
    readonly StackPanel list = new();
    Action<List<int>>? capture;
    readonly HashSet<int> captured = new();
    bool armed;

    public ClickerModule()
    {
        try { if (File.Exists(FilePath)) items = JsonSerializer.Deserialize<List<Clicker>>(File.ReadAllText(FilePath))!; }
        catch (Exception ex) { Program.Log(ex); }
        var view = new StackPanel();
        view.Children.Add(new ScrollViewer { Content = list, MaxHeight = 470, VerticalScrollBarVisibility = ScrollBarVisibility.Auto });
        view.Children.Add(Ui.Row(Ui.Primary("+ Ещё кликер (копия последнего)", () => Copy(items.LastOrDefault()))));
        View = view;
        Draw();
        var timer = new DispatcherTimer(DispatcherPriority.Input) { Interval = TimeSpan.FromMilliseconds(15) };
        timer.Tick += (_, _) => Poll();
        timer.Start();
    }

    void Copy(Clicker? c)
    {
        items.Add(c == null ? new() : new() { Action = new(c.Action), Hotkey = new(c.Hotkey), Programs = c.Programs, Value = c.Value, PerSecond = c.PerSecond });
        Changed();
    }

    void Changed()
    {
        try { File.WriteAllText(FilePath, JsonSerializer.Serialize(items)); }
        catch (Exception ex) { Program.Log(ex); }
        Draw();
    }

    static string Name(List<int> keys) => string.Join(" + ", keys.Select(k => k switch
    {
        1 => "ЛКМ", 2 => "ПКМ", 4 => "Колесо", 5 => "Мышь 4", 6 => "Мышь 5",
        _ => KeyInterop.KeyFromVirtualKey(k).ToString()
    }));

    Button Capture(string what, List<int> keys, Action<List<int>> set)
    {
        Button b = null!;
        b = Ui.Button($"{what}: {Name(keys)}", () =>
        {
            b.Content = "Нажмите клавиши… (Esc — отмена)";
            captured.Clear(); armed = false;
            capture = k => { set(k); Changed(); };
        });
        return b;
    }

    void Draw()
    {
        list.Children.Clear();
        foreach (var c in items)
        {
            var programs = new TextBox { Text = c.Programs, Width = 210, ToolTip = "Имена программ через запятую. Пусто — везде" };
            programs.LostFocus += (_, _) => { if (programs.Text != c.Programs) { c.Programs = programs.Text; Changed(); } };
            var pick = Ui.Button("+ Программа", () => { });
            pick.Click += (_, _) =>
            {
                var menu = new ContextMenu();
                foreach (var p in Process.GetProcesses().Where(p => p.MainWindowHandle != IntPtr.Zero).Select(p => p.ProcessName).Distinct().Order())
                {
                    var item = new MenuItem { Header = p };
                    item.Click += (_, _) => { c.Programs = c.Programs == "" ? p : c.Programs + ", " + p; Changed(); };
                    menu.Items.Add(item);
                }
                menu.IsOpen = true;
            };
            var value = new TextBox { Text = c.Value.ToString(), Width = 55 };
            value.LostFocus += (_, _) =>
            {
                if (double.TryParse(value.Text.Replace(',', '.'), NumberStyles.Float, CultureInfo.InvariantCulture, out var v) && v > 0 && v != c.Value) { c.Value = v; Changed(); }
                else value.Text = c.Value.ToString();
            };
            var toggle = c.Running ? Ui.Button("■ Стоп", () => { c.Running = false; Draw(); }) : Ui.Primary("▶ Старт через 3 с", () => Start(c, 3));
            list.Children.Add(Ui.Card(
                Capture("Нажимать", c.Action, k => { c.Running = false; c.Action = k; }),
                Capture("Вкл/выкл", c.Hotkey, k => { c.Running = false; c.Hotkey = k; }),
                Ui.Row(programs, pick),
                Ui.Row(value, Ui.Button(c.PerSecond ? "раз в секунду" : "секунд между нажатиями", () => { c.PerSecond = !c.PerSecond; Changed(); })),
                Ui.Row(toggle, Ui.Button("Копия", () => Copy(c)), Ui.Button("✕", () => { c.Running = false; items.Remove(c); Changed(); }))));
        }
    }

    void Start(Clicker c, double delay)
    {
        if (c.Action.Intersect(c.Hotkey).Any()) { MessageBox.Show("Клавиша включения не должна совпадать с нажимаемой.", "U-Utilits"); return; }
        c.Running = true;
        c.Next = DateTime.Now.AddSeconds(delay);
        Draw();
    }

    void Poll()
    {
        bool Down(int k) => (GetAsyncKeyState(k) & 0x8000) != 0;
        if (capture != null)
        {
            var now = Enumerable.Range(1, 254).Where(k => k is not (0x10 or 0x11 or 0x12) && Down(k)).ToList();
            if (!armed) armed = now.Count == 0;
            else if (now.Contains(0x1B)) { capture = null; Draw(); }
            else if (now.Count > 0) captured.UnionWith(now);
            else if (captured.Count > 0) { var done = capture; capture = null; done(captured.ToList()); }
            return;
        }
        if (Down(0x11) && Down(0x12) && Down(0x51) && items.Any(c => c.Running)) { items.ForEach(c => c.Running = false); Draw(); return; }

        GetWindowThreadProcessId(GetForegroundWindow(), out int pid);
        foreach (var c in items.ToList())
        {
            bool down = c.Hotkey.Count > 0 && c.Hotkey.All(Down);
            if (down && !c.WasDown) { if (c.Running) { c.Running = false; Draw(); } else Start(c, 0.3); }
            c.WasDown = down;
            if (!c.Running || DateTime.Now < c.Next || pid == Environment.ProcessId) continue;
            c.Next = DateTime.Now.AddSeconds(Math.Max(0.03, c.PerSecond ? 1 / c.Value : c.Value));
            if (c.Programs.Trim() != "")
            {
                string active;
                try { using var p = Process.GetProcessById(pid); active = p.ProcessName; }
                catch { continue; }
                if (!c.Programs.Split(',').Any(n => n.Trim().Replace(".exe", "").Equals(active, StringComparison.OrdinalIgnoreCase))) continue;
            }
            foreach (var k in c.Action) Send(k, false);
            foreach (var k in Enumerable.Reverse(c.Action)) Send(k, true);
        }
    }

    static void Send(int k, bool up)
    {
        if (k is 1 or 2 or 4) mouse_event((uint)((k == 1 ? 2 : k == 2 ? 8 : 0x20) << (up ? 1 : 0)), 0, 0, 0, UIntPtr.Zero);
        else if (k is 5 or 6) mouse_event(up ? 0x100u : 0x80u, 0, 0, k - 4, UIntPtr.Zero);
        else
        {
            uint flags = (up ? 2u : 0) | (k is >= 0x21 and <= 0x2E or 0x5B or 0x5C or 0xA3 or 0xA5 ? 1u : 0);
            keybd_event((byte)k, (byte)MapVirtualKey((uint)k, 0), flags, UIntPtr.Zero);
        }
    }
}
