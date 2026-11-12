//using Android.Content.Res;
using Microsoft.Maui.ApplicationModel;
using Microsoft.Maui.Controls;
using Microsoft.Maui.Storage;
using System.Collections.ObjectModel;
using TL;
using WTelegram;
//using Plugin.Maui.Audio;
//using static Android.Icu.Text.CaseMap;

namespace musico
{
    public partial class MainPage : ContentPage
    {
        private Client? _client;
        public ObservableCollection<AudioTrack> Tracks { get; set; } = new();

        public MainPage()
        {
            InitializeComponent();
            MusicCollectionView.ItemsSource = Tracks;
            this.Loaded += MainPage_Loaded;
        }

        private async void MainPage_Loaded(object? sender, EventArgs e)
        {
            this.Loaded -= MainPage_Loaded;

            // Небольшая задержка для корректного отображения диалогов в WinUI
            await Task.Delay(300);

            // 1. Сначала дожидаемся полной авторизации
            bool isLogged = await LoggingProcess();

            // 2. Только после успешного входа загружаем треки
            if (isLogged)
            {
                await LoadMusicFromChatAsync("DREAMCORE NOSTALGIA");
            }
        }
        //REFACTOR
        async public Task<bool> LoggingProcess()
        {
            try
            {
                string sessionPath = Path.Combine(FileSystem.AppDataDirectory, "WTelegram.session");

                // Удаляем старую сессию, если ранее происходили ошибки авторизации
                // GARBAGE
                //if (File.Exists(sessionPath))
                //{
                //    File.Delete(sessionPath);
                //}

                _client = new Client(
                    apiID: 39059212,
                    apiHash: "9f740f49224d556980cbd134399204ff",
                    sessionPathname: sessionPath
                );

                string? needed = await _client.Login("+79937411301");
                while (needed != null)
                {
                    if (needed == "verification_code")
                    {
                        string code = await DisplayPromptAsync(
                            title: "Подтверждение",
                            message: "Введите код из Telegram:",
                            placeholder: "XXXXX");

                        if (string.IsNullOrWhiteSpace(code)) return false;

                        needed = await _client.Login(code);
                    }
                    else if (needed == "password")
                    {
                        string password = await DisplayPromptAsync(
                            title: "Двухэтапная аутентификация",
                            message: "Введите ваш облачный пароль Telegram:",
                            placeholder: "Пароль");

                        if (string.IsNullOrWhiteSpace(password)) return false;

                        needed = await _client.Login(password);
                    }
                }

                await DisplayAlert("Успешно", $"Вы вошли как {_client.User.first_name}!", "ОК");
                return true;
            }
            catch (TL.RpcException rpcEx)
            {
                // Показывает точную причину от серверов Telegram, если произошла ошибка
                await DisplayAlert("Ошибка Telegram API", $"{rpcEx.Message} (Код: {rpcEx.Code})", "ОК");
                return false;
            }
            catch (Exception ex)
            {
                await DisplayAlert("Ошибка", ex.Message, "ОК");
                return false;
            }

        }

        private async Task LoadMusicFromChatAsync(string chatNameOrUsername)
        {
            if (_client == null) return;

            Tracks.Clear();
            
            //Переменная хранящая ссылку на чат
            InputPeer? peer = null;

            if (chatNameOrUsername.Equals("Избранное", StringComparison.OrdinalIgnoreCase))
            {
                peer = InputPeer.Self;
            }
            else
            {
                var dialogs = await _client.Messages_GetAllDialogs();
                foreach (var chat in dialogs.chats.Values)
                {
                    if (chat.Title.Contains(chatNameOrUsername, StringComparison.OrdinalIgnoreCase) ||
                       (chat is Channel ch && ch.username == chatNameOrUsername))
                    {
                        peer = chat;
                        break;
                    }
                }
            }

            if (peer == null)
            {
                await DisplayAlert("Ошибка", "Чат не найден", "ОК");
                return;
            }

            // Фильтруем сообщения, где находим исключительно музыку
            var searchResult = await _client.Messages_Search
            (
                peer: peer,
                q: "",
                filter: new InputMessagesFilterMusic(),
                limit: 50
            );

            MainThread.BeginInvokeOnMainThread(() =>
            {
                foreach (var msgBase in searchResult.Messages)
                {
                    if (msgBase is Message msg &&
                        msg.media is MessageMediaDocument mediaDoc &&
                        mediaDoc.document is Document doc)
                    {
                        var audio = doc.attributes.OfType<DocumentAttributeAudio>().FirstOrDefault();
                        if (audio != null)
                        {
                            var duration = TimeSpan.FromSeconds(audio.duration);

                            Tracks.Add(new AudioTrack
                            {
                                Title = string.IsNullOrWhiteSpace(audio.title) ? doc.Filename : audio.title,
                                Performer = string.IsNullOrWhiteSpace(audio.performer) ? "Неизвестен" : audio.performer,
                                DurationFormatted = duration.ToString(@"mm\:ss"),
                                TelegramDocument = doc
                            });
                        }
                    }
                }
            });
        }
        //REFACTOR
        private void OnCounterClicked(object? sender, EventArgs e)
        {

        }








    }
}
