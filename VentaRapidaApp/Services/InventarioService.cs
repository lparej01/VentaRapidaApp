using VentaRapidaApp.Data;
using VentaRapidaApp.Models;

namespace VentaRapidaApp.Services;

public record InventarioResult(bool Exito, string Mensaje);

public class RecetaItemDetalle
{
    public int Id { get; set; }
    public int ProductoId { get; set; }
    public int InsumoId { get; set; }
    public string NombreInsumo { get; set; } = string.Empty;
    public string UnidadMedida { get; set; } = string.Empty;
    public decimal CantidadRequerida { get; set; }
    public string Resumen => $"{NombreInsumo}: {CantidadRequerida:0.###} {UnidadMedida}";
}

public class ProductoListadoItem
{
    public int Id { get; set; }
    public int CategoriaId { get; set; }
    public string NombreCategoria { get; set; } = string.Empty;
    public string Nombre { get; set; } = string.Empty;
    public string Descripcion { get; set; } = string.Empty;
    public decimal Precio { get; set; }
    public bool Disponible { get; set; }
    public string Detalle => $"{NombreCategoria}  •  ${Precio:N2}  •  {(Disponible ? "Disponible" : "Agotado")}";
}

public class InventarioService
{
    private readonly DatabaseContext _db;
    private readonly SemaphoreSlim _seedLock = new(1, 1);
    private bool _seedDone;

    public InventarioService(DatabaseContext db)
    {
        _db = db;
    }

    public async Task EnsureSeedAsync()
    {
        if (_seedDone)
        {
            return;
        }

        await _seedLock.WaitAsync();
        try
        {
            if (_seedDone)
            {
                return;
            }

            var conn = await _db.GetConnectionAsync();
            var categoriasCount = await conn.Table<Categoria>().CountAsync();
            if (categoriasCount == 0)
            {
                var iniciales = new List<Categoria>
                {
                    new() { Nombre = "Salchipapas", Orden = 1, Activa = true },
                    new() { Nombre = "Pollo a la broaster", Orden = 2, Activa = true },
                    new() { Nombre = "Pollo Horneado", Orden = 3, Activa = true },
                    new() { Nombre = "Carnes", Orden = 4, Activa = true },
                    new() { Nombre = "Cochino Frito", Orden = 5, Activa = true },
                    new() { Nombre = "Pernil", Orden = 6, Activa = true },
                    new() { Nombre = "Hamburguesas", Orden = 7, Activa = true },
                    new() { Nombre = "Cachapas", Orden = 8, Activa = true },
                    new() { Nombre = "Perros Calientes", Orden = 9, Activa = true },
                    new() { Nombre = "Bebidas", Orden = 10, Activa = true }
                };

                await conn.InsertAllAsync(iniciales);
            }

            _seedDone = true;
        }
        finally
        {
            _seedLock.Release();
        }
    }

    #region Categorías

    public async Task<List<Categoria>> ObtenerCategoriasAsync(bool soloActivas = false)
    {
        await EnsureSeedAsync();
        var conn = await _db.GetConnectionAsync();
        var lista = await conn.Table<Categoria>().ToListAsync();

        return lista
            .Where(c => !soloActivas || c.Activa)
            .OrderBy(c => c.Orden)
            .ThenBy(c => c.Nombre)
            .ToList();
    }

