using Microsoft.Extensions.DependencyInjection;
using VentaRapidaApp.Services;

namespace VentaRapidaApp.Views;

public partial class LoginPage : ContentPage
{
    private readonly AuthService? _authService;
    private bool _autenticando;

    public LoginPage()
    {
        InitializeComponent();
    }

    [ActivatorUtilitiesConstructor]
    public LoginPage(AuthService authService) : this()
    {
        _authService = authService;
    }

    protected override async void OnAppearing()
    {
        base.OnAppearing();
        EstadoLabel.Text = string.Empty;

        if (_authService is not null)
        {
            try
            {
                AyudaInicialLabel.IsVisible = await _authService.UsaPinInicialPorDefectoAsync();
            }
            catch
            {
                AyudaInicialLabel.IsVisible = false;
            }
        }

        PinEntry.Focus();
    }

    private async void OnEntrarClicked(object? sender, EventArgs e)
    {
        if (_autenticando)
        {
            return;
        }

        EstadoLabel.Text = string.Empty;
        var pin = PinEntry.Text?.Trim() ?? string.Empty;

        if (!AuthService.EsPinValido(pin))
        {
            EstadoLabel.Text = "Ingrese un PIN numérico válido de 4 a 6 dígitos.";
            return;
        }

        if (_authService is null)
        {
            await DisplayAlertAsync("Aviso", "Servicio de autenticación aún no conectado.", "OK");
            return;
        }

        _autenticando = true;
        EntrarButton.IsEnabled = false;
        CargandoIndicator.IsVisible = true;
        CargandoIndicator.IsRunning = true;

        try
        {
            var resultado = await _authService.LoginConPinAsync(pin);
            PinEntry.Text = string.Empty;

            if (!resultado.Exito)
            {
                EstadoLabel.Text = resultado.Mensaje;
                PinEntry.Focus();
                return;
            }

            if (Shell.Current is not null)
            {
                await Shell.Current.GoToAsync("//pos");
            }
        }
        catch (Exception ex)
        {
            EstadoLabel.Text = $"Error al iniciar sesión: {ex.Message}";
        }
        finally
        {
            CargandoIndicator.IsRunning = false;
            CargandoIndicator.IsVisible = false;
            EntrarButton.IsEnabled = true;
            _autenticando = false;
        }
    }
}
