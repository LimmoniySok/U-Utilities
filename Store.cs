using System.IO;

namespace Island;

// Где лежат данные: по умолчанию %AppData%\U-Utilits или папка пользователя
static class Store
{
    static readonly string Home = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData), "U-Utilits");
    static readonly string Pointer = Path.Combine(Home, "folder.txt");
    public static string Dir { get; private set; } = Find();

    static string Find()
    {
        Directory.CreateDirectory(Home);
        try { var d = File.ReadAllText(Pointer); if (Directory.Exists(d)) return d; } catch { }
        return Home;
    }

    // Сначала копируем всё, и только после успеха удаляем старое
    public static void MoveTo(string parent)
    {
        var target = Path.Combine(parent, "U-Utilits Data");
        if (Path.GetFullPath(parent).StartsWith(Dir, StringComparison.OrdinalIgnoreCase) || target == Dir)
            throw new IOException("Выберите папку вне текущей папки данных.");
        if (Directory.Exists(target) && Directory.EnumerateFileSystemEntries(target).Any())
        {
            File.WriteAllText(Pointer, target);
            Dir = target; // там уже есть данные: просто используем их
            return;
        }
        var files = Directory.GetFiles(Dir, "*", SearchOption.AllDirectories).Where(f => f != Pointer).ToList();
        Directory.CreateDirectory(target);
        foreach (var f in files)
        {
            var to = Path.Combine(target, Path.GetRelativePath(Dir, f));
            Directory.CreateDirectory(Path.GetDirectoryName(to)!);
            File.Copy(f, to);
        }
        File.WriteAllText(Pointer, target);
        foreach (var f in files) File.Delete(f);
        if (Dir != Home) Directory.Delete(Dir, true);
        Dir = target;
    }
}
