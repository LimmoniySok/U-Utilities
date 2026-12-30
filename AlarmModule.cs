using System.Globalization;
using System.IO;
using System.Media;
using System.Text.Json;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;

namespace Island;

class Alarm
{
    public TimeSpan Time { get; set; }
    public string Label { get; set; } = "";
    public List<DayOfWeek> Days { get; set; } = new(); // пусто = один раз
    public bool Enabled { get; set; } = true;
    public DateTime Next { get; set; }

    public void Schedule()
    {
        var t = DateTime.Today + Time;
        while (t <= DateTime.Now || (Days.Count > 0 && !Days.Contains(t.DayOfWeek))) t = t.AddDays(1);
        Next = t;
    }
}

class AlarmModule : IModule
{
    static readonly string Dir = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData), "U-Utilits");
    static readonly string FilePath = Path.Combine(Dir, "alarms.json");

    public string Title => "Будильник";
    public FrameworkElement View { get; }
    public string? Status { get; private set; }

    readonly List<Alarm> alarms = Load();
    readonly StackPanel list = new();
    readonly TextBox time = new() { Text = "07:30", Width = 60, Margin = new Thickness(3), MaxLength = 5 };
    readonly TextBox label = new() { Width = 200, Margin = new Thickness(3), ToolTip = "Название" };
    readonly List<CheckBox> days = new();

    public AlarmModule()
    {
        var week = Ui.Row();
        string[] names = { "Пн", "Вт", "Ср", "Чт", "Пт", "Сб", "Вс" };
        for (int i = 0; i < 7; i++)
        {
            var box = new CheckBox { Content = names[i], Tag = (DayOfWeek)((i + 1) % 7), Foreground = Brushes.White, Margin = new Thickness(4) };
            days.Add(box);
            week.Children.Add(box);
        }
        var view = new StackPanel();
        view.Children.Add(Ui.Row(time, label, Ui.Button("Добавить", AddFromInput)));
        view.Children.Add(week);
        view.Children.Add(Ui.Row(
            Ui.Button("Через 5 мин", () => In(5, "Таймер")),
            Ui.Button("Через 15 мин", () => In(15, "Таймер")),
            Ui.Button("Через 30 мин", () => In(30, "Таймер"))));
        view.Children.Add(new ScrollViewer { Content = list, MaxHeight = 180, VerticalScrollBarVisibility = ScrollBarVisibility.Auto });
        View = view;
        Draw();
    }

    void AddFromInput()
    {
        if (!TimeSpan.TryParseExact(time.Text.Trim(), @"h\:mm", CultureInfo.InvariantCulture, out var t))
        {
            MessageBox.Show("Введите время в формате ЧЧ:ММ, например 07:30");
            return;
        }
        var a = new Alarm { Time = t, Label = label.Text, Days = days.Where(d => d.IsChecked == true).Select(d => (DayOfWeek)d.Tag).ToList() };
        a.Schedule();
        Add(a);
    }

    void In(int minutes, string name)
    {
        var t = DateTime.Now.AddMinutes(minutes);
        Add(new Alarm { Time = t.TimeOfDay, Next = t, Label = name });
    }

    void Add(Alarm a) { alarms.Add(a); Save(); Draw(); }

    void Draw()
    {
        list.Children.Clear();
        foreach (var a in alarms)
        {
            var repeat = a.Days.Count == 0 ? "один раз" : string.Join(" ", a.Days.Select(d => CultureInfo.GetCultureInfo("ru-RU").DateTimeFormat.GetShortestDayName(d)));
            var on = new CheckBox
            {
                IsChecked = a.Enabled, Width = 290, VerticalAlignment = VerticalAlignment.Center, Foreground = Brushes.White,
                Content = Ui.Text($"{a.Time:hh\\:mm}  {a.Label}  ({repeat})")
            };
            on.Click += (_, _) => { a.Enabled = on.IsChecked == true; if (a.Enabled) a.Schedule(); Save(); };
            list.Children.Add(Ui.Row(on, Ui.Button("✕", () => { alarms.Remove(a); Save(); Draw(); })));
        }
        if (alarms.Count == 0) list.Children.Add(Ui.Text("Будильников пока нет. Добавьте первый выше.", 12, Brushes.Gray));
    }

    public void Tick()
    {
        var due = alarms.Where(a => a.Enabled && a.Next <= DateTime.Now).ToList();
        foreach (var a in due)
        {
            if (a.Days.Count == 0) a.Enabled = false; else a.Schedule();
            Ring(a);
        }
        if (due.Count > 0) { Save(); Draw(); }
        var next = alarms.Where(a => a.Enabled).OrderBy(a => a.Next).FirstOrDefault();
        Status = next != null && next.Next - DateTime.Now < TimeSpan.FromHours(12) ? $"⏰ {next.Next:HH:mm}" : null;
    }

    void Ring(Alarm a)
    {
        var sound = new SoundPlayer(Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.Windows), @"Media\Alarm01.wav"));
        try { sound.PlayLooping(); } catch { SystemSounds.Exclamation.Play(); }

        var w = new Window
        {
            Title = "Будильник", Width = 340, Height = 170, Topmost = true,
            WindowStartupLocation = WindowStartupLocation.CenterScreen,
            Background = new SolidColorBrush(Color.FromRgb(8, 8, 10))
        };
        var p = new StackPanel { VerticalAlignment = VerticalAlignment.Center };
        var head = Ui.Text($"{DateTime.Now:HH:mm}  {a.Label}", 24);
        head.HorizontalAlignment = HorizontalAlignment.Center;
        p.Children.Add(head);
        p.Children.Add(Ui.Row(
            Ui.Button("Отложить на 5 мин", () => { In(5, a.Label); w.Close(); }),
            Ui.Button("Выключить", w.Close)));
        w.Content = p;
        w.Closed += (_, _) => { sound.Stop(); sound.Dispose(); };
        w.Show();
        w.Activate();
    }

    static List<Alarm> Load()
    {
        try { return JsonSerializer.Deserialize<List<Alarm>>(File.ReadAllText(FilePath)) ?? new(); }
        catch { return new(); }
    }

    void Save()
    {
        Directory.CreateDirectory(Dir);
        File.WriteAllText(FilePath, JsonSerializer.Serialize(alarms));
    }
}
