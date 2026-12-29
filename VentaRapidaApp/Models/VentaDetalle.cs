using SQLite;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using System.Diagnostics.CodeAnalysis;

namespace VentaRapidaApp.Models;

[Table("VentaDetalles")]
public class VentaDetalle
{
    [PrimaryKey, AutoIncrement]
    public int Id { get; set; }

    [Indexed]
    public int VentaId { get; set; }

    [Indexed]
    public int ProductoId { get; set; }

    [NotNull, MaxLength(100)]
    public string NombreProducto { get; set; } = string.Empty;

    public int Cantidad { get; set; } = 1;

    public decimal PrecioUnitario { get; set; }

    [MaxLength(200)]
    public string ComplementosResumen { get; set; } = string.Empty;

    [MaxLength(200)]
    public string ModificadoresResumen { get; set; } = string.Empty;

    public decimal ExtrasTotal { get; set; }

    public decimal Subtotal { get; set; }

    [Ignore]
    public string ResumenLinea => string.IsNullOrWhiteSpace(ComplementosResumen) && string.IsNullOrWhiteSpace(ModificadoresResumen)
        ? $"{Cantidad}x {NombreProducto}"
        : $"{Cantidad}x {NombreProducto} ({string.Join(", ", new[] { ComplementosResumen, ModificadoresResumen }.Where(s => !string.IsNullOrWhiteSpace(s)))})";

    [Ignore]
    public string SubtotalTexto => $"${Subtotal:N2}";
}
