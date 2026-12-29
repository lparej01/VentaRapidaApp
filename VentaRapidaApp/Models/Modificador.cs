using SQLite;

namespace VentaRapidaApp.Models;

[Table("Modificadores")]
public class Modificador
{
    [PrimaryKey, AutoIncrement]
    public int Id { get; set; }

    [NotNull, MaxLength(80)]
    public string Nombre { get; set; } = string.Empty; // Ej. "Sin cebolla", "Extra picante"

    [MaxLength(40)]
    public string Grupo { get; set; } = "General";

    public decimal PrecioAdicional { get; set; }

    public bool Activo { get; set; } = true;
}