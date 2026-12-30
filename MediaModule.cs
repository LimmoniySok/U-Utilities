using System.IO;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using Windows.Media.Control;

namespace Island;

class MediaModule : IModule
{
    public string Title => "Музыка";
    public FrameworkElement View { get; }
    public string? Status { get; private set; }

    readonly TextBlock title = Ui.Text("Ничего не играет", 15);
    readonly TextBlock artist = Ui.Text("Включите трек в браузере или плеере", 12, Brushes.Gray);
    readonly Image cover = new() { Width = 64, Height = 64, Margin = new Thickness(0, 0, 12, 0) };
    readonly Button play;
    GlobalSystemMediaTransportControlsSessionManager? manager;
    string lastTrack = "";
    bool busy;

    public MediaModule()
    {
        play = Ui.Button("▶", () => Control(s => s.TryTogglePlayPauseAsync().AsTask()));
        var info = new StackPanel { Width = 290, VerticalAlignment = VerticalAlignment.Center };
        info.Children.Add(title);
        info.Children.Add(artist);
        var view = new StackPanel();
        view.Children.Add(Ui.Row(cover, info));
        view.Children.Add(Ui.Row(
            Ui.Button("⏮", () => Control(s => s.TrySkipPreviousAsync().AsTask())),
            play,
            Ui.Button("⏭", () => Control(s => s.TrySkipNextAsync().AsTask()))));
        View = view;
    }

    async void Control(Func<GlobalSystemMediaTransportControlsSession, Task> action)
    {
        try
        {
            var s = manager?.GetCurrentSession();
            if (s != null) await action(s);
        }
        catch { /* плеер мог закрыться */ }
    }

    public async void Tick()
    {
        if (busy) return;
        busy = true;
        try
        {
            manager ??= await GlobalSystemMediaTransportControlsSessionManager.RequestAsync();
            var s = manager.GetCurrentSession();
            if (s == null) { Clear(); return; }
            var p = await s.TryGetMediaPropertiesAsync();
            bool playing = s.GetPlaybackInfo().PlaybackStatus ==
                           GlobalSystemMediaTransportControlsSessionPlaybackStatus.Playing;
            title.Text = p.Title;
            artist.Text = p.Artist;
            play.Content = playing ? "⏸" : "▶";
            Status = playing ? "♪ " + p.Title : null;

            var track = p.Title + "|" + p.Artist;
            if (track == lastTrack && cover.Source != null) return;
            lastTrack = track;
            cover.Source = null;
            if (p.Thumbnail == null) return;
            using var stream = await p.Thumbnail.OpenReadAsync();
            var img = new BitmapImage();
            img.BeginInit();
            img.CacheOption = BitmapCacheOption.OnLoad;
            img.DecodePixelWidth = 128; // не держим большие обложки в памяти
            img.StreamSource = stream.AsStreamForRead();
            img.EndInit();
            cover.Source = img;
        }
        catch { Clear(); }
        finally { busy = false; }
    }

    void Clear()
    {
        title.Text = "Ничего не играет";
        artist.Text = "Включите трек в браузере или плеере";
        play.Content = "▶";
        cover.Source = null;
        Status = null;
    }
}
