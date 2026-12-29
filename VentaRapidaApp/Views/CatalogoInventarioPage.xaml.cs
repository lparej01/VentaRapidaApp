using Microsoft.Extensions.DependencyInjection;
using System.Globalization;
using VentaRapidaApp.Models;
using VentaRapidaApp.Services;

namespace VentaRapidaApp.Views;

public class CategoriaListadoItem
{
    public int Id { get; set; }
    public string Nombre { get; set; } = string.Empty;
    public int Orden { get; set; }
    public bool Activa { get; set; }
    public string Resumen => $"Orden: {Orden}  •  {(Activa ? "Activa" : "Inactiva")}";
    public string TextoAccionEstado => Activa ? "Desactivar" : "Activar";
}

public class InsumoListadoItem
{
    public int Id { get; set; }
    public string Nombre { get; set; } = string.Empty;
    public string UnidadMedida { get; set; } = string.Empty;
    public decimal StockActual { get; set; }
    public decimal StockMinimo { get; set; }
    public decimal CostoUnitario { get; set; }
    public bool StockBajo => StockMinimo > 0 && StockActual <= StockMinimo;
    public Color ColorStock => StockBajo ? Colors.IndianRed : Colors.Gray;
    public string Detalle =>
        $"Stock: {StockActual:0.##} {UnidadMedida}  •  Mín: {StockMinimo:0.##}  •  Costo: ${CostoUnitario:N2}";
}

public class ExtraListadoItem
{
    public string Tipo { get; set; } = string.Empty;
    public string Nombre { get; set; } = string.Empty;
    public string Detalle { get; set; } = string.Empty;
}

public partial class CatalogoInventarioPage : ContentPage
{
    private readonly InventarioService? _inventarioService;

    private string _seccionActual = "Categorias";
    private int? _categoriaEditandoId;
    private int? _productoEditandoId;
    private int? _insumoEditandoId;

    private List<Categoria> _categoriasActivas = [];
    private List<Producto> _productos = [];
    private List<Insumo> _insumos = [];

    public CatalogoInventarioPage()
    {
        InitializeComponent();
        TipoExtraPicker.SelectedIndex = 0;
        ActualizarTabsVisuales();
    }

    [ActivatorUtilitiesConstructor]
    public CatalogoInventarioPage(InventarioService inventarioService) : this()
    {
        _inventarioService = inventarioService;
    }

    protected override async void OnAppearing()
    {
        base.OnAppearing();
        await CargarTodoAsync();
    }

    private async Task CargarTodoAsync()
    {
        if (_inventarioService is null)
        {
            return;
        }

        try
        {
            await _inventarioService.EnsureSeedAsync();

            var todasCategorias = await _inventarioService.ObtenerCategoriasAsync(soloActivas: false);
            _categoriasActivas = todasCategorias.Where(c => c.Activa).ToList();

            CategoriasCollectionView.ItemsSource = todasCategorias.Select(c => new CategoriaListadoItem
            {
                Id = c.Id,
                Nombre = c.Nombre,
                Orden = c.Orden,
                Activa = c.Activa
            }).ToList();

            var catSeleccionadaId = (CategoriaPlatoPicker.SelectedItem as Categoria)?.Id;
            CategoriaPlatoPicker.ItemsSource = _categoriasActivas;
            if (_categoriasActivas.Count > 0)
            {
                var idx = catSeleccionadaId.HasValue
                    ? _categoriasActivas.FindIndex(c => c.Id == catSeleccionadaId.Value)
                    : 0;
                CategoriaPlatoPicker.SelectedIndex = idx >= 0 ? idx : 0;
            }

            var productosConCat = await _inventarioService.ObtenerProductosConCategoriaAsync();
            PlatosCollectionView.ItemsSource = productosConCat;

            _productos = await _inventarioService.ObtenerProductosAsync();
            var prodRecetaId = (ProductoRecetaPicker.SelectedItem as Producto)?.Id;
            ProductoRecetaPicker.ItemsSource = _productos;
            if (_productos.Count > 0)
            {
                var idxProd = prodRecetaId.HasValue
                    ? _productos.FindIndex(p => p.Id == prodRecetaId.Value)
                    : 0;
                ProductoRecetaPicker.SelectedIndex = idxProd >= 0 ? idxProd : 0;
            }

            _insumos = await _inventarioService.ObtenerInsumosAsync(soloActivos: false);
            InsumosCollectionView.ItemsSource = _insumos.Select(i => new InsumoListadoItem
            {
                Id = i.Id,
                Nombre = i.Nombre,
                UnidadMedida = i.UnidadMedida,
                StockActual = i.StockActual,
                StockMinimo = i.StockMinimo,
                CostoUnitario = i.CostoUnitario
            }).ToList();

            InsumoRecetaPicker.ItemsSource = _insumos;
            InsumoExtraPicker.ItemsSource = _insumos;

            await CargarRecetaSeleccionadaAsync();
            await CargarExtrasAsync();
        }
        catch (Exception ex)
        {
            MostrarEstado($"Error al cargar catálogo: {ex.Message}", esError: true);
        }
    }

