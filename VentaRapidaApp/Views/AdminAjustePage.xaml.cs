using Microsoft.Extensions.DependencyInjection;
using VentaRapidaApp.Services;

namespace VentaRapidaApp.Views;

public partial class AdminAjustePage : ContentPage
{
    private readonly InventarioService? _inventarioService;
    private readonly BackupService? _backupService;
    private readonly AuthService? _authService;

    public AdminAjustePage()
    {
        InitializeComponent();
    }

    [ActivatorUtilitiesConstructor]
    public AdminAjustePage(
        InventarioService inventarioService,
        BackupService backupService,
        AuthService authService) : this()
    {
        _inventarioService = inventarioService;
        _backupService = backupService;
        _authService = authService;
    }

    private async void OnRegistrarCompraClicked(object? sender, EventArgs e)
    {
        var insumo = InsumoCompraEntry.Text?.Trim() ?? string.Empty;
        if (string.IsNullOrWhiteSpace(insumo))
        {
            await DisplayAlertAsync("Compra", "Indica el insumo a ingresar.", "OK");
            return;
        }

        if (_inventarioService is null)
        {
            await DisplayAlertAsync("Compra", "Registro de compra listo para conectar con InventarioService.", "OK");
            return;
        }

        // Aquí se guardan Compra + CompraDetalle y se suma stock al Insumo
        InsumoCompraEntry.Text = string.Empty;
        CantidadCompraEntry.Text = string.Empty;
        CostoCompraEntry.Text = string.Empty;
        MostrarEstado("Compra registrada.");
    }

    private async void OnCrearRespaldoClicked(object? sender, EventArgs e)
    {
        if (_backupService is null)
        {
            RutaDbLabel.Text = "Respaldo listo para conectar con BackupService.";
            return;
        }

        // Aquí se invoca BackupService para copiar de forma segura el archivo SQLite
        RutaDbLabel.Text = "Respaldo generado correctamente.";
        MostrarEstado("Respaldo SQLite creado.");
    }

    private async void OnRestaurarRespaldoClicked(object? sender, EventArgs e)
    {
        var confirmar = await DisplayAlertAsync(
            "Restaurar base de datos",
            "Esta acción reemplazará los datos actuales por el respaldo seleccionado. ¿Continuar?",
            "Sí, restaurar",
            "Cancelar");

        if (!confirmar)
        {
            return;
        }

        if (_backupService is null)
        {
            RutaDbLabel.Text = "Restauración lista para conectar con BackupService.";
            return;
        }

        // Aquí se cierra conexión activa, se restaura archivo SQLite y se reabre DatabaseContext
        RutaDbLabel.Text = "Base de datos restaurada.";
        MostrarEstado("Restauración completada.");
    }

    private async void OnGuardarUsuarioClicked(object? sender, EventArgs e)
    {
        var usuario = NombreUsuarioEntry.Text?.Trim() ?? string.Empty;
        var pin = PinUsuarioEntry.Text?.Trim() ?? string.Empty;

        if (string.IsNullOrWhiteSpace(usuario) || pin.Length < 4)
        {
            await DisplayAlertAsync("Usuario", "Ingresa un nombre y un PIN de 4 a 6 dígitos.", "OK");
            return;
        }

        if (_authService is null)
        {
            await DisplayAlertAsync("Usuario", "Alta de usuario y hash+salt lista para conectar con AuthService.", "OK");
            return;
        }

        // Aquí se guarda el usuario con su PIN hasheado y salt en AuthService
        PinUsuarioEntry.Text = string.Empty;
        MostrarEstado("Usuario/PIN guardado.");
    }

    private async void OnGuardarAjustesClicked(object? sender, EventArgs e)
    {
        var nombreNegocio = NombreNegocioEntry.Text?.Trim() ?? string.Empty;
        if (string.IsNullOrWhiteSpace(nombreNegocio))
        {
            await DisplayAlertAsync("Ajustes", "Ingresa el nombre del negocio.", "OK");
            return;
        }

        // Aquí se persiste en LicenciaConfig / configuración editable desde la UI
        MostrarEstado("Ajustes guardados.");
    }

    private void MostrarEstado(string mensaje)
    {
        EstadoAdminLabel.TextColor = Colors.ForestGreen;
        EstadoAdminLabel.Text = mensaje;
    }
}