using System.IO;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;

namespace Island;

class NotesModule : IModule
{
    static readonly string FilePath = Path.Combine(Path.GetDirectoryName(Program.LogPath)!, "notes.txt");

    public string Title => "Заметки";
    public FrameworkElement View => box;
    public string? Status => null;

    readonly TextBox box = new()
    {
        Height = 180, AcceptsReturn = true, TextWrapping = TextWrapping.Wrap, Padding = new Thickness(8),
        Background = new SolidColorBrush(Color.FromRgb(38, 38, 43)), Foreground = Brushes.White,
        CaretBrush = Brushes.White, VerticalScrollBarVisibility = ScrollBarVisibility.Auto
    };
    string saved = "";
    readonly bool canSave = true;

    public NotesModule()
    {
        try { if (File.Exists(FilePath)) box.Text = saved = File.ReadAllText(FilePath); }
        catch (Exception ex) { canSave = false; box.IsReadOnly = true; Program.Log(ex); }
        box.LostFocus += (_, _) => Tick();
        Application.Current.Exit += (_, _) => Tick();
    }

    public void Tick()
    {
        if (!canSave || box.Text == saved) return;
        try
        {
            Directory.CreateDirectory(Path.GetDirectoryName(FilePath)!);
            File.WriteAllText(FilePath, box.Text);
            saved = box.Text;
        }
        catch (Exception ex) { Program.Log(ex); }
    }
}