    private async Task CargarExtrasAsync()
    {
        if (_inventarioService is null)
        {
            return;
        }

        var complementos = await _inventarioService.ObtenerComplementosAsync();
        var modificadores = await _inventarioService.ObtenerModificadoresAsync();

        var lista = new List<ExtraListadoItem>();
        lista.AddRange(complementos.Select(c => new ExtraListadoItem
        {
            Tipo = "Complemento",
            Nombre = c.Nombre,
            Detalle = $"Complemento  •  {c.PrecioTexto}"
        }));
        lista.AddRange(modificadores.Select(m => new ExtraListadoItem
        {
            Tipo = "Modificador",
            Nombre = m.Nombre,
            Detalle = $"Modificador ({m.Grupo})  •  {(m.PrecioAdicional > 0 ? $"+${m.PrecioAdicional:N2}" : "Sin costo")}"
        }));

        ExtrasCollectionView.ItemsSource = lista;
    }

    private async Task CargarRecetaSeleccionadaAsync()
    {
        if (_inventarioService is null || ProductoRecetaPicker.SelectedItem is not Producto producto)
        {
            BindableLayout.SetItemsSource(RecetaItemsStack, null);
            return;
        }

        var receta = await _inventarioService.ObtenerRecetaDeProductoAsync(producto.Id);
        BindableLayout.SetItemsSource(RecetaItemsStack, receta);
    }

    #region Navegación de secciones

    private void CambiarSeccion(string seccion)
    {
        _seccionActual = seccion;
        PanelCategorias.IsVisible = seccion == "Categorias";
        PanelPlatos.IsVisible = seccion == "Platos";
        PanelInsumos.IsVisible = seccion == "Insumos";
        PanelExtras.IsVisible = seccion == "Extras";
        ActualizarTabsVisuales();
    }

    private void ActualizarTabsVisuales()
    {
        TabCategoriasBtn.Opacity = _seccionActual == "Categorias" ? 1.0 : 0.65;
        TabPlatosBtn.Opacity = _seccionActual == "Platos" ? 1.0 : 0.65;
        TabInsumosBtn.Opacity = _seccionActual == "Insumos" ? 1.0 : 0.65;
        TabExtrasBtn.Opacity = _seccionActual == "Extras" ? 1.0 : 0.65;
    }

    private void OnSeccionCategoriasClicked(object? sender, EventArgs e) => CambiarSeccion("Categorias");
    private void OnSeccionPlatosClicked(object? sender, EventArgs e) => CambiarSeccion("Platos");
    private void OnSeccionInventarioClicked(object? sender, EventArgs e) => CambiarSeccion("Insumos");
    private void OnSeccionExtrasClicked(object? sender, EventArgs e) => CambiarSeccion("Extras");

    private void OnIrANuevaCategoriaClicked(object? sender, EventArgs e)
    {
        CambiarSeccion("Categorias");
        NombreCategoriaEntry.Focus();
    }

    #endregion

    #region Categorías

