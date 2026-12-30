using System.Diagnostics;
using System.IO;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;

namespace Island;

class NotesModule : IModule
{
    static readonly string Root = Store.Dir;
    static readonly string Dir = Path.Combine(Root, "notes");

    public string Title => "Заметки";
    public FrameworkElement View { get; }
    public string? Status => null;

    static readonly Brush Dark = new SolidColorBrush(Color.FromRgb(38, 38, 43));
    readonly ListBox files = new() { Width = 130, Height = 180, Background = Dark, Foreground = Brushes.White };
    readonly TextBox editor = new() { Width = 290, Height = 180, AcceptsReturn = true, TextWrapping = TextWrapping.Wrap, IsEnabled = false, Background = Dark, Foreground = Brushes.White, CaretBrush = Brushes.White, VerticalScrollBarVisibility = ScrollBarVisibility.Auto };
    readonly TextBox name = new() { Width = 150, Margin = new Thickness(3), ToolTip = "Название новой заметки" };
    string? open;
    string saved = "";

    static string PathOf(string n) => Path.Combine(Dir, n + ".txt");

    public NotesModule()
    {
        var view = new StackPanel();
        view.Children.Add(Ui.Row(name,
            Ui.Button("Создать", () => Safe(Create)),
            Ui.Button("Удалить", () => Safe(Delete)),
            Ui.Button("Папка", () => Safe(() => Process.Start(new ProcessStartInfo(Dir) { UseShellExecute = true })))));
        view.Children.Add(Ui.Row(
            Ui.Primary("Переименовать", () => Safe(() => Rename(Clean()))),
            Ui.Button("★ Важная", () => Safe(() => Rename(open!.StartsWith("★ ") ? open[2..] : "★ " + open)))));
        view.Children.Add(Ui.Card(Ui.Row(files, editor)));
        View = view;
        files.SelectionChanged += (_, _) => Safe(() => Show(files.SelectedItem as string));
        editor.LostFocus += (_, _) => Tick();
        Application.Current.Exit += (_, _) => Tick();
        Safe(() =>
        {
            Directory.CreateDirectory(Dir);
            var old = Path.Combine(Root, "notes.txt"); // заметки из версии 2.0
            if (File.Exists(old) && !File.Exists(PathOf("Старые заметки"))) File.Move(old, PathOf("Старые заметки"));
            Reload();
        });
    }

    static void Safe(Action a)
    {
        try { a(); }
        catch (Exception ex) { Program.Log(ex); MessageBox.Show(ex.Message, "U-Utilits"); }
    }

    void Reload()
    {
        files.Items.Clear();
        foreach (var f in Directory.GetFiles(Dir, "*.txt").OrderByDescending(f => Path.GetFileName(f).StartsWith("★")).ThenBy(f => f)) files.Items.Add(Path.GetFileNameWithoutExtension(f));
    }

    void Show(string? n)
    {
        Tick();
        open = null;
        editor.Text = saved = n == null ? "" : File.ReadAllText(PathOf(n));
        open = n;
        editor.IsEnabled = n != null;
    }

    string Clean() => string.Concat(name.Text.Split(Path.GetInvalidFileNameChars())).Trim();

    void Rename(string n)
    {
        if (open == null || n == "" || n == open) return;
        Tick();
        File.Move(PathOf(open), PathOf(n));
        open = null;
        name.Text = "";
        Reload();
        files.SelectedItem = n;
    }

    void Create()
    {
        var n = Clean();
        if (n == "") n = "Заметка " + DateTime.Now.ToString("dd.MM HH-mm-ss");
        if (!File.Exists(PathOf(n))) File.WriteAllText(PathOf(n), "");
        name.Text = "";
        Tick();
        Reload();
        files.SelectedItem = n;
    }

    void Delete()
    {
        if (open == null || MessageBox.Show($"Удалить «{open}»?", "U-Utilits", MessageBoxButton.YesNo) != MessageBoxResult.Yes) return;
        File.Delete(PathOf(open));
        open = null;
        Reload();
        Show(null);
    }

    public void Tick()
    {
        if (open == null || editor.Text == saved) return;
        try { File.WriteAllText(PathOf(open), editor.Text); saved = editor.Text; }
        catch (Exception ex) { Program.Log(ex); }
    }
}
