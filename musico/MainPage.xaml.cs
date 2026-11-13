//using Android.Content.Res;
using Microsoft.Maui.ApplicationModel;
using Microsoft.Maui.Controls;
using Microsoft.Maui.Storage;
using System.Collections.ObjectModel;
using musico.Services;
using System.Threading.Tasks;
//using Plugin.Maui.Audio;
//using static Android.Icu.Text.CaseMap;

namespace musico
{
    public partial class MainPage : ContentPage
    {
        private readonly TelegramMusicService _tgService;
        private bool _isBusy;

        public MainPage()
        {
            InitializeComponent();
            _tgService = new TelegramMusicService(apiId: 39059212, apiHash: "9f740f49224d556980cbd134399204ff");
        }
        private async Task InitializeAndLoadAsync()
        {
            try
            {
                bool isLogged = await _tgService.LoginAsync
               (
                   EnterPhoneNumber: () => DisplayPromptAsync(
                       "Вход",
                       "Введите номер телефона (+7...):",
                       keyboard: Keyboard.Telephone),

                   onCodeRequired: () => DisplayPromptAsync(
                       "Подтверждение",
                       "Введите код из Telegram:",
                       keyboard: Keyboard.Numeric),

                   onPasswordRequired: () => DisplayPromptAsync(
                       "2FA",
                       "Введите облачный пароль:"),

                   onNameRequired: () => DisplayPromptAsync(
                       "Регистрация",
                       "Введите ваше имя:"),

                   onEmailRequired: () => DisplayPromptAsync(
                       "Привязка почты",
                       "Введите ваш Email:",
                       keyboard: Keyboard.Email),

                   onEmailCodeRequired: () => DisplayPromptAsync(
                       "Подтверждение почты",
                       "Введите код из письма:",
                       keyboard: Keyboard.Numeric)
               );

                if (!isLogged) return;


                var navigationParameter = new Dictionary<string, object>
                {
                    { "ClientTgService", _tgService }
                };

                await Shell.Current.GoToAsync(nameof(TracksMenuPage), navigationParameter);
            }
            catch (TL.RpcException rpcEx)
            {
                // Отображение точной ошибки
                await DisplayAlert("Ошибка Telegram API", $"{rpcEx.Message} (Код: {rpcEx.Code})", "ОК");
            }
            catch (Exception ex)
            {
                await DisplayAlert("Ошибка", ex.Message, "ОК");
            }
        }
        /// <summary>
        /// Нажатие кнопки авторизации. Когда нажали, блокируем её, 
        /// чтобы не создавать мусор в виде клиентов-объектов
        /// </summary>
        /// <param name="sender"></param>
        /// <param name="e"></param>
        private async void OnSingInClicked(object? sender, EventArgs e)
        {
            if (_isBusy) return; // Игнорируем повторные нажатия

            try
            {
                _isBusy = true;
                await InitializeAndLoadAsync();
            }
            finally
            {
                _isBusy = false;
            }
        }
    }
}
