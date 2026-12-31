using System.Globalization;
using System.IO;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Media.Animation;
using Ellipse = System.Windows.Shapes.Ellipse;
using Rectangle = System.Windows.Shapes.Rectangle;

namespace Island;

static class Theme
{
    static string FilePath => Path.Combine(Store.Dir, "theme11.txt");
    public static readonly SolidColorBrush Accent = new(), Back = new(), Card = new(), Text = new();
    public static readonly LinearGradientBrush Edge = new() { StartPoint = new(0, 0), EndPoint = new(1, 1) };
    public static bool Rainbow;
    public static double X = double.NaN, Y = 0;

    static Color Parse(string s) => (Color)ColorConverter.ConvertFromString(s);

    public static void Load()
    {
        Accent.Color = Parse("#005FB8"); Back.Color = Parse("#EEF1F6"); Card.Color = Parse("#FBFCFE");
        try
        {
            var p = File.ReadAllText(FilePath).Split('|');
            Accent.Color = Parse(p[0]); Back.Color = Parse(p[1]); Card.Color = Parse(p[2]); Rainbow = p[3] == "True";
            X = double.Parse(p[4], CultureInfo.InvariantCulture); Y = double.Parse(p[5], CultureInfo.InvariantCulture);
        }
        catch { }
        Apply();
    }

    public static void Save()
    {
        try { File.WriteAllText(FilePath, string.Join("|", Accent.Color, Back.Color, Card.Color, Rainbow, X.ToString(CultureInfo.InvariantCulture), Y.ToString(CultureInfo.InvariantCulture))); }
        catch (Exception ex) { Program.Log(ex); }
    }

    public static void Apply()
    {
        // цвет текста подбирается под фон
        var bg = Back.Color;
        Text.Color = bg.R * 0.3 + bg.G * 0.6 + bg.B * 0.1 > 140 ? Color.FromRgb(27, 27, 27) : Colors.White;
        Edge.GradientStops.Clear();
        Edge.RelativeTransform = Transform.Identity;
        string[] c = { "#FF0055", "#FFD000", "#00FF85", "#00C8FF", "#B400FF", "#FF0055" };
        for (int i = 0; i < c.Length; i++)
            Edge.GradientStops.Add(new GradientStop(Rainbow ? Parse(c[i]) : Color.FromArgb(90, 128, 128, 128), i / 5.0));
        if (!Rainbow) return;
        var turn = new RotateTransform(0, 0.5, 0.5);
        var spin = new DoubleAnimation(0, 360, TimeSpan.FromSeconds(4)) { RepeatBehavior = RepeatBehavior.Forever };
        Timeline.SetDesiredFrameRate(spin, 20);
        turn.BeginAnimation(RotateTransform.AngleProperty, spin);
        Edge.RelativeTransform = turn;
    }
}

// Квадрат выбора цвета: сверху оттенок, ниже насыщенность и яркость
class Picker : StackPanel
{
    double hue;
    public Picker(Action<Color> picked)
    {
        var hues = new LinearGradientBrush { EndPoint = new(1, 0) };
        for (int i = 0; i <= 6; i++) hues.GradientStops.Add(new GradientStop(Hsv(i * 60, 1, 1), i / 6.0));
        var bar = new Rectangle { Width = 260, Height = 18, Fill = hues, RadiusX = 8, RadiusY = 8, Margin = new Thickness(6) };
        var square = new Grid { Width = 260, Height = 120, Background = Brushes.Transparent };
        var baseColor = new Rectangle { Fill = new SolidColorBrush(Hsv(0, 1, 1)) };
        square.Children.Add(baseColor);
        square.Children.Add(new Rectangle { Fill = new LinearGradientBrush(Colors.White, Color.FromArgb(0, 255, 255, 255), 0) });
        square.Children.Add(new Rectangle { Fill = new LinearGradientBrush(Color.FromArgb(0, 0, 0, 0), Colors.Black, 90) });
        var dot = new Ellipse { Width = 14, Height = 14, Stroke = Brushes.White, StrokeThickness = 3 };
        var layer = new Canvas { IsHitTestVisible = false };
        layer.Children.Add(dot);
        square.Children.Add(layer);
        Point at = new(200, 20);
        void Move(Point p)
        {
            at = new Point(Math.Clamp(p.X, 0, 260), Math.Clamp(p.Y, 0, 120));
            Canvas.SetLeft(dot, at.X - 7); Canvas.SetTop(dot, at.Y - 7);
        }
        void Pick() => picked(Hsv(hue, at.X / 260, 1 - at.Y / 120));
        Move(at);
        bar.MouseLeftButtonDown += (_, e) => { hue = Math.Clamp(e.GetPosition(bar).X / 260 * 360, 0, 360); baseColor.Fill = new SolidColorBrush(Hsv(hue, 1, 1)); Pick(); };
        square.MouseLeftButtonDown += (_, e) => { square.CaptureMouse(); Move(e.GetPosition(square)); Pick(); };
        square.MouseMove += (_, e) => { if (square.IsMouseCaptured) { Move(e.GetPosition(square)); Pick(); } };
        square.MouseLeftButtonUp += (_, _) => square.ReleaseMouseCapture();
        Children.Add(bar);
        Children.Add(square);
    }

