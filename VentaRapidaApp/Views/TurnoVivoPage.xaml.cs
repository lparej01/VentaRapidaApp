using Microsoft.Extensions.DependencyInjection;
using System.Globalization;
using VentaRapidaApp.Services;

namespace VentaRapidaApp.Views;

public class GastoListadoItem
{
    public int Id { get; set; }
    public string Concepto { get; set; } = string.Empty;
    public decimal Monto { get; set; }
    public string MetodoPago { get; set; } = "Efectivo";
    public DateTime FechaRegistro { get; set; }
    public string Detalle => $"{MetodoPago}  •  {FechaRegistro:dd/MM HH:mm}";
    public string MontoTexto => $"${Monto:N2}";
}

public partial class TurnoVivoPage : ContentPage
{
    private readonly CajaService? _cajaService;
    private readonly AuthService? _authService;
    private int? _turnoAbiertoId;

    public TurnoVivoPage()
    {
        InitializeComponent();
        MetodoPagoGastoPicker.SelectedIndex = 0;
    }

    [ActivatorUtilitiesConstructor]
    public TurnoVivoPage(CajaService cajaService, AuthService authService) : this()
    {
        _cajaService = cajaService;
        _authService = authService;
    }

    protected override async void OnAppearing()
    {
        base.OnAppearing();
        await CargarEstadoTurnoAsync();
    }

    private async Task CargarEstadoTurnoAsync()
    {
        if (_cajaService is null)
        {
            return;
        }

        try
        {
            var turno = await _cajaService.ObtenerTurnoAbiertoAsync();
            if (turno is null)
            {
                _turnoAbiertoId = null;
                PanelAbrirTurno.IsVisible = true;
                PanelTurnoActivo.IsVisible = false;
                return;
            }

            var resumen = await _cajaService.ObtenerResumenTurnoAsync(turno.Id);
            if (resumen is null)
            {
                PanelAbrirTurno.IsVisible = true;
                PanelTurnoActivo.IsVisible = false;
                return;
            }

            _turnoAbiertoId = turno.Id;
            PanelAbrirTurno.IsVisible = false;
            PanelTurnoActivo.IsVisible = true;

            EstadoTurnoLabel.Text = $"Turno #{turno.Id} — Abierto";
            DetalleAperturaLabel.Text = $"Responsable: {turno.NombreUsuario}  •  Apertura: {turno.FechaApertura:dd/MM/yyyy HH:mm}";
            FondoInicialLabel.Text = $"Fondo inicial: ${turno.MontoInicial:N2}";
            VentasTurnoLabel.Text = $"Ventas cobradas ({resumen.CantidadVentasCobradas}): ${resumen.TotalVentasCobradas:N2}";
            DesgloseVentasLabel.Text = $"Efectivo: ${resumen.VentasEfectivo:N2}  |  Otros métodos: ${resumen.VentasOtrosMetodos:N2}";
            PendientesTurnoLabel.Text = $"Pedidos pendientes: {resumen.CantidadPendientes}";
            GastosTurnoLabel.Text = $"Gastos operativos: ${resumen.TotalGastos:N2}";
            EfectivoEsperadoLabel.Text = $"Efectivo esperado en caja: ${resumen.EfectivoEsperado:N2}";

            GastosCollectionView.ItemsSource = resumen.Gastos.Select(g => new GastoListadoItem
            {
                Id = g.Id,
                Concepto = g.Concepto,
                Monto = g.Monto,
                MetodoPago = g.MetodoPago,
                FechaRegistro = g.FechaRegistro
            }).ToList();
        }
        catch (Exception ex)
        {
            MostrarEstado($"Error al cargar turno: {ex.Message}", esError: true);
        }
    }

    private async void OnAbrirTurnoClicked(object? sender, EventArgs e)
    {
        if (_cajaService is null)
        {
            return;
        }

        if (!TryParseDecimal(MontoInicialEntry.Text, out var montoInicial) || montoInicial < 0)
        {
            MostrarEstado("Ingresa un fondo inicial válido (0 o mayor).", esError: true);
            return;
        }

        var usuarioId = _authService?.UsuarioActual?.Id ?? 1;
        var nombre = _authService?.UsuarioActual?.Nombre ?? "Usuario";

        var res = await _cajaService.AbrirTurnoAsync(montoInicial, usuarioId, nombre);
        MostrarEstado(res.Mensaje, !res.Exito);
        if (res.Exito)
        {
            await CargarEstadoTurnoAsync();
        }
    }

    private async void OnRegistrarGastoClicked(object? sender, EventArgs e)
    {
        if (_cajaService is null || !_turnoAbiertoId.HasValue)
        {
            MostrarEstado("Debes abrir un turno primero.", esError: true);
            return;
        }

        if (!TryParseDecimal(MontoGastoEntry.Text, out var monto) || monto <= 0)
        {
            MostrarEstado("Ingresa un monto válido mayor a 0.", esError: true);
            return;
        }

        var metodo = MetodoPagoGastoPicker.SelectedItem?.ToString() ?? "Efectivo";
        var usuarioId = _authService?.UsuarioActual?.Id ?? 1;

        var res = await _cajaService.RegistrarGastoAsync(
            _turnoAbiertoId.Value,
            usuarioId,
            ConceptoGastoEntry.Text ?? string.Empty,
            monto,
            metodo);

        MostrarEstado(res.Mensaje, !res.Exito);
        if (res.Exito)
        {
            ConceptoGastoEntry.Text = string.Empty;
            MontoGastoEntry.Text = string.Empty;
            MetodoPagoGastoPicker.SelectedIndex = 0;
            await CargarEstadoTurnoAsync();
        }
    }

    private async void OnEliminarGastoClicked(object? sender, EventArgs e)
    {
        if (_cajaService is null || (sender as Button)?.CommandParameter is not GastoListadoItem gasto)
        {
            return;
        }

        var confirmar = await DisplayAlertAsync(
            "Eliminar gasto",
            $"¿Quitar \"{gasto.Concepto}\" (${gasto.Monto:N2})?",
            "Sí, quitar",
            "Cancelar");

        if (!confirmar)
        {
            return;
        }

        var res = await _cajaService.EliminarGastoAsync(gasto.Id);
        MostrarEstado(res.Mensaje, !res.Exito);
        await CargarEstadoTurnoAsync();
    }

    private async void OnActualizarClicked(object? sender, EventArgs e)
    {
        await CargarEstadoTurnoAsync();
    }

    private async void OnIrAPosClicked(object? sender, EventArgs e)
    {
        if (Shell.Current is not null)
        {
            await Shell.Current.GoToAsync("//pos");
        }
    }

    private async void OnIrACierreClicked(object? sender, EventArgs e)
    {
        if (Shell.Current is not null)
        {
            await Shell.Current.GoToAsync("//cierre");
            return;
        }

        await Navigation.PushAsync(new CierreCajaPage());
    }

    private void MostrarEstado(string mensaje, bool esError = false)
    {
        EstadoMensajeLabel.IsVisible = !string.IsNullOrWhiteSpace(mensaje);
        EstadoMensajeLabel.TextColor = esError ? Colors.IndianRed : Colors.ForestGreen;
        EstadoMensajeLabel.Text = mensaje;
    }

    private static bool TryParseDecimal(string? texto, out decimal valor)
    {
        var limpio = (texto ?? string.Empty).Trim().Replace(',', '.');
        return decimal.TryParse(limpio, NumberStyles.Any, CultureInfo.InvariantCulture, out valor);
    }
}