    public async Task<InventarioResult> GuardarCategoriaAsync(
        string nombre,
        int orden = 0,
        bool activa = true,
        int? id = null)
    {
        var nombreLimpio = (nombre ?? string.Empty).Trim();
        if (string.IsNullOrWhiteSpace(nombreLimpio))
        {
            return new InventarioResult(false, "El nombre de la categoría es obligatorio.");
        }

        await EnsureSeedAsync();
        var conn = await _db.GetConnectionAsync();
        var existentes = await conn.Table<Categoria>().ToListAsync();

        var duplicado = existentes.Any(c =>
            (!id.HasValue || c.Id != id.Value) &&
            string.Equals(c.Nombre.Trim(), nombreLimpio, StringComparison.OrdinalIgnoreCase));

        if (duplicado)
        {
            return new InventarioResult(false, $"Ya existe una categoría llamada \"{nombreLimpio}\".");
        }

        if (id.HasValue)
        {
            var categoria = await conn.FindAsync<Categoria>(id.Value);
            if (categoria is null)
            {
                return new InventarioResult(false, "Categoría no encontrada.");
            }

            categoria.Nombre = nombreLimpio;
            categoria.Orden = orden;
            categoria.Activa = activa;
            await conn.UpdateAsync(categoria);
            return new InventarioResult(true, "Categoría actualizada correctamente.");
        }

        var nuevoOrden = orden > 0 ? orden : (existentes.Count == 0 ? 1 : existentes.Max(c => c.Orden) + 1);
        await conn.InsertAsync(new Categoria
        {
            Nombre = nombreLimpio,
            Orden = nuevoOrden,
            Activa = activa
        });

        return new InventarioResult(true, "Categoría agregada correctamente.");
    }

    public async Task<InventarioResult> CambiarEstadoCategoriaAsync(int id, bool activa)
    {
        var conn = await _db.GetConnectionAsync();
        var categoria = await conn.FindAsync<Categoria>(id);
        if (categoria is null)
        {
            return new InventarioResult(false, "Categoría no encontrada.");
        }

        categoria.Activa = activa;
        await conn.UpdateAsync(categoria);
        return new InventarioResult(true, activa ? "Categoría activada." : "Categoría desactivada.");
    }

    #endregion

    #region Productos

    public async Task<List<Producto>> ObtenerProductosAsync(int? categoriaId = null, bool soloDisponibles = false)
    {
        await EnsureSeedAsync();
        var conn = await _db.GetConnectionAsync();
        var lista = await conn.Table<Producto>().ToListAsync();

        return lista
            .Where(p => (!categoriaId.HasValue || p.CategoriaId == categoriaId.Value)
                     && (!soloDisponibles || p.Disponible))
            .OrderBy(p => p.Nombre)
            .ToList();
    }

    public async Task<List<ProductoListadoItem>> ObtenerProductosConCategoriaAsync()
    {
        var categorias = await ObtenerCategoriasAsync();
        var mapaCategorias = categorias.ToDictionary(c => c.Id, c => c.Nombre);
        var productos = await ObtenerProductosAsync();

        return productos.Select(p => new ProductoListadoItem
        {
            Id = p.Id,
            CategoriaId = p.CategoriaId,
            NombreCategoria = mapaCategorias.TryGetValue(p.CategoriaId, out var cat) ? cat : "Sin categoría",
            Nombre = p.Nombre,
            Descripcion = p.Descripcion,
            Precio = p.Precio,
            Disponible = p.Disponible
        }).ToList();
    }

    public async Task<InventarioResult> GuardarProductoAsync(
        int categoriaId,
        string nombre,
        decimal precio,
        string descripcion = "",
        bool disponible = true,
        int? id = null)
    {
        var nombreLimpio = (nombre ?? string.Empty).Trim();
        if (string.IsNullOrWhiteSpace(nombreLimpio))
        {
            return new InventarioResult(false, "El nombre del plato es obligatorio.");
        }

        if (categoriaId <= 0)
        {
            return new InventarioResult(false, "Selecciona una categoría válida.");
        }

        if (precio < 0)
        {
            return new InventarioResult(false, "El precio no puede ser negativo.");
        }

        var conn = await _db.GetConnectionAsync();
        var categoria = await conn.FindAsync<Categoria>(categoriaId);
        if (categoria is null)
        {
            return new InventarioResult(false, "La categoría seleccionada no existe.");
        }

        if (id.HasValue)
        {
            var producto = await conn.FindAsync<Producto>(id.Value);
            if (producto is null)
            {
                return new InventarioResult(false, "Plato no encontrado.");
            }

            producto.CategoriaId = categoriaId;
            producto.Nombre = nombreLimpio;
            producto.Descripcion = (descripcion ?? string.Empty).Trim();
            producto.Precio = precio;
            producto.Disponible = disponible;
            await conn.UpdateAsync(producto);
            return new InventarioResult(true, "Plato actualizado correctamente.");
        }

        await conn.InsertAsync(new Producto
        {
            CategoriaId = categoriaId,
            Nombre = nombreLimpio,
            Descripcion = (descripcion ?? string.Empty).Trim(),
            Precio = precio,
            Disponible = disponible
        });

        return new InventarioResult(true, "Plato guardado correctamente.");
    }

