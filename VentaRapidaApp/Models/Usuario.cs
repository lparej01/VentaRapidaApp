using SQLite;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using System.Diagnostics.CodeAnalysis;

namespace VentaRapidaApp.Models;

[Table("Usuarios")]
public class Usuario
{
    [PrimaryKey, AutoIncrement]
    public int Id { get; set; }

    [NotNull, MaxLength(80)]
    public string Nombre { get; set; } = string.Empty;

    /// <summary>
    /// Ejemplo: "Administrador" o "Cajero".
    /// </summary>
    [NotNull, MaxLength(30)]
    public string Rol { get; set; } = "Cajero";

    [NotNull]
    public string PinHash { get; set; } = string.Empty;

    [NotNull]
    public string PinSalt { get; set; } = string.Empty;

    public bool Activo { get; set; } = true;

    public DateTime FechaCreacion { get; set; } = DateTime.Now;
}
