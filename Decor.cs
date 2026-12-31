using System.IO;
using System.Runtime.InteropServices;
using System.Windows;
using System.Windows.Interop;
using System.Windows.Media;
using System.Windows.Threading;

namespace Island;

// Новогоднее оформление: снег на панели задач и гирлянда сверху. Клики проходят насквозь.
class Decor : FrameworkElement
{
    [DllImport("user32.dll")] static extern int GetWindowLong(IntPtr w, int i);
    [DllImport("user32.dll")] static extern int SetWindowLong(IntPtr w, int i, int v);
    [DllImport("user32.dll")] static extern bool GetCursorPos(out Pos p);
    [DllImport("shell32.dll")] static extern int SHQueryUserNotificationState(out int state);
    struct Pos { public int X, Y; }

    static string Flag => Path.Combine(Store.Dir, "decor.on");
    static Window[] windows = Array.Empty<Window>();
    static string TreeFlag => Path.Combine(Store.Dir, "trees.on");
    public static void ToggleTrees()
    {
        if (File.Exists(TreeFlag)) File.Delete(TreeFlag); else File.WriteAllText(TreeFlag, "");
        if (windows.Length == 0 && File.Exists(TreeFlag)) Toggle();
    }
    public static void Load() { if (File.Exists(Flag)) Show(); }
    public static void Toggle()
    {
        if (windows.Length > 0) { foreach (var w in windows) w.Close(); windows = Array.Empty<Window>(); File.Delete(Flag); }
        else { File.WriteAllText(Flag, ""); Show(); }
    }

    static void Show()
    {
        double width = SystemParameters.PrimaryScreenWidth;
        windows = new[] { Make(false, 0, width, 110), Make(true, SystemParameters.WorkArea.Bottom - 120, width, 122) };
    }

    static Window Make(bool snow, double top, double width, double height)
    {
        var decor = new Decor(snow) { Width = width, Height = height };
        var w = new Window { WindowStyle = WindowStyle.None, AllowsTransparency = true, Background = Brushes.Transparent, Topmost = true, ShowInTaskbar = false, ShowActivated = false, IsHitTestVisible = false, Left = 0, Top = top, Width = width, Height = height, Content = decor };
        w.SourceInitialized += (_, _) =>
        {
            var h = new WindowInteropHelper(w).Handle;
            SetWindowLong(h, -20, GetWindowLong(h, -20) | 0x80 | 0x20 | 0x08000000);
        };
        var timer = new DispatcherTimer { Interval = TimeSpan.FromMilliseconds(snow ? 60 : 500) };
        timer.Tick += (_, _) =>
        {
            bool full = SHQueryUserNotificationState(out int s) == 0 && s is 2 or 3 or 4;
            w.Visibility = full ? Visibility.Hidden : Visibility.Visible;
            if (!full) decor.Step();
        };
        w.Closed += (_, _) => timer.Stop();
        w.Show();
        timer.Start();
        return w;
    }

    readonly bool snow;
    readonly double[] pile = new double[1200];
    readonly List<Point> flakes = new();
    int frame;
    Decor(bool snow) { this.snow = snow; }

    void Step()
    {
        frame++;
        if (snow)
        {
            var r = Random.Shared;
            if (flakes.Count < 90) flakes.Add(new Point(r.NextDouble() * Width, 0));
            for (int i = flakes.Count - 1; i >= 0; i--)
            {
                var f = new Point(flakes[i].X + r.NextDouble() * 2 - 1, flakes[i].Y + 1.5);
                int c = Math.Clamp((int)(f.X / 6), 0, pile.Length - 1);
                if (f.Y >= 120 - pile[c]) { if (pile[c] < 18) pile[c] += 1.2; flakes.RemoveAt(i); }
                else flakes[i] = f;
            }
            if (GetCursorPos(out var p) && PresentationSource.FromVisual(this) != null)
            {
                var m = PointFromScreen(new Point(p.X, p.Y));
                if (m.Y > 90 && m.Y < 140)
                    for (int c = 0; c < pile.Length; c++)
                        if (Math.Abs(c * 6 - m.X) < 24 && pile[c] > 0)
                        {
                            pile[c] = Math.Max(0, pile[c] - 4);
                            if (flakes.Count < 160) flakes.Add(new Point(c * 6 + r.Next(-20, 20), Math.Max(0, m.Y - 15)));
                        }
            }
        }
        InvalidateVisual();
    }