    public async Task<InventarioResult> CambiarDisponibilidadProductoAsync(int id, bool disponible)
    {
        var conn = await _db.GetConnectionAsync();
        var producto = await conn.FindAsync<Producto>(id);
        if (producto is null)
        {
            return new InventarioResult(false, "Plato no encontrado.");
        }

        producto.Disponible = disponible;
        await conn.UpdateAsync(producto);
        return new InventarioResult(true, disponible ? "Plato marcado como disponible." : "Plato marcado como agotado.");
    }

    #endregion

    #region Insumos y Compras

    public async Task<List<Insumo>> ObtenerInsumosAsync(bool soloActivos = false)
    {
        var conn = await _db.GetConnectionAsync();
        var lista = await conn.Table<Insumo>().ToListAsync();

        return lista
            .Where(i => !soloActivos || i.Activo)
            .OrderBy(i => i.Nombre)
            .ToList();
    }

    public async Task<InventarioResult> GuardarInsumoAsync(
        string nombre,
        string unidadMedida,
        decimal stockActual,
        decimal stockMinimo,
        decimal costoUnitario,
        int? id = null)
    {
        var nombreLimpio = (nombre ?? string.Empty).Trim();
        if (string.IsNullOrWhiteSpace(nombreLimpio))
        {
            return new InventarioResult(false, "El nombre del insumo es obligatorio.");
        }

        var unidadLimpia = string.IsNullOrWhiteSpace(unidadMedida) ? "und" : unidadMedida.Trim();
        if (stockActual < 0 || stockMinimo < 0 || costoUnitario < 0)
        {
            return new InventarioResult(false, "Stock y costo no pueden ser negativos.");
        }

        var conn = await _db.GetConnectionAsync();
        var existentes = await conn.Table<Insumo>().ToListAsync();
        var duplicado = existentes.Any(i =>
            (!id.HasValue || i.Id != id.Value) &&
            string.Equals(i.Nombre.Trim(), nombreLimpio, StringComparison.OrdinalIgnoreCase));

        if (duplicado)
        {
            return new InventarioResult(false, $"Ya existe un insumo llamado \"{nombreLimpio}\".");
        }

        if (id.HasValue)
        {
            var insumo = await conn.FindAsync<Insumo>(id.Value);
            if (insumo is null)
            {
                return new InventarioResult(false, "Insumo no encontrado.");
            }

            insumo.Nombre = nombreLimpio;
            insumo.UnidadMedida = unidadLimpia;
            insumo.StockActual = stockActual;
            insumo.StockMinimo = stockMinimo;
            insumo.CostoUnitario = costoUnitario;
            await conn.UpdateAsync(insumo);
            return new InventarioResult(true, "Insumo actualizado correctamente.");
        }

        await conn.InsertAsync(new Insumo
        {
            Nombre = nombreLimpio,
            UnidadMedida = unidadLimpia,
            StockActual = stockActual,
            StockMinimo = stockMinimo,
            CostoUnitario = costoUnitario,
            Activo = true
        });

        return new InventarioResult(true, "Insumo guardado correctamente.");
    }

