using System.Globalization;
using System.IO;
using System.Text.Json;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Media;

namespace Island;

class CalendarModule : IModule
{
    static readonly string FilePath = Path.Combine(Store.Dir, "calendar.json");
    static readonly string RemindPath = Path.Combine(Store.Dir, "reminders.json");
    Dictionary<string, DateTime> reminders = new(); // дата → когда напомнить
    readonly Wheel hour = new(0, 23, 9), minute = new(0, 59, 0);
    static readonly CultureInfo Ru = CultureInfo.GetCultureInfo("ru-RU");

    public string Title => "Календарь";
    public FrameworkElement View { get; }
    public string? Status => null;
    public void Tick()
    {
        foreach (var (key, when) in reminders.Where(r => r.Value <= DateTime.Now).ToList())
        {
            reminders.Remove(key);
            SaveReminders();
            Toast(key, plans.GetValueOrDefault(key, "Запланированное событие"));
        }
    }

    void SaveReminders()
    {
        try { File.WriteAllText(RemindPath, JsonSerializer.Serialize(reminders)); }
        catch (Exception ex) { Program.Log(ex); }
    }

    // Уведомление в правом нижнем углу
    void Toast(string key, string text)
    {
        var w = new Window { WindowStyle = WindowStyle.None, AllowsTransparency = true, Background = Brushes.Transparent, Topmost = true, ShowInTaskbar = false, ShowActivated = false, Width = 320, SizeToContent = SizeToContent.Height };
        var body = Ui.Text(text, 15);
        body.TextWrapping = TextWrapping.Wrap;
        var card = Ui.Card(Ui.Text("🔔 Напоминание", 12, Theme.Accent), body, Ui.Row(
            Ui.Button("Через 10 минут", () => { reminders[key] = DateTime.Now.AddMinutes(10); SaveReminders(); w.Close(); }),
            Ui.Primary("Готово", w.Close)));
        card.BorderBrush = Theme.Accent; card.BorderThickness = new Thickness(2);
        w.Content = card;
        w.Loaded += (_, _) => { w.Left = SystemParameters.WorkArea.Right - w.ActualWidth - 12; w.Top = SystemParameters.WorkArea.Bottom - w.ActualHeight - 12; };
        System.Media.SystemSounds.Asterisk.Play();
        w.Show();
    }

    readonly Dictionary<string, string> plans = new();
    readonly UniformGrid grid = new() { Columns = 7 };
    readonly TextBlock month = new() { Width = 170, FontSize = 15, TextAlignment = TextAlignment.Center, Foreground = Theme.Text, VerticalAlignment = VerticalAlignment.Center }, chosen = Ui.Text("", 12, Theme.Accent);
    readonly TextBox plan = new() { Height = 50, AcceptsReturn = true, TextWrapping = TextWrapping.Wrap };
    DateTime shown = DateTime.Today, day = DateTime.Today;
    bool loading;
    readonly bool canSave = true;