    protected override void OnRender(DrawingContext g)
    {
        if (snow)
        {
            if (File.Exists(TreeFlag))
                for (int i = 0; 90 + i * 280 < Width; i++) Tree(g, 90 + i * 280, i % 2 == 0 ? 1 : 0.75);
            for (int c = 0; c * 6 < Width && c < pile.Length; c++)
                if (pile[c] > 0) g.DrawEllipse(Brushes.White, null, new Point(c * 6 + 3, 121), 6, pile[c]);
            foreach (var f in flakes) g.DrawEllipse(Brushes.White, null, f, 2, 2);
            return;
        }
        var wire = new Pen(Brushes.DarkGreen, 2);
        for (int i = 0; i * 34 < Width; i++)
        {
            double x = i * 34, y = 3 + Math.Abs(i % 4 - 2) * -3 + 6, next = 3 + Math.Abs((i + 1) % 4 - 2) * -3 + 6;
            g.DrawLine(wire, new Point(x, y), new Point(x + 34, next));
            g.DrawEllipse(Colors[(i + frame) % 5], null, new Point(x, y + 5), 3, 4.5);
        }
        foreach (var x in new[] { 30.0, Width - 48 }) Cane(g, x, 12);
        foreach (var x in new[] { Width * 0.2, Width * 0.8 })
        {
            var center = new Point(x, 30);
            g.DrawEllipse(null, new Pen(Brushes.DarkGreen, 9), center, 15, 15);
            g.DrawEllipse(null, new Pen(Brushes.ForestGreen, 8) { DashStyle = new DashStyle(new double[] { 0.25, 0.35 }, 0) }, center, 16, 16);
            for (int i = 0; i < 5; i++)
                g.DrawEllipse(Brushes.Crimson, null, new Point(x + 15 * Math.Cos(i * 1.26), 30 + 15 * Math.Sin(i * 1.26)), 2, 2);
            g.DrawGeometry(Brushes.Red, null, Geometry.Parse(FormattableString.Invariant($"M {x},45 L {x - 10},39 L {x - 10},51 Z M {x},45 L {x + 10},39 L {x + 10},51 Z")));
        }
        for (int i = 1; i <= 4; i++)
        {
            double x = Width * (0.25 + i * 0.1), y = 24 + i % 2 * 12;
            g.DrawLine(new Pen(Brushes.Silver, 0.8), new Point(x, 8), new Point(x, y));
            g.DrawRectangle(Brushes.Gold, null, new Rect(x - 2.5, y - 1, 5, 4));
            g.DrawEllipse(Colors[i % 5], null, new Point(x, y + 9), 7, 7);
            g.DrawEllipse(Brushes.White, null, new Point(x - 2.5, y + 6.5), 1.8, 1.8);
        }
    }

    static readonly Brush[] Colors = { Brushes.Red, Brushes.Gold, Brushes.LimeGreen, Brushes.DeepSkyBlue, Brushes.Magenta };

    // Белая трость с косыми красными полосами
    static void Cane(DrawingContext g, double x, double y)
    {
        var path = Geometry.Parse("M 3,44 L 3,11 A 8,8 0 0 1 19,11 L 19,16");
        var pen = new Pen(Brushes.White, 6) { StartLineCap = PenLineCap.Round, EndLineCap = PenLineCap.Round };
        var shape = path.GetWidenedPathGeometry(pen);
        g.PushTransform(new TranslateTransform(x, y));
        g.DrawGeometry(Brushes.White, new Pen(Brushes.Gray, 0.7), shape);
        g.PushClip(shape);
        for (int s = -10; s < 60; s += 9) g.DrawLine(new Pen(Brushes.Red, 4), new Point(-6, s + 10), new Point(28, s - 8));
        g.Pop();
        g.Pop();
    }

    // Ёлочка с гирляндой, стоит на панели задач
    void Tree(DrawingContext g, double x, double size)
    {
        g.PushTransform(new TranslateTransform(x, 120));
        g.PushTransform(new ScaleTransform(size, size));
        g.DrawRectangle(Brushes.SaddleBrown, null, new Rect(-3, -8, 6, 8));
        g.DrawGeometry(Brushes.ForestGreen, new Pen(Brushes.DarkGreen, 1), Geometry.Parse("M 0,-56 L 11,-39 L 5,-39 L 16,-23 L 9,-23 L 21,-7 L -21,-7 L -9,-23 L -16,-23 L -5,-39 L -11,-39 Z"));
        Point[] lights = { new(-5, -42), new(4, -38), new(-9, -27), new(0, -25), new(9, -21), new(-14, -11), new(-4, -13), new(6, -10), new(15, -9) };
        for (int i = 0; i < lights.Length; i++) g.DrawEllipse(Colors[(i + frame / 8) % 5], null, lights[i], 2, 2);
        g.DrawEllipse(Brushes.Gold, null, new Point(0, -57), 4, 4);
        g.Pop();
        g.Pop();
    }
}
