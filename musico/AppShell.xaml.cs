namespace musico
{
    public partial class AppShell : Shell
    {
        public AppShell()
        {
            InitializeComponent();
            Routing.RegisterRoute(nameof(TracksMenuPage), typeof(TracksMenuPage));
        }
    }
}
