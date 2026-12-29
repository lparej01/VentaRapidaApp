using VentaRapidaApp.Services;

namespace VentaRapidaApp.Views;
/* pantalla de forma clara para que puedas gestionar categorías, 
 * platos/productos, complementos, modificadores, insumos y recetas, 
 * además de permitir configurar desde la UI (en vez de dejar fijo en código) 
 * lo que el negocio necesite ajustar.*/
public partial class CatalogoInventarioPage : ContentPage
{
    private readonly InventarioService? _inventarioService;
    private string _seccionActual = "Catalogo";

    public CatalogoInventarioPage()
    {
        InitializeComponent();
    }

    public CatalogoInventarioPage(InventarioService inventarioService) : this()
    {
        _inventarioService = inventarioService;
    }

    private void OnSeccionCatalogoClicked(object? sender, EventArgs e)
    {
        _seccionActual = "Catalogo";
        SeccionActivaLabel.Text = "Sección activa: Platos y Categorías";
        NombreItemEntry.Placeholder = "Nombre del plato o categoría";
        PrecioOCantidadEntry.Placeholder = "Precio de venta";
        CategoriaOUnidadEntry.Placeholder = "Categoría";
    }

    private void OnSeccionInventarioClicked(object? sender, EventArgs e)
    {
        _seccionActual = "Inventario";
        SeccionActivaLabel.Text = "Sección activa: Insumos y Recetas";
        NombreItemEntry.Placeholder = "Nombre del insumo";
        PrecioOCantidadEntry.Placeholder = "Stock inicial / cantidad";
        CategoriaOUnidadEntry.Placeholder = "Unidad (ej. kg, g, und)";
    }

    private void OnSeccionExtrasClicked(object? sender, EventArgs e)
    {
        _seccionActual = "Extras";
        SeccionActivaLabel.Text = "Sección activa: Complementos y Modificadores";
        NombreItemEntry.Placeholder = "Nombre del complemento o modificador";
        PrecioOCantidadEntry.Placeholder = "Precio adicional";
        CategoriaOUnidadEntry.Placeholder = "Tipo / grupo";
    }

    private async void OnGuardarItemClicked(object? sender, EventArgs e)
    {
        EstadoCatalogoLabel.Text = string.Empty;
        var nombre = NombreItemEntry.Text?.Trim() ?? string.Empty;

        if (string.IsNullOrWhiteSpace(nombre))
        {
            EstadoCatalogoLabel.TextColor = Colors.IndianRed;
            EstadoCatalogoLabel.Text = "Debe ingresar un nombre.";
            return;
        }

        if (_inventarioService is null)
        {
            await DisplayAlertAsync("Aviso", $"Guardado pendiente de conectar con InventarioService ({_seccionActual}).", "OK");
            return;
        }

        // Aquí conectarás el guardado según _seccionActual contra InventarioService
        NombreItemEntry.Text = string.Empty;
        PrecioOCantidadEntry.Text = string.Empty;
        CategoriaOUnidadEntry.Text = string.Empty;
        EstadoCatalogoLabel.TextColor = Colors.ForestGreen;
        EstadoCatalogoLabel.Text = "Registro listo para procesar.";
    }
}