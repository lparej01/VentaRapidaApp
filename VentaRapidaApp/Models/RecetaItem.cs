using SQLite;
using System.ComponentModel.DataAnnotations.Schema;

namespace VentaRapidaApp.Models;

[Table("RecetaItems")]
public class RecetaItem
{
    [PrimaryKey, AutoIncrement]
    public int Id { get; set; }

    [Indexed]
    public int ProductoId { get; set; }

    [Indexed]
    public int InsumoId { get; set; }

    /// <summary>
    /// Cantidad de insumo consumida por cada unidad vendida del producto.
    /// </summary>
    public decimal CantidadRequerida { get; set; }
}
