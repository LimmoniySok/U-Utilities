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
    readonly Image cover = new() { Width = 100, Height = 100, Stretch = Stretch.UniformToFill, Clip = new RectangleGeometry(new Rect(0, 0, 100, 100), 18, 18), Margin = new Thickness(0, 0, 12, 0) };
    readonly Button play;
    GlobalSystemMediaTransportControlsSessionManager? manager;
    string lastTrack = "";
    bool busy, syncing;
    readonly Slider volume = new() { Minimum = 0, Maximum = 1, Width = 260, Margin = new Thickness(8), IsMoveToPointEnabled = true };

    public MediaModule()
    {
        play = Ui.Primary("▶", () => Control(s => s.TryTogglePlayPauseAsync().AsTask()));
        var info = new StackPanel { Width = 230, VerticalAlignment = VerticalAlignment.Center };
        info.Children.Add(title);
        info.Children.Add(artist);
        var view = new StackPanel();
        view.Children.Add(Ui.Card(Ui.Row(cover, info)));
        play.FontSize = 22; play.MinWidth = 80;
        view.Children.Add(Ui.Row(
            Ui.Button("⏮", () => Control(s => s.TrySkipPreviousAsync().AsTask())),
            play,
            Ui.Button("⏭", () => Control(s => s.TrySkipNextAsync().AsTask()))));
        volume.ValueChanged += (_, e) =>
        {
            if (syncing) return;
            try { Volume.Set((float)e.NewValue); } catch (Exception ex) { Program.Log(ex); }
        };
        view.Children.Add(Ui.Row(Ui.Text("Громкость"), volume));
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

    record Track(string Title, string Artist, bool Playing, byte[]? Cover);

    // Выполняется в фоновом потоке: зависший плеер не заморозит окно
    async Task<Track?> Read(string known)
    {
        manager ??= await GlobalSystemMediaTransportControlsSessionManager.RequestAsync();
        var s = manager.GetCurrentSession();
        if (s == null) return null;
        var p = await s.TryGetMediaPropertiesAsync();
        bool playing = s.GetPlaybackInfo().PlaybackStatus ==
                       GlobalSystemMediaTransportControlsSessionPlaybackStatus.Playing;
        byte[]? bytes = null;
        if (p.Title + "|" + p.Artist != known && p.Thumbnail != null)
        {
            try
            {
                using var stream = await p.Thumbnail.OpenReadAsync();
                using var memory = new MemoryStream();
                await stream.AsStreamForRead().CopyToAsync(memory);
                bytes = memory.ToArray();
            }
            catch (Exception ex) { Program.Log(ex); }
        }
        return new Track(p.Title, p.Artist, playing, bytes);
    }

    public async void Tick()
    {
        if (busy) return;
        busy = true;
        syncing = true;
        try { volume.Value = Volume.Get(); volume.IsEnabled = true; }
        catch { volume.IsEnabled = false; } // нет аудиоустройства
        syncing = false;
        try
        {
            var known = lastTrack;
            var t = await Task.Run(() => Read(known));
            if (t == null) { Clear(); return; }
            title.Text = t.Title;
            artist.Text = t.Artist;
            play.Content = t.Playing ? "⏸" : "▶";
            Status = t.Playing ? "♪ " + t.Title : null;

            var key = t.Title + "|" + t.Artist;
            if (key == lastTrack && t.Cover == null) return;
            lastTrack = key;
            cover.Source = null;
            if (t.Cover is not { Length: > 0 }) return;
            var img = new BitmapImage();
            img.BeginInit();
            img.CacheOption = BitmapCacheOption.OnLoad;
            img.DecodePixelWidth = 128;
            img.StreamSource = new MemoryStream(t.Cover);
            img.EndInit();
            cover.Source = img;
        }
        catch (Exception ex) { Program.Log(ex); Clear(); }
        finally { busy = false; }
    }

    void Clear()
    {
        title.Text = "Ничего не играет";
        artist.Text = "Включите трек в браузере или плеере";
        play.Content = "▶";
        cover.Source = null;
        Status = null;
        lastTrack = "";
    }
}