    private async void OnGuardarCategoriaClicked(object? sender, EventArgs e)
    {
        if (_inventarioService is null)
        {
            return;
        }

        var orden = 0;
        var ordenTexto = OrdenCategoriaEntry.Text?.Trim();
        if (!string.IsNullOrWhiteSpace(ordenTexto) && !int.TryParse(ordenTexto, out orden))
        {
            MostrarEstado("El orden debe ser un número entero.", esError: true);
            return;
        }

        var res = await _inventarioService.GuardarCategoriaAsync(
            NombreCategoriaEntry.Text ?? string.Empty,
            orden,
            ActivaCategoriaSwitch.IsToggled,
            _categoriaEditandoId);

        MostrarEstado(res.Mensaje, !res.Exito);
        if (res.Exito)
        {
            LimpiarFormularioCategoria();
            await CargarTodoAsync();
        }
    }

    private void OnEditarCategoriaClicked(object? sender, EventArgs e)
    {
        if ((sender as Button)?.CommandParameter is not CategoriaListadoItem item)
        {
            return;
        }

        _categoriaEditandoId = item.Id;
        TituloFormCategoriaLabel.Text = $"Editando: {item.Nombre}";
        NombreCategoriaEntry.Text = item.Nombre;
        OrdenCategoriaEntry.Text = item.Orden.ToString();
        ActivaCategoriaSwitch.IsToggled = item.Activa;
        GuardarCategoriaBtn.Text = "Actualizar Categoría";
        CancelarEdicionCategoriaBtn.IsVisible = true;
    }

    private void OnCancelarEdicionCategoriaClicked(object? sender, EventArgs e) => LimpiarFormularioCategoria();

    private async void OnToggleCategoriaClicked(object? sender, EventArgs e)
    {
        if (_inventarioService is null || (sender as Button)?.CommandParameter is not CategoriaListadoItem item)
        {
            return;
        }

        var res = await _inventarioService.CambiarEstadoCategoriaAsync(item.Id, !item.Activa);
        MostrarEstado(res.Mensaje, !res.Exito);
        await CargarTodoAsync();
    }

    private void LimpiarFormularioCategoria()
    {
        _categoriaEditandoId = null;
        TituloFormCategoriaLabel.Text = "Nueva Categoría";
        NombreCategoriaEntry.Text = string.Empty;
        OrdenCategoriaEntry.Text = string.Empty;
        ActivaCategoriaSwitch.IsToggled = true;
        GuardarCategoriaBtn.Text = "Guardar Categoría";
        CancelarEdicionCategoriaBtn.IsVisible = false;
    }

    #endregion

    #region Platos

    private async void OnGuardarPlatoClicked(object? sender, EventArgs e)
    {
        if (_inventarioService is null)
        {
            return;
        }

        if (CategoriaPlatoPicker.SelectedItem is not Categoria categoria)
        {
            MostrarEstado("Selecciona o crea primero una categoría.", esError: true);
            return;
        }

        if (!TryParseDecimal(PrecioPlatoEntry.Text, out var precio))
        {
            MostrarEstado("Ingresa un precio válido.", esError: true);
            return;
        }

        var res = await _inventarioService.GuardarProductoAsync(
            categoria.Id,
            NombrePlatoEntry.Text ?? string.Empty,
            precio,
            DescripcionPlatoEntry.Text ?? string.Empty,
            DisponiblePlatoSwitch.IsToggled,
            _productoEditandoId);

        MostrarEstado(res.Mensaje, !res.Exito);
        if (res.Exito)
        {
            LimpiarFormularioPlato();
            await CargarTodoAsync();
        }
    }

    private void OnEditarPlatoClicked(object? sender, EventArgs e)
    {
        if ((sender as Button)?.CommandParameter is not ProductoListadoItem item)
        {
            return;
        }

        _productoEditandoId = item.Id;
        TituloFormPlatoLabel.Text = $"Editando: {item.Nombre}";
        NombrePlatoEntry.Text = item.Nombre;
        PrecioPlatoEntry.Text = item.Precio.ToString("0.##", CultureInfo.InvariantCulture);
        DescripcionPlatoEntry.Text = item.Descripcion;
        DisponiblePlatoSwitch.IsToggled = item.Disponible;

        var idxCat = _categoriasActivas.FindIndex(c => c.Id == item.CategoriaId);
        if (idxCat >= 0)
        {
            CategoriaPlatoPicker.SelectedIndex = idxCat;
        }

        GuardarPlatoBtn.Text = "Actualizar Plato";
        CancelarEdicionPlatoBtn.IsVisible = true;
    }

