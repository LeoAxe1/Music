using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using System.Collections.ObjectModel;
using TL;
using WTelegram;
namespace musico.Services
{
    public class TelegramMusicService : IAsyncDisposable
    {

        private Client? _client;
        private readonly string _sessionPath;
        private readonly int _apiId;
        private readonly string _apiHash;

        public bool IsAuthorized => _client?.User != null;
        public string? CurrentUserName => _client?.User?.first_name;

        /// <summary>
        /// Конструктор класса
        /// </summary>
        /// <param name="apiId"></param>
        /// <param name="apiHash"></param>
        public TelegramMusicService(int apiId, string apiHash)
        {
            _apiId = apiId;
            _apiHash = apiHash;
            _sessionPath = Path.Combine(FileSystem.AppDataDirectory, "WTelegram.session");
        }

        /// <summary>
        /// Метод безопасного сброс подключения клиента
        /// </summary>
        /// <param name="deleteSession"></param>
        /// <returns></returns>
        private async Task ResetClientAsync(bool deleteSession)
        {
            if (_client != null)
            {
                await _client.DisposeAsync();
                _client = null;
            }

            if (deleteSession && File.Exists(_sessionPath))
            {
                await Task.Delay(100);
                try
                {
                    File.Delete(_sessionPath);
                }
                catch (IOException)
                {
                    // Если файл все еще занят, пропускаем удаление, чтобы не ронять приложение
                }
            }
        }

        /// <summary>
        /// Реализация сброса выключения, при полном закрытии приложения
        /// </summary>
        /// <returns></returns>
        public async ValueTask DisposeAsync()
        {
            await ResetClientAsync(deleteSession: false);
        }

        /// <summary>
        /// Процесс авторизации
        /// </summary>
        /// <param name="onPhoneRequired"></param>
        /// <param name="onCodeRequired"></param>
        /// <param name="onPasswordRequired"></param>
        /// <returns></returns>
        public async Task<bool> LoginAsync
        (
            Func<Task<string?>> EnterPhoneNumber,
            Func<Task<string?>> onCodeRequired,
            Func<Task<string?>> onNameRequired,
            Func<Task<string?>> onPasswordRequired,
            Func<Task<string?>> onEmailRequired,
            Func<Task<string?>> onEmailCodeRequired
        )
        {
            try
            {
                await ResetClientAsync(deleteSession: false);

                // Отключаем лишние логи WTelegram для производительности
                Helpers.Log = (lvl, str) => System.Diagnostics.Debug.WriteLine($"[WTelegram] {str}");

                _client = new Client(_apiId, _apiHash, _sessionPath);
                // Если сессия уже валидна, Login("") сразу вернет null
                // (по документационным комментариям)
                string? needed = await _client.Login(await EnterPhoneNumber());
                while (needed != null)
                {
                    string? input = needed switch
                    {
                        "verification_code" => await onCodeRequired(),
                        "password" => await onPasswordRequired(),
                        "name" => onNameRequired != null
                            ? await onNameRequired()
                            : throw new NotSupportedException("Требуется ввод имени (регистрация не поддерживается)."),
                        "email" => onEmailRequired != null
                            ? await onEmailRequired()
                            : throw new NotSupportedException("Требуется ввод Email."),
                        "email_verification_code" => onEmailCodeRequired != null
                            ? await onEmailCodeRequired()
                            : throw new NotSupportedException("Требуется код подтверждения Email."),
                        _ => throw new NotSupportedException($"Неподдерживаемый шаг авторизации: {needed}")
                    };
                        
                    // Нажатие отмены
                    if (string.IsNullOrWhiteSpace(input))
                    {
                        await ResetClientAsync(deleteSession: false);
                        return false;
                    }

                    needed = await _client.Login(input.Trim());
                }

                return true;
            }
            catch
            {
                await ResetClientAsync(deleteSession: true);
                throw;
            }
        }

        /// <summary>
        /// Найти нужный чат (пользователя)
        /// </summary>
        /// <param name="query"></param>
        /// <returns></returns>
        private async Task<InputPeer?> FindPeerAsync(string query)
        {
            if (query.Equals("Избранное", StringComparison.OrdinalIgnoreCase)) return InputPeer.Self;

            Messages_Dialogs? dialogs = await _client!.Messages_GetAllDialogs();
            foreach (ChatBase? chat in dialogs.chats.Values)
            {
                bool titleMatch = chat.Title?.Contains(query, StringComparison.OrdinalIgnoreCase) == true;
                bool userMatch = chat is Channel ch && string.Equals(ch.username, query, StringComparison.OrdinalIgnoreCase);

                if (titleMatch || userMatch) return chat;
            }

            return null;
        }
        /// <summary>
        /// Составление списка музыки
        /// </summary>
        /// <param name="chatNameOrUsername"></param>
        /// <param name="limit"></param>
        /// <returns></returns>
        /// <exception cref="InvalidOperationException"></exception>
        /// <exception cref="KeyNotFoundException"></exception>
        public async Task<List<AudioTrack>> GetMusicFromChatAsync(string chatNameOrUsername, int limit = 50)
        {
            if (_client == null) throw new InvalidOperationException("Клиент не авторизован.");

            InputPeer? peer = await FindPeerAsync(chatNameOrUsername);
            if (peer == null)
            {
                throw new KeyNotFoundException($"Чат «{chatNameOrUsername}» не найден.");
            }

            Messages_MessagesBase searchResult = await _client.Messages_Search(
                peer: peer,
                q: "",
                filter: new InputMessagesFilterMusic(),
                limit: limit
            );

            List<AudioTrack> tracks = new List<AudioTrack>();
            foreach (MessageBase? msgBase in searchResult.Messages)
            {
                if (msgBase is Message { media: MessageMediaDocument { document: Document doc } })
                {
                    DocumentAttributeAudio? audio = doc.attributes.OfType<DocumentAttributeAudio>().FirstOrDefault();
                    if (audio != null)
                    {
                        tracks.Add(new AudioTrack
                        {
                            Title = string.IsNullOrWhiteSpace(audio.title) ? doc.Filename : audio.title,
                            Performer = string.IsNullOrWhiteSpace(audio.performer) ? "Неизвестен" : audio.performer,
                            DurationFormatted = TimeSpan.FromSeconds(audio.duration).ToString(@"mm\:ss"),
                            TelegramDocument = doc
                        });
                    }
                }
            }

            return tracks;
        }
    }
}
