using System.Windows;
using System.Windows.Interop;
using System.Windows.Media;

namespace Island;

static class Program
{
    [STAThread]
    static void Main()
    {
        using var mutex = new Mutex(true, "IslandApp", out bool first);
        if (!first) return;
        RenderOptions.ProcessRenderMode = RenderMode.SoftwareOnly; // меньше памяти
        new Application().Run(new IslandWindow());
    }
}
