using System.IO;
using System.Runtime.InteropServices;
using System.Text.Json;
using System.Windows;
using System.Windows.Controls;

namespace Island;

class ClipboardModule : IModule
{
    [DllImport("user32.dll")] static extern uint GetClipboardSequenceNumber();
    static string FilePath => Path.Combine(Store.Dir, "pinned.json");
    public string Title => "Буфер";
    public FrameworkElement View { get; }
    public string? Status => null;

    readonly List<string> history = new(), pinned = new();
    readonly StackPanel list = new();
    readonly TextBox search = new() { Width = 240, ToolTip = "Поиск" };
    uint last;

    public ClipboardModule()
    {
        try { if (File.Exists(FilePath)) pinned = JsonSerializer.Deserialize<List<string>>(File.ReadAllText(FilePath))!; }
        catch (Exception ex) { Program.Log(ex); }
        search.TextChanged += (_, _) => Draw();
        var view = new StackPanel();
        view.Children.Add(Ui.Row(search, Ui.Button("Очистить", () => { history.Clear(); Draw(); })));
        view.Children.Add(new ScrollViewer { Content = list, MaxHeight = 430, VerticalScrollBarVisibility = ScrollBarVisibility.Auto });
        View = view;
        Draw();
    }

    public void Tick()
    {
        var now = GetClipboardSequenceNumber();
        if (now == last) return;
        try
        {
            // менеджеры паролей помечают секреты, такие записи не сохраняем
            if (!Clipboard.ContainsData("ExcludeClipboardContentFromMonitorProcessing") && Clipboard.ContainsText())
            {
                var text = Clipboard.GetText();
                if (text.Length is > 0 and < 20000) { history.Remove(text); history.Insert(0, text); }
                if (history.Count > 40) history.RemoveAt(40);
                Draw();
            }
            last = now;
        }
        catch { /* буфер занят другой программой, повторим через секунду */ }
    }

    void Pin(string text)
    {
        if (!pinned.Remove(text)) pinned.Add(text);
        try { File.WriteAllText(FilePath, JsonSerializer.Serialize(pinned)); } catch (Exception ex) { Program.Log(ex); }
        Draw();
    }

    void Draw()
    {
        list.Children.Clear();
        foreach (var text in pinned.Concat(history.Except(pinned)).Where(t => t.Contains(search.Text, StringComparison.CurrentCultureIgnoreCase)))
        {
            var line = string.Join(" ", text.Split(new[] { '\r', '\n' }, StringSplitOptions.RemoveEmptyEntries));
            var label = Ui.Text(line);
            label.Width = 270;
            var copy = Ui.Button("", () => { try { Clipboard.SetText(text); } catch (Exception ex) { Program.Log(ex); } });
            copy.Content = label;
            var pin = Ui.Button(pinned.Contains(text) ? "★" : "☆", () => Pin(text));
            list.Children.Add(Ui.Row(copy, pin));
        }
        if (list.Children.Count == 0) list.Children.Add(Ui.Text("Скопируйте что-нибудь, и оно появится здесь.", 12));
    }
}