    private void OnCancelarEdicionPlatoClicked(object? sender, EventArgs e) => LimpiarFormularioPlato();

    private async void OnTogglePlatoClicked(object? sender, EventArgs e)
    {
        if (_inventarioService is null || (sender as Button)?.CommandParameter is not ProductoListadoItem item)
        {
            return;
        }

        var res = await _inventarioService.CambiarDisponibilidadProductoAsync(item.Id, !item.Disponible);
        MostrarEstado(res.Mensaje, !res.Exito);
        await CargarTodoAsync();
    }

    private void LimpiarFormularioPlato()
    {
        _productoEditandoId = null;
        TituloFormPlatoLabel.Text = "Nuevo Plato";
        NombrePlatoEntry.Text = string.Empty;
        PrecioPlatoEntry.Text = string.Empty;
        DescripcionPlatoEntry.Text = string.Empty;
        DisponiblePlatoSwitch.IsToggled = true;
        GuardarPlatoBtn.Text = "Guardar Plato";
        CancelarEdicionPlatoBtn.IsVisible = false;
    }

    #endregion

    #region Insumos y Recetas

    private async void OnGuardarInsumoClicked(object? sender, EventArgs e)
    {
        if (_inventarioService is null)
        {
            return;
        }

        var stock = 0m;
        var stockMin = 0m;
        var costo = 0m;

        if (!string.IsNullOrWhiteSpace(StockInsumoEntry.Text) && !TryParseDecimal(StockInsumoEntry.Text, out stock))
        {
            MostrarEstado("Stock actual inválido.", esError: true);
            return;
        }

        if (!string.IsNullOrWhiteSpace(StockMinimoEntry.Text) && !TryParseDecimal(StockMinimoEntry.Text, out stockMin))
        {
            MostrarEstado("Stock mínimo inválido.", esError: true);
            return;
        }

        if (!string.IsNullOrWhiteSpace(CostoInsumoEntry.Text) && !TryParseDecimal(CostoInsumoEntry.Text, out costo))
        {
            MostrarEstado("Costo unitario inválido.", esError: true);
            return;
        }

        var res = await _inventarioService.GuardarInsumoAsync(
            NombreInsumoEntry.Text ?? string.Empty,
            UnidadInsumoEntry.Text ?? "und",
            stock,
            stockMin,
            costo,
            _insumoEditandoId);

        MostrarEstado(res.Mensaje, !res.Exito);
        if (res.Exito)
        {
            LimpiarFormularioInsumo();
            await CargarTodoAsync();
        }
    }

    private void OnEditarInsumoClicked(object? sender, EventArgs e)
    {
        if ((sender as Button)?.CommandParameter is not InsumoListadoItem item)
        {
            return;
        }

        _insumoEditandoId = item.Id;
        TituloFormInsumoLabel.Text = $"Editando: {item.Nombre}";
        NombreInsumoEntry.Text = item.Nombre;
        UnidadInsumoEntry.Text = item.UnidadMedida;
        StockInsumoEntry.Text = item.StockActual.ToString("0.##", CultureInfo.InvariantCulture);
        StockMinimoEntry.Text = item.StockMinimo.ToString("0.##", CultureInfo.InvariantCulture);
        CostoInsumoEntry.Text = item.CostoUnitario.ToString("0.##", CultureInfo.InvariantCulture);
        GuardarInsumoBtn.Text = "Actualizar Insumo";
        CancelarEdicionInsumoBtn.IsVisible = true;
    }

    private void OnCancelarEdicionInsumoClicked(object? sender, EventArgs e) => LimpiarFormularioInsumo();

    private void LimpiarFormularioInsumo()
    {
        _insumoEditandoId = null;
        TituloFormInsumoLabel.Text = "Nuevo Insumo";
        NombreInsumoEntry.Text = string.Empty;
        UnidadInsumoEntry.Text = string.Empty;
        StockInsumoEntry.Text = string.Empty;
        StockMinimoEntry.Text = string.Empty;
        CostoInsumoEntry.Text = string.Empty;
        GuardarInsumoBtn.Text = "Guardar Insumo";
        CancelarEdicionInsumoBtn.IsVisible = false;
    }

    private async void OnProductoRecetaChanged(object? sender, EventArgs e)
    {
        await CargarRecetaSeleccionadaAsync();
    }

