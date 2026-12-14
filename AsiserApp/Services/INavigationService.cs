namespace AsiserApp.Services;

public interface INavigationService
{
    Task IrAAsync(string ruta, bool animar = true);
    Task VolverAsync();
}

public class NavigationService : INavigationService
{
    public Task IrAAsync(string ruta, bool animar = true) => Shell.Current.GoToAsync(ruta, animar);

    public Task VolverAsync() => Shell.Current.GoToAsync("..");
}
