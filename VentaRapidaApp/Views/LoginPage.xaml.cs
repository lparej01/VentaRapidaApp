using VentaRapidaApp.Services;

namespace VentaRapidaApp.Views;

public partial class LoginPage : ContentPage
{
    private readonly AuthService? _authService;

    public LoginPage()
    {
        InitializeComponent();
    }

    public LoginPage(AuthService authService) : this()
    {
        _authService = authService;
    }

    private async void OnEntrarClicked(object? sender, EventArgs e)
    {
        EstadoLabel.Text = string.Empty;
        var pin = PinEntry.Text?.Trim() ?? string.Empty;

        if (pin.Length < 4)
        {
            EstadoLabel.Text = "Ingrese un PIN válido de 4 a 6 dígitos.";
            return;
        }

        if (_authService is null)
        {
            await DisplayAlertAsync("Aviso", "Servicio de autenticación aún no conectado.", "OK");
            return;
        }

        // Aquí conectarás la validación del PIN contra AuthService
        PinEntry.Text = string.Empty;
    }
}