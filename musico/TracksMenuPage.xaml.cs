using musico.Services;
using Plugin.Maui.Audio;
using System.Collections.ObjectModel;
namespace musico;
using Plugin.Maui.Audio;
//using AndroidX.ConstraintLayout.Helper.Widget;
using TL;

[QueryProperty(nameof(TgService), "ClientTgService")]
public partial class TracksMenuPage : ContentPage
{
    private TelegramMusicService? _tgService;
    public ObservableCollection<AudioTrack> Tracks { get; } = new();
    private readonly IAudioManager? _audioManager;
    private IAudioPlayer? _currentPlayer;
    private FileStream? _currentAudioStream;

    public TracksMenuPage()
	{
        InitializeComponent();

        // Инициализируем AudioManager, чтобы он не был null
        _audioManager = AudioManager.Current;
        MusicCollectionView.ItemsSource = Tracks;
    }

    public AudioTrack? CurrentTrack { get; private set; }
    public bool IsPlaying => _currentPlayer?.IsPlaying ?? false;

    public event Action<AudioTrack?>? OnTrackChanged;

    public TelegramMusicService? TgService
    {
        get => _tgService;
        set
        {
            _tgService = value;
            OnPropertyChanged();
            _ = InitChatsAndMusicAsync();
        }
    }

    private async void OnChatSelected(object sender, EventArgs e)
    {
        if (_tgService == null) return;

        if (ChatsPicker.SelectedItem is string selectedChat)
        {
            try
            {
                List<AudioTrack> loadedTracks = await _tgService.GetMusicFromChatAsync(selectedChat);

                Tracks.Clear();
                foreach (AudioTrack track in loadedTracks)
                {
                    Tracks.Add(track);
                }
            }
            catch (Exception ex)
            {
                await DisplayAlert("Ошибка загрузки музыки", ex.Message, "ОК");
            }
        }
    }
    private async Task InitChatsAndMusicAsync()
    {
        if (_tgService == null) return;
        try
        {
            List<string> chatNames = await _tgService.GetAllChatNamesAsync();
            ChatsPicker.ItemsSource = chatNames;

            ChatsPicker.SelectedIndex = 0; 
        }
        catch (Exception ex)
        {
            await DisplayAlert("Ошибка загрузки чатов", ex.Message, "ОК");
        }
    }

    public async Task PlayAsync(AudioTrack track)
    {
        if (_tgService == null) return;

        // Если выбрали тот же трек — ставим на паузу или снимаем с неё
        if (CurrentTrack?.TelegramDocument?.id == track.TelegramDocument?.id && _currentPlayer != null)
        {
            if (_currentPlayer.IsPlaying)
            {
                _currentPlayer.Pause();
                PlayPauseButton.Text = "▶";
            }
            else
            {
                _currentPlayer.Play();
                PlayPauseButton.Text = "⏸";
            }
            return;
        }

        Stop();
        CurrentTrack = track;

        // Обновляем нижнюю панель плеера
        PlayerPanel.IsVisible = true;
        CurrentTitleLabel.Text = track.Title;
        CurrentPerformerLabel.Text = track.Performer;
        PlayPauseButton.Text = "⏳"; 

        try
        {
            string filePath = await _tgService.DownloadTrackAsync(track);

            _currentAudioStream = File.OpenRead(filePath);
            _currentPlayer = _audioManager.CreatePlayer(_currentAudioStream);
            _currentPlayer.Play();

            PlayPauseButton.Text = "⏸";
        }
        catch (Exception ex)
        {
            PlayPauseButton.Text = "▶";
            await DisplayAlert("Ошибка воспроизведения", ex.Message, "ОК");
        }
    }

    public void Stop()
    {
        if (_currentPlayer != null)
        {
            _currentPlayer.Stop();
            _currentPlayer.Dispose();
            _currentPlayer = null;
        }

        if (_currentAudioStream != null)
        {
            _currentAudioStream.Dispose();
            _currentAudioStream = null;
        }
    }

    // --- ОБРАБОТЧИКИ UI (СПИСОК И КНОПКИ) ---

    private async void OnTrackSelectionChanged(object sender, SelectionChangedEventArgs e)
    {
        if (e.CurrentSelection.FirstOrDefault() is AudioTrack selectedTrack)
        {
            // Запускаем только если это новый трек (чтобы программное выделение не вызывало цикл)
            if (CurrentTrack?.TelegramDocument?.id != selectedTrack.TelegramDocument?.id)
            {
                await PlayAsync(selectedTrack);
            }
        }
    }

    private void OnPlayPauseClicked(object sender, EventArgs e)
    {
        if (_currentPlayer == null) return;

        if (_currentPlayer.IsPlaying)
        {
            _currentPlayer.Pause();
            PlayPauseButton.Text = "▶";
        }
        else
        {
            _currentPlayer.Play();
            PlayPauseButton.Text = "⏸";
        }
    }

    private async void OnPrevClicked(object sender, EventArgs e)
    {
        if (Tracks.Count == 0 || CurrentTrack == null) return;

        int currentIndex = Tracks.IndexOf(CurrentTrack);
        int prevIndex = currentIndex > 0 ? currentIndex - 1 : Tracks.Count - 1;

        var prevTrack = Tracks[prevIndex];
        MusicCollectionView.SelectedItem = prevTrack;
        await PlayAsync(prevTrack);
    }

    private async void OnNextClicked(object sender, EventArgs e)
    {
        if (Tracks.Count == 0 || CurrentTrack == null) return;

        int currentIndex = Tracks.IndexOf(CurrentTrack);
        int nextIndex = currentIndex < Tracks.Count - 1 ? currentIndex + 1 : 0;

        var nextTrack = Tracks[nextIndex];
        MusicCollectionView.SelectedItem = nextTrack;
        await PlayAsync(nextTrack);
    }

    // Останавливаем музыку при выходе со страницы
    protected override void OnDisappearing()
    {
        base.OnDisappearing();
        Stop();
    }
}