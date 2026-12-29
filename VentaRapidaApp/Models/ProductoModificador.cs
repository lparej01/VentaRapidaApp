using SQLite;
using System.ComponentModel.DataAnnotations.Schema;

namespace VentaRapidaApp.Models;

[Table("ProductoModificadores")]
public class ProductoModificador
{
    [PrimaryKey, AutoIncrement]
    public int Id { get; set; }

    [Indexed]
    public int ProductoId { get; set; }

    [Indexed]
    public int ModificadorId { get; set; }
}
