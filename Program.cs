using System.IO;
using System.Windows;
using System.Windows.Interop;
using System.Windows.Media;

namespace Island;

static class Program
{
    public static readonly string LogPath = Path.Combine(
        Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData), "U-Utilits", "log.txt");
    static bool shown;

    public static void Log(object message)
    {
        try
        {
            Directory.CreateDirectory(Path.GetDirectoryName(LogPath)!);
            File.AppendAllText(LogPath, $"{DateTime.Now:dd.MM HH:mm:ss} {message}{Environment.NewLine}");
        }
        catch { }
    }

    static void Report(object error)
    {
        Log(error);
        if (shown) return;
        shown = true;
        MessageBox.Show($"Произошла ошибка. Подробности в файле:\n{LogPath}\n\n{(error as Exception)?.Message}", "U-Utilits");
    }

    [STAThread]
    static void Main()
    {
        using var mutex = new Mutex(true, "U-UtilitsApp", out bool first);
        if (!first) return;
        AppDomain.CurrentDomain.UnhandledException += (_, e) => Report(e.ExceptionObject);
        TaskScheduler.UnobservedTaskException += (_, e) => Log(e.Exception);
        try
        {
            RenderOptions.ProcessRenderMode = RenderMode.SoftwareOnly;
            var app = new Application();
            app.DispatcherUnhandledException += (_, e) => { e.Handled = true; Report(e.Exception); };
            Log("Запуск");
            Theme.Load();
            app.Run(new IslandWindow());
            Log("Обычный выход");
        }
        catch (Exception ex) { Report(ex); }
    }
}