    static string Key(DateTime d) => d.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture);

    public CalendarModule()
    {
        try { if (File.Exists(FilePath)) plans = JsonSerializer.Deserialize<Dictionary<string, string>>(File.ReadAllText(FilePath))!; }
        catch (Exception ex) { canSave = false; plan.IsReadOnly = true; Program.Log(ex); }

        try { if (File.Exists(RemindPath)) reminders = JsonSerializer.Deserialize<Dictionary<string, DateTime>>(File.ReadAllText(RemindPath))!; }
        catch (Exception ex) { Program.Log(ex); }

        var view = new StackPanel();
        view.Children.Add(Ui.Row(
            Ui.Button("‹", () => { shown = shown.AddMonths(-1); Draw(); }), month,
            Ui.Button("›", () => { shown = shown.AddMonths(1); Draw(); })));
        var find = new TextBox { Width = 200, ToolTip = "Например: май 2027, 10 2026 или 2030. Затем Enter" };
        find.KeyDown += (_, e) => { if (e.Key == System.Windows.Input.Key.Enter) Find(find.Text); };
        view.Children.Add(Ui.Row(
            Ui.Button("« год", () => { shown = shown.AddYears(-1); Draw(); }), find,
            Ui.Button("🔍", () => Find(find.Text)),
            Ui.Button("год »", () => { shown = shown.AddYears(1); Draw(); })));
        view.Children.Add(grid);
        view.Children.Add(chosen);
        view.Children.Add(plan);
        hour.Orientation = minute.Orientation = Orientation.Horizontal;
        hour.Width = minute.Width = double.NaN;
        view.Children.Add(Ui.Row(hour, minute));
        view.Children.Add(Ui.Row(
            Ui.Primary("🔔 Напомнить", () =>
            {
                var when = day.Date + new TimeSpan(hour.Value, minute.Value, 0);
                if (when <= DateTime.Now) { chosen.Text = "Это время уже прошло"; return; }
                reminders[Key(day)] = when; SaveReminders();
                chosen.Text = $"Напомню {when:dd.MM в HH:mm}";
            }),
            Ui.Button("Отменить", () => { reminders.Remove(Key(day)); SaveReminders(); Select(day); })));
        View = view;
        plan.TextChanged += (_, _) => { if (!loading) Save(); };
        plan.LostFocus += (_, _) => Draw();
        view.IsVisibleChanged += (_, _) => { if (view.IsVisible) Select(day); };
        Select(day);
    }

    // Дата в названии или первой строке заметки: "10 января" или "10 января 2024"
    static Dictionary<string, string> NoteDates()
    {
        var found = new Dictionary<string, string>();
        var dir = Path.Combine(Store.Dir, "notes");
        if (!Directory.Exists(dir)) return found;
        var months = Ru.DateTimeFormat.MonthGenitiveNames.Take(12).ToArray();
        foreach (var file in Directory.GetFiles(dir, "*.txt"))
        {
            try
            {
                var note = Path.GetFileNameWithoutExtension(file);
                var head = note + "\n" + File.ReadLines(file).FirstOrDefault();
                var m = System.Text.RegularExpressions.Regex.Match(head.ToLower(Ru), @"\b(\d{1,2})\s+(" + string.Join("|", months.Select(x => x.ToLower(Ru))) + @")(\s+(\d{4}))?");
                if (!m.Success) continue;
                int d = int.Parse(m.Groups[1].Value), mon = Array.FindIndex(months, x => x.ToLower(Ru) == m.Groups[2].Value) + 1;
                var created = File.GetCreationTime(file).Date;
                int y = m.Groups[4].Success ? int.Parse(m.Groups[4].Value) : created.Year;
                if (!m.Groups[4].Success && new DateTime(y, mon, 1).AddDays(d - 1) < created) y++;
                if (y is < 1 or > 9999 || d < 1 || d > DateTime.DaysInMonth(y, mon)) continue;
                var key = Key(new DateTime(y, mon, d));
                found[key] = (found.TryGetValue(key, out var old) ? old + "\n" : "") + "📝 " + note;
            }
            catch (Exception ex) { Program.Log(ex); }
        }
        return found;
    }

    void Find(string text)
    {
        int y = shown.Year, m = shown.Month;
        foreach (var word in text.ToLower(Ru).Split(new[] { ' ', '.', '/' }, StringSplitOptions.RemoveEmptyEntries))
        {
            if (int.TryParse(word, out var n)) { if (n is >= 1 and <= 12) m = n; else if (n is >= 1900 and <= 2200) y = n; }
            else
            {
                var i = Array.FindIndex(Ru.DateTimeFormat.MonthNames, name => name != "" && name.ToLower(Ru).StartsWith(word));
                if (i >= 0) m = i + 1;
            }
        }
        shown = new DateTime(y, m, 1);
        Draw();
    }

    void Select(DateTime d)
    {
        day = d; loading = true;
        plan.Text = plans.GetValueOrDefault(Key(d), "");
        loading = false;
        chosen.Text = "Планы на " + d.ToString("d MMMM, dddd", Ru) + (NoteDates().TryGetValue(Key(d), out var linked) ? "  " + linked : "");
        Draw();
    }

    void Save()
    {
        if (!canSave) return;
        if (string.IsNullOrWhiteSpace(plan.Text)) plans.Remove(Key(day)); else plans[Key(day)] = plan.Text;
        try { File.WriteAllText(FilePath, JsonSerializer.Serialize(plans)); }
        catch (Exception ex) { Program.Log(ex); }
    }

    void Draw()
    {
        month.Text = shown.ToString("MMMM yyyy", Ru);
        grid.Children.Clear();
        var notes = NoteDates();
        var first = new DateTime(shown.Year, shown.Month, 1);
        for (int i = 0; i < ((int)first.DayOfWeek + 6) % 7; i++) grid.Children.Add(new Border());
        for (int i = 0; i < DateTime.DaysInMonth(shown.Year, shown.Month); i++)
        {
            var d = first.AddDays(i);
            var b = Ui.Button(d.Day.ToString(), () => Select(d));
            b.Margin = new Thickness(1);
            var text = string.Join("\n", new[] { plans.GetValueOrDefault(Key(d)), notes.GetValueOrDefault(Key(d)) }.Where(s => s != null));
            var has = text != "";
            if (has) { b.Foreground = Theme.Accent; b.FontWeight = FontWeights.Bold; }
            if (d == DateTime.Today) b.Background = new SolidColorBrush(Color.FromArgb(70, 128, 128, 128));
            b.ToolTip = has ? text : "Ничего не запланировано";
            ToolTipService.SetInitialShowDelay(b, 100);
            grid.Children.Add(b);
        }
    }
}