    public static Color Hsv(double h, double s, double v)
    {
        byte F(int n) { var k = (n + h / 60) % 6; return (byte)(255 * (v - v * s * Math.Max(0, Math.Min(Math.Min(k, 4 - k), 1)))); }
        return Color.FromRgb(F(5), F(3), F(1));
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
        var target = Theme.Accent;
        var what = Ui.Text("Меняем: акцент и подсветку", 12, Brushes.Gray);
        var picker = new Picker(c => { target.Color = c; Theme.Apply(); Theme.Save(); });
        View = Ui.Card(
            Ui.Row(
                Ui.Button("Акцент", () => { target = Theme.Accent; what.Text = "Меняем: акцент и подсветку"; }),
                Ui.Button("Фон", () => { target = Theme.Back; what.Text = "Меняем: фон"; }),
                Ui.Button("Карточки", () => { target = Theme.Card; what.Text = "Меняем: карточки"; }),
                Ui.Button("Перелив", () => { Theme.Rainbow = !Theme.Rainbow; Theme.Apply(); Theme.Save(); })),
            what, picker,
            Ui.Row(Ui.Button("Светлая Windows 11", () => Preset("#005FB8", "#EEF1F6", "#FBFCFE")), Ui.Button("Тёмная Windows 11", () => Preset("#0078D4", "#202020", "#2B2B2B"))),
            Ui.Row(Ui.Primary("🎄 Новогоднее оформление вкл/выкл", () => { try { Decor.Toggle(); } catch (Exception ex) { Program.Log(ex); } })),
            Ui.Row(Ui.Button("🌲 Ёлочки на панели задач", () => { try { Decor.ToggleTrees(); } catch (Exception ex) { Program.Log(ex); } })),
            Ui.Row(Ui.Primary("✨ Предложить дизайн", () =>
            {
                var h = Random.Shared.Next(360);
                Theme.Accent.Color = Picker.Hsv(h, 0.75, 0.95);
                Theme.Back.Color = Picker.Hsv(h, 0.25, 0.11);
                Theme.Card.Color = Picker.Hsv(h, 0.2, 0.18);
                Theme.Apply(); Theme.Save();
            })),
            Ui.Text("Папка данных: " + Store.Dir, 11, Brushes.Gray),
            Ui.Row(Ui.Button("Перенести в другую папку", Move)));
    }

    static void Preset(string accent, string back, string card)
    {
        Color P(string s) => (Color)ColorConverter.ConvertFromString(s);
        Theme.Accent.Color = P(accent); Theme.Back.Color = P(back); Theme.Card.Color = P(card);
        Theme.Apply(); Theme.Save();
    }

    static void Move()
    {
        var dialog = new Microsoft.Win32.OpenFolderDialog();
        if (dialog.ShowDialog() != true) return;
        try
        {
            Store.MoveTo(dialog.FolderName);
            MessageBox.Show("Готово. Программа закроется, запустите её снова.", "U-Utilits");
            Application.Current.Shutdown();
        }
        catch (Exception ex) { MessageBox.Show("Не удалось перенести: " + ex.Message, "U-Utilits"); }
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
    readonly Ellipse arc = new() { Stroke = Theme.Accent, StrokeThickness = 16, StrokeDashCap = PenLineCap.Round, RenderTransformOrigin = new Point(0.5, 0.5), RenderTransform = new RotateTransform(-90) };
    public readonly TextBlock Label = Ui.Text("00:00", 36);

    public Ring()
    {
        Width = Height = 180;
        Children.Add(new Ellipse { Fill = Theme.Back, Stroke = new SolidColorBrush(Color.FromArgb(50, 128, 128, 128)), StrokeThickness = 16 });
        Children.Add(arc);
        Label.HorizontalAlignment = HorizontalAlignment.Center;
        Children.Add(Label);
        Set(0);
    }

    public void Set(double part)
    {
        arc.Visibility = part > 0 ? Visibility.Visible : Visibility.Hidden;
        arc.StrokeDashArray = new DoubleCollection { Math.PI * 164 / 16 * part, 100 };
    }
}