    public async Task<InventarioResult> RegistrarCompraInsumoAsync(
        string proveedor,
        string nombreInsumo,
        decimal cantidad,
        decimal costoTotal,
        int usuarioId,
        int? turnoCajaId = null)
    {
        var insumoNombre = (nombreInsumo ?? string.Empty).Trim();
        if (string.IsNullOrWhiteSpace(insumoNombre))
        {
            return new InventarioResult(false, "Indica el nombre del insumo.");
        }

        if (cantidad <= 0 || costoTotal < 0)
        {
            return new InventarioResult(false, "La cantidad debe ser mayor a 0 y el costo no puede ser negativo.");
        }

        var costoUnitario = cantidad > 0 ? Math.Round(costoTotal / cantidad, 4) : 0m;

        await _db.RunInTransactionAsync(tran =>
        {
            var insumo = tran.Table<Insumo>()
                .ToList()
                .FirstOrDefault(i => string.Equals(i.Nombre.Trim(), insumoNombre, StringComparison.OrdinalIgnoreCase));

            if (insumo is null)
            {
                insumo = new Insumo
                {
                    Nombre = insumoNombre,
                    UnidadMedida = "und",
                    StockActual = cantidad,
                    StockMinimo = 0,
                    CostoUnitario = costoUnitario,
                    Activo = true
                };
                tran.Insert(insumo);
            }
            else
            {
                insumo.StockActual += cantidad;
                if (costoUnitario > 0)
                {
                    insumo.CostoUnitario = costoUnitario;
                }
                insumo.Activo = true;
                tran.Update(insumo);
            }

            var compra = new Compra
            {
                TurnoCajaId = turnoCajaId,
                UsuarioId = usuarioId,
                Proveedor = (proveedor ?? string.Empty).Trim(),
                TotalCompra = costoTotal,
                FechaCompra = DateTime.Now
            };
            tran.Insert(compra);

            tran.Insert(new CompraDetalle
            {
                CompraId = compra.Id,
                InsumoId = insumo.Id,
                Cantidad = cantidad,
                CostoUnitario = costoUnitario,
                Subtotal = costoTotal
            });

            return Task.CompletedTask;
        });

        return new InventarioResult(true, $"Compra registrada y stock actualizado para \"{insumoNombre}\".");
    }

    #endregion

    #region Recetas

    public async Task<List<RecetaItemDetalle>> ObtenerRecetaDeProductoAsync(int productoId)
    {
        var conn = await _db.GetConnectionAsync();
        var items = await conn.Table<RecetaItem>()
            .Where(r => r.ProductoId == productoId)
            .ToListAsync();

        if (items.Count == 0)
        {
            return [];
        }

        var insumos = (await conn.Table<Insumo>().ToListAsync()).ToDictionary(i => i.Id);

        return items.Select(r =>
        {
            insumos.TryGetValue(r.InsumoId, out var insumo);
            return new RecetaItemDetalle
            {
                Id = r.Id,
                ProductoId = r.ProductoId,
                InsumoId = r.InsumoId,
                NombreInsumo = insumo?.Nombre ?? $"Insumo #{r.InsumoId}",
                UnidadMedida = insumo?.UnidadMedida ?? string.Empty,
                CantidadRequerida = r.CantidadRequerida
            };
        }).OrderBy(r => r.NombreInsumo).ToList();
    }

    public async Task<InventarioResult> GuardarRecetaItemAsync(int productoId, int insumoId, decimal cantidadRequerida)
    {
        if (productoId <= 0 || insumoId <= 0)
        {
            return new InventarioResult(false, "Selecciona un plato y un insumo válidos.");
        }

        if (cantidadRequerida <= 0)
        {
            return new InventarioResult(false, "La cantidad requerida debe ser mayor que 0.");
        }

        var conn = await _db.GetConnectionAsync();
        var existente = await conn.Table<RecetaItem>()
            .Where(r => r.ProductoId == productoId && r.InsumoId == insumoId)
            .FirstOrDefaultAsync();

        if (existente is not null)
        {
            existente.CantidadRequerida = cantidadRequerida;
            await conn.UpdateAsync(existente);
            return new InventarioResult(true, "Cantidad de receta actualizada.");
        }

        await conn.InsertAsync(new RecetaItem
        {
            ProductoId = productoId,
            InsumoId = insumoId,
            CantidadRequerida = cantidadRequerida
        });

        return new InventarioResult(true, "Insumo agregado a la receta.");
    }

