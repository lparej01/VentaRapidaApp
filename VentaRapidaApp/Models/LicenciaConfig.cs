using SQLite;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using System.Diagnostics.CodeAnalysis;

namespace VentaRapidaApp.Models;

[Table("LicenciaConfig")]
public class LicenciaConfig
{
    [PrimaryKey, AutoIncrement]
    public int Id { get; set; }

    [NotNull, MaxLength(120)]
    public string NombreNegocio { get; set; } = "VentaRapidaApp";

    [MaxLength(60)]
    public string IdentificadorLocal { get; set; } = string.Empty;

    [MaxLength(120)]
    public string ClaveLicencia { get; set; } = string.Empty;

    [MaxLength(30)]
    public string EstadoLicencia { get; set; } = "Activa";

    /// <summary>
    /// Lista separada por comas editable desde la UI, ej. "Efectivo,Transferencia,Pago Móvil".
    /// </summary>
    [MaxLength(200)]
    public string MetodosPagoHabilitados { get; set; } = "Efectivo,Transferencia,Pago Móvil";

    public bool PermitirDescuentos { get; set; } = true;

    public DateTime FechaActualizacion { get; set; } = DateTime.Now;
}