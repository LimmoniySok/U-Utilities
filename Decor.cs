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
            for (int c = 0; c * 6 < Width && c < pile.Length; c++)
                if (pile[c] > 0) g.DrawEllipse(Brushes.White, null, new Point(c * 6 + 3, 121), 6, pile[c]);
            foreach (var f in flakes) g.DrawEllipse(Brushes.White, null, f, 2, 2);
            return;
        }
        var wire = new Pen(Brushes.DarkGreen, 3);
        Brush[] colors = { Brushes.Red, Brushes.Gold, Brushes.LimeGreen, Brushes.DeepSkyBlue, Brushes.Magenta };
        for (int i = 0; i * 40 < Width; i++)
        {
            double x = i * 40, y = i % 4 is 1 or 3 ? 10 : i % 4 == 2 ? 14 : 2;
            double nextY = (i + 1) % 4 is 1 or 3 ? 10 : (i + 1) % 4 == 2 ? 14 : 2;
            g.DrawLine(wire, new Point(x, y), new Point(x + 40, nextY));
            g.DrawEllipse(colors[(i + frame) % 5], null, new Point(x, y + 8), 5, 7);
        }
        var cane = Geometry.Parse("M 0,70 L 0,18 A 14,14 0 0 1 28,18 L 28,28");
        foreach (var x in new[] { 40.0, Width - 80 })
        {
            g.PushTransform(new TranslateTransform(x, 18));
            g.DrawGeometry(null, new Pen(Brushes.White, 9), cane);
            g.DrawGeometry(null, new Pen(Brushes.Crimson, 9) { DashStyle = new DashStyle(new double[] { 0.7, 0.9 }, 0) }, cane);
            g.Pop();
        }
        foreach (var x in new[] { Width * 0.2, Width * 0.8 })
        {
            g.DrawEllipse(null, new Pen(Brushes.ForestGreen, 16), new Point(x, 55), 28, 28);
            g.DrawEllipse(null, new Pen(Brushes.DarkGreen, 14) { DashStyle = new DashStyle(new double[] { 0.3, 0.5 }, 0) }, new Point(x, 55), 28, 28);
            g.DrawEllipse(Brushes.Red, null, new Point(x, 83), 11, 8);
        }
        for (int i = 1; i <= 4; i++)
        {
            double x = Width * (0.25 + i * 0.1), y = 40 + i % 2 * 20;
            g.DrawLine(new Pen(Brushes.Silver, 1), new Point(x, 8), new Point(x, y));
            g.DrawEllipse(colors[i % 5], null, new Point(x, y + 12), 13, 13);
            g.DrawEllipse(Brushes.White, null, new Point(x - 5, y + 7), 3, 3);
        }
    }
}
