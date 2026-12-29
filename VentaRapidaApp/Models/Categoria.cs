using SQLite;

namespace VentaRapidaApp.Models;

[Table("Categorias")]
public class Categoria
{
    [PrimaryKey, AutoIncrement]
    public int Id { get; set; }

    [NotNull, MaxLength(80)]
    public string Nombre { get; set; } = string.Empty;

    public int Orden { get; set; }

    public bool Activa { get; set; } = true;
}
