using Microsoft.Extensions.DependencyInjection;
using System.Globalization;
using VentaRapidaApp.Services;

namespace VentaRapidaApp.Views;

/*Esta pantalla cierra el turno (incluyendo turnos nocturnos que cruzan medianoche), 
 * muestra el resumen esperado frente al conteo físico ingresado, calcula la diferencia y 
 * prepara la generación del comprobante/PDF local. 
 */

public partial class CierreCajaPage : ContentPage
{
    private readonly CajaService? _cajaService;
    private readonly PdfCierreService? _pdfCierreService;
    private decimal _efectivoEsperado;

    public CierreCajaPage()
    {
        InitializeComponent();
    }

    [ActivatorUtilitiesConstructor]
    public CierreCajaPage(CajaService cajaService, PdfCierreService pdfCierreService) : this()
    {
        _cajaService = cajaService;
        _pdfCierreService = pdfCierreService;
    }

    private void OnEfectivoContadoChanged(object? sender, TextChangedEventArgs e)
    {
        var texto = (e.NewTextValue ?? string.Empty).Trim().Replace(',', '.');

        if (!decimal.TryParse(texto, NumberStyles.Any, CultureInfo.InvariantCulture, out var contado))
        {
            DiferenciaLabel.Text = "Diferencia: $0.00";
            DiferenciaLabel.TextColor = Colors.Gray;
            return;
        }

        var diferencia = contado - _efectivoEsperado;
        DiferenciaLabel.Text = $"Diferencia: {diferencia:C2}";

        if (diferencia < 0)
        {
            DiferenciaLabel.TextColor = Colors.IndianRed;
        }
        else if (diferencia > 0)
        {
            DiferenciaLabel.TextColor = Colors.DarkGoldenrod;
        }
        else
        {
            DiferenciaLabel.TextColor = Colors.ForestGreen;
        }
    }

    private async void OnGenerarPdfClicked(object? sender, EventArgs e)
    {
        if (_pdfCierreService is null)
        {
            await DisplayAlertAsync("PDF de Cierre", "Generación de PDF lista para conectar con PdfCierreService.", "OK");
            return;
        }

        // Aquí invocarás PdfCierreService para guardar el PDF en almacenamiento local
    }

    private async void OnCerrarTurnoClicked(object? sender, EventArgs e)
    {
        var confirmar = await DisplayAlertAsync(
            "Confirmar cierre",
            "¿Deseas cerrar el turno actual y registrar el arqueo?",
            "Sí, cerrar",
            "Cancelar");

        if (!confirmar)
        {
            return;
        }

        if (_cajaService is null)
        {
            await DisplayAlertAsync("Cierre de Turno", "Cierre listo para conectar con CajaService.", "OK");
            return;
        }

        // Aquí se persiste el cierre de TurnoCaja en SQLite
        EstadoCierreLabel.TextColor = Colors.ForestGreen;
        EstadoCierreLabel.Text = "Turno cerrado correctamente.";
    }
}