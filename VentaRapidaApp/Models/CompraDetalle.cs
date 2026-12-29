using SQLite;
using System.ComponentModel.DataAnnotations.Schema;

namespace VentaRapidaApp.Models;

[Table("CompraDetalles")]
public class CompraDetalle
{
    [PrimaryKey, AutoIncrement]
    public int Id { get; set; }

    [Indexed]
    public int CompraId { get; set; }

    [Indexed]
    public int InsumoId { get; set; }

    public decimal Cantidad { get; set; }

    public decimal CostoUnitario { get; set; }

    public decimal Subtotal { get; set; }
}