using SQLite;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using System.Diagnostics.CodeAnalysis;

namespace VentaRapidaApp.Models;

[Table("Productos")]
public class Producto
{
    [PrimaryKey, AutoIncrement]
    public int Id { get; set; }

    [Indexed]
    public int CategoriaId { get; set; }

    [NotNull, MaxLength(100)]
    public string Nombre { get; set; } = string.Empty;

    [MaxLength(250)]
    public string Descripcion { get; set; } = string.Empty;

    public decimal Precio { get; set; }

    public bool Disponible { get; set; } = true;

    [MaxLength(300)]
    public string RutaImagen { get; set; } = string.Empty;

    [Ignore]
    public string PrecioTexto => $"${Precio:N2}";
}