    private async void OnAgregarRecetaClicked(object? sender, EventArgs e)
    {
        if (_inventarioService is null)
        {
            return;
        }

        if (ProductoRecetaPicker.SelectedItem is not Producto producto ||
            InsumoRecetaPicker.SelectedItem is not Insumo insumo)
        {
            MostrarEstado("Selecciona un plato y un insumo para la receta.", esError: true);
            return;
        }

        if (!TryParseDecimal(CantidadRecetaEntry.Text, out var cantidad) || cantidad <= 0)
        {
            MostrarEstado("Ingresa una cantidad válida mayor a 0.", esError: true);
            return;
        }

        var res = await _inventarioService.GuardarRecetaItemAsync(producto.Id, insumo.Id, cantidad);
        MostrarEstado(res.Mensaje, !res.Exito);
        if (res.Exito)
        {
            CantidadRecetaEntry.Text = string.Empty;
            await CargarRecetaSeleccionadaAsync();
        }
    }

    private async void OnQuitarRecetaClicked(object? sender, EventArgs e)
    {
        if (_inventarioService is null || (sender as Button)?.CommandParameter is not RecetaItemDetalle item)
        {
            return;
        }

        var res = await _inventarioService.EliminarRecetaItemAsync(item.Id);
        MostrarEstado(res.Mensaje, !res.Exito);
        await CargarRecetaSeleccionadaAsync();
    }

    #endregion

    #region Extras y Modificadores

    private void OnTipoExtraChanged(object? sender, EventArgs e)
    {
        var esModificador = TipoExtraPicker.SelectedIndex == 1;
        GrupoModificadorEntry.IsVisible = esModificador;
        InsumoExtraGrid.IsVisible = !esModificador;
    }

    private async void OnGuardarExtraClicked(object? sender, EventArgs e)
    {
        if (_inventarioService is null)
        {
            return;
        }

        var precio = 0m;
        if (!string.IsNullOrWhiteSpace(PrecioExtraEntry.Text) && !TryParseDecimal(PrecioExtraEntry.Text, out precio))
        {
            MostrarEstado("Precio adicional inválido.", esError: true);
            return;
        }

        InventarioResult res;
        if (TipoExtraPicker.SelectedIndex == 1)
        {
            res = await _inventarioService.GuardarModificadorAsync(
                NombreExtraEntry.Text ?? string.Empty,
                GrupoModificadorEntry.Text ?? "General",
                precio);
        }
        else
        {
            var insumo = InsumoExtraPicker.SelectedItem as Insumo;
            var cantInsumo = 0m;
            if (insumo is not null &&
                !string.IsNullOrWhiteSpace(CantidadInsumoExtraEntry.Text) &&
                !TryParseDecimal(CantidadInsumoExtraEntry.Text, out cantInsumo))
            {
                MostrarEstado("Cantidad de insumo inválida.", esError: true);
                return;
            }

            res = await _inventarioService.GuardarComplementoAsync(
                NombreExtraEntry.Text ?? string.Empty,
                precio,
                insumo?.Id,
                cantInsumo);
        }

        MostrarEstado(res.Mensaje, !res.Exito);
        if (res.Exito)
        {
            NombreExtraEntry.Text = string.Empty;
            PrecioExtraEntry.Text = string.Empty;
            GrupoModificadorEntry.Text = string.Empty;
            CantidadInsumoExtraEntry.Text = string.Empty;
            InsumoExtraPicker.SelectedIndex = -1;
            await CargarExtrasAsync();
        }
    }

    #endregion

    private void MostrarEstado(string mensaje, bool esError = false)
    {
        EstadoCatalogoLabel.IsVisible = !string.IsNullOrWhiteSpace(mensaje);
        EstadoCatalogoLabel.TextColor = esError ? Colors.IndianRed : Colors.ForestGreen;
        EstadoCatalogoLabel.Text = mensaje;
    }

    private static bool TryParseDecimal(string? texto, out decimal valor)
    {
        var limpio = (texto ?? string.Empty).Trim().Replace(',', '.');
        return decimal.TryParse(limpio, NumberStyles.Any, CultureInfo.InvariantCulture, out valor);
    }
}
