using System.Diagnostics;
using System.Windows;
using System.Windows.Controls;

namespace Island;

class TimerModule : IModule
{
    public string Title => "Таймер";
    public FrameworkElement View { get; }
    public string? Status { get; private set; }

    readonly Ring ring = new();
    readonly Wheel hours = new(0, 23, 0), minutes = new(0, 59, 10), seconds = new(0, 59, 0);
    readonly TextBox work = new() { Text = "25", Width = 45 }, rest = new() { Text = "5", Width = 45 };
    readonly TextBlock watchText = Ui.Text("00:00:00", 18);
    readonly Stopwatch watch = new();
    DateTime? end;
    TimeSpan total, left;
    bool focus, resting;

    public TimerModule()
    {
        var view = new StackPanel();
        view.Children.Add(Ui.Card(Ui.Row(hours, minutes, seconds), Ui.Text("часы · минуты · секунды", 11), ring));
        view.Children.Add(Ui.Row(
            Ui.Primary("Старт", () => { focus = false; Start(new TimeSpan(hours.Value, minutes.Value, seconds.Value)); }),
            Ui.Button("Пауза / дальше", () =>
            {
                if (end != null) { left = end.Value - DateTime.Now; end = null; }
                else if (left > TimeSpan.Zero) end = DateTime.Now + left;
            }),
            Ui.Button("Сброс", () => { end = null; left = TimeSpan.Zero; focus = false; Tick(); })));
        view.Children.Add(Ui.Card(Ui.Row(Ui.Text("Работа "), work, Ui.Text("  отдых "), rest,
            Ui.Primary("Фокус", () => { focus = true; resting = false; Start(Minutes(work, 25)); }))));
        view.Children.Add(Ui.Row(watchText,
            Ui.Button("Секундомер ▶ ⏸", () => { if (watch.IsRunning) watch.Stop(); else watch.Start(); }),
            Ui.Button("↺", () => { watch.Reset(); Tick(); })));
        View = view;
    }

    static TimeSpan Minutes(TextBox box, int fallback) =>
        TimeSpan.FromMinutes(int.TryParse(box.Text, out var m) && m is > 0 and <= 600 ? m : fallback);

    void Start(TimeSpan time)
    {
        if (time <= TimeSpan.Zero) return;
        total = left = time; end = DateTime.Now + time; Tick();
    }

    // Короткая надпись по центру экрана и "пик"
    static void Expired(string message)
    {
        Task.Run(() => Console.Beep(1200, 250));
        var w = new Window
        {
            WindowStyle = WindowStyle.None, AllowsTransparency = true, Background = System.Windows.Media.Brushes.Transparent,
            Topmost = true, ShowInTaskbar = false, ShowActivated = false, IsHitTestVisible = false,
            SizeToContent = SizeToContent.WidthAndHeight, WindowStartupLocation = WindowStartupLocation.CenterScreen,
            Content = new Border { Background = Theme.Back, BorderBrush = Theme.Accent, BorderThickness = new Thickness(3), CornerRadius = new CornerRadius(24), Padding = new Thickness(34, 18, 34, 18), Child = Ui.Text(message, 34) }
        };
        var fade = new System.Windows.Media.Animation.DoubleAnimation(1, 0, TimeSpan.FromSeconds(0.5)) { EasingFunction = new System.Windows.Media.Animation.QuadraticEase() };
        fade.Completed += (_, _) => w.Close();
        w.Show();
        w.BeginAnimation(UIElement.OpacityProperty, fade);
    }

    public void Tick()
    {
        watchText.Text = watch.Elapsed.ToString(@"hh\:mm\:ss");
        if (end != null)
        {
            left = end.Value - DateTime.Now;
            if (left <= TimeSpan.Zero)
            {
                end = null; left = TimeSpan.Zero;
                Expired(!focus ? "⏳ Таймер истёк" : resting ? "💪 За работу" : "☕ Отдых");
                if (focus) { resting = !resting; Start(resting ? Minutes(rest, 5) : Minutes(work, 25)); return; }
            }
        }
        ring.Label.Text = left.ToString(left.TotalHours >= 1 ? @"h\:mm\:ss" : @"mm\:ss");
        ring.Set(total > TimeSpan.Zero ? left / total : 0);
        Status = end != null ? "⏳ " + ring.Label.Text : watch.IsRunning ? "⏱ " + watchText.Text : null;
    }
}
