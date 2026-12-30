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
    static readonly string FilePath = Path.Combine(Path.GetDirectoryName(Program.LogPath)!, "calendar.json");
    static readonly CultureInfo Ru = CultureInfo.GetCultureInfo("ru-RU");

    public string Title => "Календарь";
    public FrameworkElement View { get; }
    public string? Status => null;
    public void Tick() { }

    readonly Dictionary<string, string> plans = new();
    readonly UniformGrid grid = new() { Columns = 7 };
    readonly TextBlock month = Ui.Text("", 15), chosen = Ui.Text("", 12, Theme.Accent);
    readonly TextBox plan = new() { Height = 50, AcceptsReturn = true, TextWrapping = TextWrapping.Wrap };
    DateTime shown = DateTime.Today, day = DateTime.Today;
    bool loading;
    readonly bool canSave = true;

    static string Key(DateTime d) => d.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture);

    public CalendarModule()
    {
        try { if (File.Exists(FilePath)) plans = JsonSerializer.Deserialize<Dictionary<string, string>>(File.ReadAllText(FilePath))!; }
        catch (Exception ex) { canSave = false; plan.IsReadOnly = true; Program.Log(ex); }

        var view = new StackPanel();
        view.Children.Add(Ui.Row(
            Ui.Button("‹", () => { shown = shown.AddMonths(-1); Draw(); }), month,
            Ui.Button("›", () => { shown = shown.AddMonths(1); Draw(); })));
        view.Children.Add(grid);
        view.Children.Add(chosen);
        view.Children.Add(plan);
        View = view;
        plan.TextChanged += (_, _) => { if (!loading) Save(); };
        plan.LostFocus += (_, _) => Draw();
        Select(day);
    }

    void Select(DateTime d)
    {
        day = d; loading = true;
        plan.Text = plans.GetValueOrDefault(Key(d), "");
        loading = false;
        chosen.Text = "Планы на " + d.ToString("d MMMM, dddd", Ru);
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
        var first = new DateTime(shown.Year, shown.Month, 1);
        for (int i = 0; i < ((int)first.DayOfWeek + 6) % 7; i++) grid.Children.Add(new Border());
        for (int i = 0; i < DateTime.DaysInMonth(shown.Year, shown.Month); i++)
        {
            var d = first.AddDays(i);
            var b = Ui.Button(d.Day.ToString(), () => Select(d));
            b.Margin = new Thickness(1);
            var has = plans.TryGetValue(Key(d), out var text);
            if (has) { b.Foreground = Theme.Accent; b.FontWeight = FontWeights.Bold; }
            if (d == DateTime.Today) b.Background = Brushes.DimGray;
            b.ToolTip = has ? text : "Ничего не запланировано";
            ToolTipService.SetInitialShowDelay(b, 100);
            grid.Children.Add(b);
        }
    }
}