    public async Task<InventarioResult> EliminarRecetaItemAsync(int recetaItemId)
    {
        var conn = await _db.GetConnectionAsync();
        var deleted = await conn.DeleteAsync<RecetaItem>(recetaItemId);
        return deleted > 0
            ? new InventarioResult(true, "Insumo quitado de la receta.")
            : new InventarioResult(false, "No se encontró el ítem de receta.");
    }

    #endregion

    #region Complementos y Modificadores

    public async Task<List<Complemento>> ObtenerComplementosAsync(bool soloActivos = false)
    {
        var conn = await _db.GetConnectionAsync();
        var lista = await conn.Table<Complemento>().ToListAsync();
        return lista
            .Where(c => !soloActivos || c.Activo)
            .OrderBy(c => c.Nombre)
            .ToList();
    }

    public async Task<InventarioResult> GuardarComplementoAsync(
        string nombre,
        decimal precioAdicional,
        int? insumoId = null,
        decimal cantidadInsumo = 0,
        int? id = null)
    {
        var nombreLimpio = (nombre ?? string.Empty).Trim();
        if (string.IsNullOrWhiteSpace(nombreLimpio))
        {
            return new InventarioResult(false, "El nombre del complemento es obligatorio.");
        }

        if (precioAdicional < 0 || cantidadInsumo < 0)
        {
            return new InventarioResult(false, "El precio y cantidad no pueden ser negativos.");
        }

        var conn = await _db.GetConnectionAsync();
        if (id.HasValue)
        {
            var item = await conn.FindAsync<Complemento>(id.Value);
            if (item is null)
            {
                return new InventarioResult(false, "Complemento no encontrado.");
            }

            item.Nombre = nombreLimpio;
            item.PrecioAdicional = precioAdicional;
            item.InsumoId = insumoId;
            item.CantidadInsumo = insumoId.HasValue ? cantidadInsumo : 0;
            await conn.UpdateAsync(item);
            return new InventarioResult(true, "Complemento actualizado.");
        }

        await conn.InsertAsync(new Complemento
        {
            Nombre = nombreLimpio,
            PrecioAdicional = precioAdicional,
            InsumoId = insumoId,
            CantidadInsumo = insumoId.HasValue ? cantidadInsumo : 0,
            Activo = true
        });

        return new InventarioResult(true, "Complemento agregado.");
    }

    public async Task<List<Modificador>> ObtenerModificadoresAsync(bool soloActivos = false)
    {
        var conn = await _db.GetConnectionAsync();
        var lista = await conn.Table<Modificador>().ToListAsync();
        return lista
            .Where(m => !soloActivos || m.Activo)
            .OrderBy(m => m.Grupo)
            .ThenBy(m => m.Nombre)
            .ToList();
    }

    public async Task<InventarioResult> GuardarModificadorAsync(
        string nombre,
        string grupo,
        decimal precioAdicional,
        int? id = null)
    {
        var nombreLimpio = (nombre ?? string.Empty).Trim();
        if (string.IsNullOrWhiteSpace(nombreLimpio))
        {
            return new InventarioResult(false, "El nombre del modificador es obligatorio.");
        }

        if (precioAdicional < 0)
        {
            return new InventarioResult(false, "El precio adicional no puede ser negativo.");
        }

        var grupoLimpio = string.IsNullOrWhiteSpace(grupo) ? "General" : grupo.Trim();
        var conn = await _db.GetConnectionAsync();

        if (id.HasValue)
        {
            var item = await conn.FindAsync<Modificador>(id.Value);
            if (item is null)
            {
                return new InventarioResult(false, "Modificador no encontrado.");
            }

            item.Nombre = nombreLimpio;
            item.Grupo = grupoLimpio;
            item.PrecioAdicional = precioAdicional;
            await conn.UpdateAsync(item);
            return new InventarioResult(true, "Modificador actualizado.");
        }

        await conn.InsertAsync(new Modificador
        {
            Nombre = nombreLimpio,
            Grupo = grupoLimpio,
            PrecioAdicional = precioAdicional,
            Activo = true
        });

        return new InventarioResult(true, "Modificador agregado.");
    }

    #endregion
}
