using SQLite;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace VentaRapidaApp.Models;

[Table("Compras")]
public class Compra
{
    [PrimaryKey, AutoIncrement]
    public int Id { get; set; }

    [Indexed]
    public int? TurnoCajaId { get; set; }

    [Indexed]
    public int UsuarioId { get; set; }

    [MaxLength(120)]
    public string Proveedor { get; set; } = string.Empty;

    public decimal TotalCompra { get; set; }

    public DateTime FechaCompra { get; set; } = DateTime.Now;

    [MaxLength(250)]
    public string Notas { get; set; } = string.Empty;
}
