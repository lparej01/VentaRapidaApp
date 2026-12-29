using Microsoft.Extensions.DependencyInjection;
using VentaRapidaApp.Services;

namespace VentaRapidaApp.Views;

/* Esta pantalla está pensada para operar rápido en horas pico y turnos nocturnos:
*elegir categoría y plato, sumar complementos o descuentos, dejar pedidos pendientes,
*cobrar (pidiendo referencia solo si el método no es efectivo) y anular ventas si hace falta.*/
public partial class PosPage : ContentPage
{
    private readonly VentaService? _ventaService;

    public PosPage()
    {
        InitializeComponent();
        MetodoPagoPicker.SelectedIndex = 0; // Efectivo por defecto
    }

    [ActivatorUtilitiesConstructor]
    public PosPage(VentaService ventaService) : this()
    {
        _ventaService = ventaService;
    }

    private void OnMetodoPagoChanged(object? sender, EventArgs e)
    {
        var metodo = MetodoPagoPicker.SelectedItem?.ToString() ?? "Efectivo";
        var requiereReferencia = !string.Equals(metodo, "Efectivo", StringComparison.OrdinalIgnoreCase);

        ReferenciaPagoEntry.IsVisible = requiereReferencia;
        if (!requiereReferencia)
        {
            ReferenciaPagoEntry.Text = string.Empty;
        }
    }

    private async void OnCategoriaClicked(object? sender, EventArgs e)
    {
        await DisplayAlertAsync("Categoría", "Aquí filtraremos los platos por categoría.", "OK");
    }

    private async void OnAgregarProductoClicked(object? sender, EventArgs e)
    {
        await DisplayAlertAsync("Pedido", "Aquí sumaremos el plato al pedido actual.", "OK");
    }

    private async void OnVerPendientesClicked(object? sender, EventArgs e)
    {
        await DisplayAlertAsync("Pedidos Pendientes", "Aquí abriremos los pedidos guardados como pendientes.", "OK");
    }

    private async void OnIrATurnoClicked(object? sender, EventArgs e)
    {
        if (Shell.Current is not null)
        {
            await Shell.Current.GoToAsync("//turno");
            return;
        }

        await Navigation.PushAsync(new TurnoVivoPage());
    }

    private void OnLimpiarPedidoClicked(object? sender, EventArgs e)
    {
        PedidoActualCollectionView.ItemsSource = null;
        ReferenciaPagoEntry.Text = string.Empty;
        PedidoTituloLabel.Text = "Pedido actual (0 ítems)";
        TotalPedidoLabel.Text = "Total: $0.00";
    }

    private async void OnGuardarPendienteClicked(object? sender, EventArgs e)
    {
        if (_ventaService is null)
        {
            await DisplayAlertAsync("Pendiente", "Guardado pendiente listo para conectar con VentaService.", "OK");
            return;
        }

        // Aquí se guarda como pedido pendiente sin descontar stock todavía
    }

    private async void OnCobrarClicked(object? sender, EventArgs e)
    {
        var metodo = MetodoPagoPicker.SelectedItem?.ToString() ?? "Efectivo";
        var requiereReferencia = !string.Equals(metodo, "Efectivo", StringComparison.OrdinalIgnoreCase);
        var referencia = ReferenciaPagoEntry.Text?.Trim() ?? string.Empty;

        if (requiereReferencia && string.IsNullOrWhiteSpace(referencia))
        {
            await DisplayAlertAsync("Referencia requerida", $"Ingresa el número de referencia para {metodo}.", "OK");
            return;
        }

        if (_ventaService is null)
        {
            await DisplayAlertAsync("Cobro", $"Cobro en {metodo} listo para conectar con VentaService.", "OK");
            return;
        }

        // Aquí se confirma el cobro, se descuenta el stock por receta y se registra en el turno
    }
}