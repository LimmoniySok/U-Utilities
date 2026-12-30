using System.Diagnostics;
using System.Media;
using System.Windows;
using System.Windows.Controls;

namespace Island;

class TimerModule : IModule
{
    public string Title => "Таймер";
    public FrameworkElement View { get; }
    public string? Status { get; private set; }

    readonly Ring ring = new();
    readonly Wheel minutes = new(1, 180, 10);
    readonly TextBlock watchText = Ui.Text("00:00:00", 18);
    readonly Stopwatch watch = new();
    DateTime? end;
    TimeSpan total, left;

    public TimerModule()
    {
        var view = new StackPanel();
        view.Children.Add(Ui.Card(Ui.Row(minutes, ring)));
        view.Children.Add(Ui.Row(
            Ui.Primary("Старт", () => Start(minutes.Value)),
            Ui.Button("Пауза / дальше", () =>
            {
                if (end != null) { left = end.Value - DateTime.Now; end = null; }
                else if (left > TimeSpan.Zero) end = DateTime.Now + left;
            }),
            Ui.Button("Сброс", () => { end = null; left = TimeSpan.Zero; Tick(); }),
            Ui.Button("Фокус 25", () => Start(25))));
        view.Children.Add(Ui.Row(watchText,
            Ui.Button("Секундомер ▶ ⏸", () => { if (watch.IsRunning) watch.Stop(); else watch.Start(); }),
            Ui.Button("↺", () => { watch.Reset(); Tick(); })));
        View = view;
    }

    void Start(int m) { total = left = TimeSpan.FromMinutes(m); end = DateTime.Now + total; Tick(); }

    public void Tick()
    {
        watchText.Text = watch.Elapsed.ToString(@"hh\:mm\:ss");
        if (end != null)
        {
            left = end.Value - DateTime.Now;
            if (left <= TimeSpan.Zero) { end = null; left = TimeSpan.Zero; SystemSounds.Exclamation.Play(); }
        }
        ring.Label.Text = $"{(int)left.TotalMinutes:00}:{left.Seconds:00}";
        ring.Set(total > TimeSpan.Zero ? left / total : 0);
        Status = end != null ? "⏳ " + ring.Label.Text : watch.IsRunning ? "⏱ " + watchText.Text : null;
    }
}
