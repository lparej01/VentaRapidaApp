using SQLite;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using System.Diagnostics.CodeAnalysis;

namespace VentaRapidaApp.Models;

[Table("GastosOperativos")]
public class GastoOperativo
{
    [PrimaryKey, AutoIncrement]
    public int Id { get; set; }

    [Indexed]
    public int TurnoCajaId { get; set; }

    [Indexed]
    public int UsuarioId { get; set; }

    [NotNull, MaxLength(120)]
    public string Concepto { get; set; } = string.Empty;

    [MaxLength(30)]
    public string MetodoPago { get; set; } = "Efectivo";

    public decimal Monto { get; set; }

    public DateTime FechaRegistro { get; set; } = DateTime.Now;
}