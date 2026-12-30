using System.IO;
using System.Windows;
using System.Windows.Controls;

namespace Island;

class NotesModule : IModule
{
    static string Dir => Path.Combine(Store.Dir, "notes");
    public string Title => "Заметки";
    public FrameworkElement View => host;
    public string? Status => null;

    readonly ContentControl host = new() { Focusable = false };
    readonly DockPanel gallery = new() { Height = 460 }, page = new() { Height = 460 };
    readonly WrapPanel cards = new();
    readonly TextBox search = new() { Width = 250, ToolTip = "Поиск" }, title = new() { FontSize = 18, Margin = new Thickness(0, 4, 0, 6) };
    readonly TextBox editor = new() { AcceptsReturn = true, TextWrapping = TextWrapping.Wrap, FontSize = 14, VerticalScrollBarVisibility = ScrollBarVisibility.Auto };
    readonly Button star;
    string? open;
    string saved = "";

    static string PathOf(string n) => Path.Combine(Dir, n + ".txt");
    static void Top(DockPanel panel, UIElement e) { DockPanel.SetDock(e, Dock.Top); panel.Children.Add(e); }

    public NotesModule()
    {
        star = Ui.Button("☆", () => Safe(() => { Leave(); Rename(open!.StartsWith("★ ") ? open[2..] : "★ " + open); }));
        Top(gallery, Ui.Row(search, Ui.Primary("+ Новая", () => Safe(() =>
        {
            var n = "Заметка " + DateTime.Now.ToString("dd.MM HH-mm-ss");
            File.WriteAllText(PathOf(n), "");
            Open(n);
        }))));
        gallery.Children.Add(new ScrollViewer { Content = cards, VerticalScrollBarVisibility = ScrollBarVisibility.Auto });
        Top(page, Ui.Row(Ui.Button("← Все", () => Safe(() => { Leave(); Gallery(); })), star, Ui.Button("Удалить", () => Safe(() =>
        {
            if (MessageBox.Show($"Удалить «{open}»?", "U-Utilits", MessageBoxButton.YesNo) != MessageBoxResult.Yes) return;
            File.Delete(PathOf(open!));
            open = null;
            Gallery();
        }))));
        Top(page, title);
        page.Children.Add(editor);
        search.TextChanged += (_, _) => Safe(Gallery);
        title.LostFocus += (_, _) => Safe(Leave);
        editor.LostFocus += (_, _) => Tick();
        Application.Current.Exit += (_, _) => Safe(Leave);
        Safe(() => { Directory.CreateDirectory(Dir); Gallery(); });
    }

    static void Safe(Action a)
    {
        try { a(); }
        catch (Exception ex) { Program.Log(ex); MessageBox.Show(ex.Message, "U-Utilits"); }
    }

    void Gallery()
    {
        host.Content = gallery;
        cards.Children.Clear();
        foreach (var f in Directory.GetFiles(Dir, "*.txt").OrderByDescending(f => Path.GetFileName(f).StartsWith("★")).ThenByDescending(x => File.GetLastWriteTime(x)))
        {
            var n = Path.GetFileNameWithoutExtension(f);
            var text = File.ReadAllText(f);
            if (!(n + text).Contains(search.Text, StringComparison.CurrentCultureIgnoreCase)) continue;
            var preview = Ui.Text(text.Length > 90 ? text[..90] + "…" : text, 11, System.Windows.Media.Brushes.Gray);
            preview.TextWrapping = TextWrapping.Wrap;
            preview.Height = 48;
            var card = Ui.Card(Ui.Text(n, 14, n.StartsWith("★") ? Theme.Accent : null), preview, Ui.Text(File.GetLastWriteTime(f).ToString("dd.MM.yyyy"), 10, Theme.Accent));
            card.Width = 174;
            card.Margin = new Thickness(4);
            card.Cursor = System.Windows.Input.Cursors.Hand;
            card.MouseLeftButtonUp += (_, _) => Safe(() => Open(n));
            cards.Children.Add(card);
        }
    }

    void Open(string n)
    {
        open = n;
        editor.Text = saved = File.ReadAllText(PathOf(n));
        title.Text = n.StartsWith("★ ") ? n[2..] : n;
        star.Content = n.StartsWith("★ ") ? "★" : "☆";
        host.Content = page;
    }

    // Сохраняет текст и новое название
    void Leave()
    {
        if (open == null) return;
        Tick();
        var n = string.Concat(title.Text.Split(Path.GetInvalidFileNameChars())).Trim();
        if (n != "") Rename(open.StartsWith("★ ") ? "★ " + n : n);
    }

    void Rename(string n)
    {
        if (open == null || n == open) return;
        File.Move(PathOf(open), PathOf(n));
        Open(n);
    }

    public void Tick()
    {
        if (open == null || editor.Text == saved) return;
        try { File.WriteAllText(PathOf(open), editor.Text); saved = editor.Text; }
        catch (Exception ex) { Program.Log(ex); }
    }
}
