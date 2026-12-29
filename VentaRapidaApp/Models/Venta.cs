using SQLite;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace VentaRapidaApp.Models;

[Table("Ventas")]
public class Venta
{
    [PrimaryKey, AutoIncrement]
    public int Id { get; set; }

    [Indexed]
    public int TurnoCajaId { get; set; }

    [Indexed]
    public int UsuarioId { get; set; }

    [MaxLength(60)]
    public string ClienteReferencia { get; set; } = string.Empty; // Ej. nombre/mesa/orden rápida

    public decimal Subtotal { get; set; }

    public decimal Descuento { get; set; }

    public decimal Total { get; set; }

    [MaxLength(30)]
    public string MetodoPago { get; set; } = "Efectivo";

    /// <summary>
    /// Obligatoria cuando MetodoPago no es "Efectivo".
    /// </summary>
    [MaxLength(80)]
    public string ReferenciaPago { get; set; } = string.Empty;

    /// <summary>
    /// Pendiente | Pagada | Anulada
    /// </summary>
    [Indexed, MaxLength(20)]
    public string Estado { get; set; } = "Pendiente";

    public DateTime FechaCreacion { get; set; } = DateTime.Now;

    public DateTime? FechaCobro { get; set; }

    public DateTime? FechaAnulacion { get; set; }

    [MaxLength(200)]
    public string MotivoAnulacion { get; set; } = string.Empty;
}
