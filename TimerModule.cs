using System.Diagnostics;
using System.Media;
using System.Windows;
using System.Windows.Controls;

namespace Island;

class TimerModule : IModule
{
    public string Title => "Таймеры";
    public FrameworkElement View { get; }
    public string? Status { get; private set; }

    readonly TextBlock focus = Ui.Text("Помодоро: 25 минут работы, 5 отдыха", 14);
    readonly TextBlock watchText = Ui.Text("00:00:00", 28);
    readonly Stopwatch watch = new();
    DateTime? end;
    bool rest;

    public TimerModule()
    {
        focus.HorizontalAlignment = watchText.HorizontalAlignment = HorizontalAlignment.Center;
        var view = new StackPanel();
        view.Children.Add(focus);
        view.Children.Add(Ui.Row(
            Ui.Button("Начать фокус", () => { rest = false; end = DateTime.Now.AddMinutes(25); Tick(); }),
            Ui.Button("Остановить", () => { end = null; focus.Text = "Помодоро остановлен"; Tick(); })));
        view.Children.Add(watchText);
        view.Children.Add(Ui.Row(
            Ui.Button("Старт / пауза", () => { if (watch.IsRunning) watch.Stop(); else watch.Start(); }),
            Ui.Button("Сбросить", () => { watch.Reset(); Tick(); })));
        View = view;
    }

    public void Tick()
    {
        watchText.Text = watch.Elapsed.ToString(@"hh\:mm\:ss");
        Status = watch.IsRunning ? "⏱ " + watchText.Text : null;
        if (end == null) return;
        if (DateTime.Now >= end)
        {
            rest = !rest;
            end = DateTime.Now.AddMinutes(rest ? 5 : 25);
            SystemSounds.Exclamation.Play();
        }
        var left = (end.Value - DateTime.Now).ToString(@"mm\:ss");
        focus.Text = (rest ? "Отдых " : "Фокус ") + left;
        Status = focus.Text;
    }
}
