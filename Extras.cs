using System.IO;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Media.Animation;
using Ellipse = System.Windows.Shapes.Ellipse;

namespace Island;

static class Theme
{
    static readonly string FilePath = Path.Combine(Path.GetDirectoryName(Program.LogPath)!, "theme.txt");
    public static readonly SolidColorBrush Accent = new(Colors.DeepSkyBlue);
    public static readonly SolidColorBrush Back = new(Color.FromRgb(8, 8, 10));
    static string accent = "#00BFFF", back = "#08080A";

    static Color Parse(string s) => (Color)ColorConverter.ConvertFromString(s);

    public static void Load()
    {
        try { var p = File.ReadAllText(FilePath).Split('|'); Apply(p[0], p[1]); }
        catch { Apply(accent, back); }
    }

    public static void Apply(string? a = null, string? b = null)
    {
        accent = a ?? accent; back = b ?? back;
        Back.Color = Parse(back);
        Accent.BeginAnimation(SolidColorBrush.ColorProperty, null);
        if (accent == "rainbow")
        {
            var anim = new ColorAnimationUsingKeyFrames { Duration = TimeSpan.FromSeconds(12), RepeatBehavior = RepeatBehavior.Forever };
            string[] c = { "#FF4D6D", "#FFB703", "#52E07C", "#00BFFF", "#B56BFF", "#FF4D6D" };
            for (int i = 0; i < c.Length; i++)
                anim.KeyFrames.Add(new LinearColorKeyFrame(Parse(c[i]), KeyTime.FromPercent(i / 5.0)));
            Timeline.SetDesiredFrameRate(anim, 15);
            Accent.BeginAnimation(SolidColorBrush.ColorProperty, anim);
        }
        else Accent.Color = Parse(accent);
        try { Directory.CreateDirectory(Path.GetDirectoryName(FilePath)!); File.WriteAllText(FilePath, accent + "|" + back); }
        catch (Exception ex) { Program.Log(ex); }
    }
}

class SettingsModule : IModule
{
    public string Title => "⚙";
    public FrameworkElement View { get; }
    public string? Status => null;
    public void Tick() { }

    public SettingsModule()
    {
        var colors = new WrapPanel { HorizontalAlignment = HorizontalAlignment.Center };
        foreach (var c in new[] { "#00BFFF", "#52E07C", "#FFB703", "#FF4D6D", "#B56BFF", "#FF7A2F", "#FFFFFF" })
        {
            var b = Ui.Button("⬤", () => Theme.Apply(a: c));
            b.Foreground = (Brush)new BrushConverter().ConvertFromString(c)!;
            colors.Children.Add(b);
        }
        colors.Children.Add(Ui.Button("Перелив", () => Theme.Apply(a: "rainbow")));
        var view = new StackPanel();
        view.Children.Add(Ui.Text("Цвет акцента"));
        view.Children.Add(colors);
        view.Children.Add(Ui.Text("Фон островка"));
        view.Children.Add(Ui.Row(
            Ui.Button("Чёрный", () => Theme.Apply(b: "#08080A")),
            Ui.Button("Синий", () => Theme.Apply(b: "#0D1B2E")),
            Ui.Button("Фиолетовый", () => Theme.Apply(b: "#1E1030")),
            Ui.Button("Зелёный", () => Theme.Apply(b: "#0C2018"))));
        View = view;
    }
}

// Колесо выбора числа: крутите мышью или жмите стрелки
class Wheel : StackPanel
{
    readonly int min, count;
    readonly TextBlock before = Ui.Text("", 14, Brushes.Gray), now = Ui.Text("", 30, Theme.Accent), after = Ui.Text("", 14, Brushes.Gray);
    public int Value { get; private set; }

    public Wheel(int min, int max, int start)
    {
        this.min = min; count = max - min + 1; Value = start;
        Width = 70; Background = Brushes.Transparent; Margin = new Thickness(6, 0, 6, 0);
        foreach (UIElement e in new UIElement[] { Ui.Button("▲", () => Move(-1)), before, now, after, Ui.Button("▼", () => Move(1)) })
            Children.Add(e);
        before.HorizontalAlignment = now.HorizontalAlignment = after.HorizontalAlignment = HorizontalAlignment.Center;
        MouseWheel += (_, e) => { Move(e.Delta > 0 ? -1 : 1); e.Handled = true; };
        Move(0);
    }

    string At(int shift) => (min + (Value - min + shift + count) % count).ToString("00");

    void Move(int step)
    {
        Value = int.Parse(At(step));
        before.Text = At(-1); now.Text = At(0); after.Text = At(1);
    }
}

// Кольцо прогресса для таймера
class Ring : Grid
{
    readonly Ellipse arc = new() { Stroke = Theme.Accent, StrokeThickness = 8, RenderTransformOrigin = new Point(0.5, 0.5), RenderTransform = new RotateTransform(-90) };
    public readonly TextBlock Label = Ui.Text("00:00", 26);

    public Ring()
    {
        Width = Height = 130;
        Children.Add(new Ellipse { Stroke = new SolidColorBrush(Color.FromArgb(40, 255, 255, 255)), StrokeThickness = 8 });
        Children.Add(arc);
        Label.HorizontalAlignment = HorizontalAlignment.Center;
        Children.Add(Label);
        Set(0);
    }

    public void Set(double part)
    {
        arc.Visibility = part > 0 ? Visibility.Visible : Visibility.Hidden;
        arc.StrokeDashArray = new DoubleCollection { Math.PI * 122 / 8 * part, 100 };
    }
}
