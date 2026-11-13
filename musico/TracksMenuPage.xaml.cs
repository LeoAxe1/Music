using System.Collections.ObjectModel;
using musico.Services;
namespace musico;

[QueryProperty(nameof(TgService), "ClientTgService")]
public partial class TracksMenuPage : ContentPage
{
    private TelegramMusicService? _tgService;
    public ObservableCollection<AudioTrack> Tracks { get; } = new();

    public TracksMenuPage()
	{
		InitializeComponent();
        MusicCollectionView.ItemsSource = Tracks;
    }
    public TelegramMusicService? TgService
    {
        get => _tgService;
        set
        {
            _tgService = value;
            OnPropertyChanged();
            _ = LoadTracksAsync();
        }
    }

    private async Task LoadTracksAsync()
    {
        if (_tgService == null) return;
        try
        {
            List<AudioTrack> loadedTracks = await _tgService.GetMusicFromChatAsync("DREAMCORE NOSTALGIA");

            Tracks.Clear();
            foreach (AudioTrack track in loadedTracks)
            {
                Tracks.Add(track);
            }
        }
        catch (Exception ex)
        {
            await DisplayAlert("Ошибка загрузки", ex.Message, "ОК");
        }
    }

}