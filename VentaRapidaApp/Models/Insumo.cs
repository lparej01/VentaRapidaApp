using SQLite;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using System.Diagnostics.CodeAnalysis;

namespace VentaRapidaApp.Models;

[Table("Insumos")]
public class Insumo
{
    [PrimaryKey, AutoIncrement]
    public int Id { get; set; }

    [NotNull, MaxLength(100)]
    public string Nombre { get; set; } = string.Empty;

    [NotNull, MaxLength(20)]
    public string UnidadMedida { get; set; } = "und"; // Configurable desde UI: kg, g, und, ml, etc.

    public decimal StockActual { get; set; }

    public decimal StockMinimo { get; set; }

    public decimal CostoUnitario { get; set; }

    public bool Activo { get; set; } = true;

    [Ignore]
    public string StockTexto => $"{StockActual:0.##} {UnidadMedida}";
}