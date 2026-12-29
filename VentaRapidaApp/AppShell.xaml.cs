using Microsoft.Extensions.DependencyInjection;
using VentaRapidaApp.Services;

namespace VentaRapidaApp;

public partial class AppShell : Shell
{
    private readonly AuthService? _authService;

    public AppShell()
    {
        InitializeComponent();
    }

    [ActivatorUtilitiesConstructor]
    public AppShell(AuthService authService) : this()
    {
        _authService = authService;
        _authService.SesionCambiada += OnSesionCambiada;
        ActualizarEstadoSesion();
    }

    private void OnSesionCambiada()
    {
        if (MainThread.IsMainThread)
        {
            ActualizarEstadoSesion();
            return;
        }

        MainThread.BeginInvokeOnMainThread(ActualizarEstadoSesion);
    }

    private void ActualizarEstadoSesion()
    {
        if (_authService is null || !_authService.EstaAutenticado)
        {
            FlyoutBehavior = FlyoutBehavior.Disabled;
            Shell.SetFlyoutItemIsVisible(PosItem, false);
            Shell.SetFlyoutItemIsVisible(TurnoItem, false);
            Shell.SetFlyoutItemIsVisible(CierreItem, false);
            Shell.SetFlyoutItemIsVisible(CatalogoItem, false);
            Shell.SetFlyoutItemIsVisible(AdminItem, false);
            UsuarioHeaderLabel.Text = "Sin sesión activa";
            RolHeaderLabel.Text = string.Empty;
            return;
        }

        FlyoutBehavior = FlyoutBehavior.Flyout;
        Shell.SetFlyoutItemIsVisible(PosItem, true);
        Shell.SetFlyoutItemIsVisible(TurnoItem, true);
        Shell.SetFlyoutItemIsVisible(CierreItem, true);
        Shell.SetFlyoutItemIsVisible(CatalogoItem, _authService.EsAdministrador);
        Shell.SetFlyoutItemIsVisible(AdminItem, _authService.EsAdministrador);

        UsuarioHeaderLabel.Text = _authService.UsuarioActual?.Nombre ?? "Usuario";
        RolHeaderLabel.Text = _authService.UsuarioActual?.Rol ?? string.Empty;
    }

    private async void OnCerrarSesionClicked(object? sender, EventArgs e)
    {
        FlyoutIsPresented = false;
        _authService?.Logout();
        await GoToAsync("//login");
    }
}
