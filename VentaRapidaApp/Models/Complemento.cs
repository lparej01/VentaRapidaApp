using SQLite;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using System.Diagnostics.CodeAnalysis;

namespace VentaRapidaApp.Models;

[Table("Complementos")]
public class Complemento
{
    [PrimaryKey, AutoIncrement]
    public int Id { get; set; }

    [NotNull, MaxLength(80)]
    public string Nombre { get; set; } = string.Empty;

    public decimal PrecioAdicional { get; set; }

    [Indexed]
    public int? InsumoId { get; set; }

    public decimal CantidadInsumo { get; set; }

    public bool Activo { get; set; } = true;

    [Ignore]
    public string PrecioTexto => PrecioAdicional > 0 ? $"+${PrecioAdicional:N2}" : "Incluido";
}
