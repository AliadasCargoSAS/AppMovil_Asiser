namespace AsiserApp
{
    public partial class App : Application
    {
        private readonly AppShell _shell;

        public App(AppShell shell)
        {
            InitializeComponent();

            // Fechas y horas en formato de Colombia.
            var cultura = new System.Globalization.CultureInfo("es-CO");
            System.Globalization.CultureInfo.DefaultThreadCurrentCulture = cultura;
            System.Globalization.CultureInfo.DefaultThreadCurrentUICulture = cultura;
            System.Globalization.CultureInfo.CurrentCulture = cultura;
            System.Globalization.CultureInfo.CurrentUICulture = cultura;

            // La identidad de marca está diseñada sobre fondo claro; el modo oscuro se definirá después.
            UserAppTheme = AppTheme.Light;
            _shell = shell;
        }

        protected override Window CreateWindow(IActivationState? activationState)
        {
            return new Window(_shell) { Title = "Aliadas Cargo" };
        }
    }
}
