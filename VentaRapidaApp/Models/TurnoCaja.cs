using SQLite;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace VentaRapidaApp.Models;

[Table("TurnosCaja")]
public class TurnoCaja
{
    [PrimaryKey, AutoIncrement]
    public int Id { get; set; }

    [Indexed]
    public int UsuarioId { get; set; }

    [MaxLength(80)]
    public string NombreUsuario { get; set; } = string.Empty;

    /// <summary>
    /// Permite calcular ventas/gastos por Id de turno sin cortar turnos nocturnos a medianoche.
    /// </summary>
    public DateTime FechaApertura { get; set; } = DateTime.Now;

    public DateTime? FechaCierre { get; set; }

    public decimal MontoInicial { get; set; }

    public decimal TotalVentas { get; set; }

    public decimal TotalGastos { get; set; }

    public decimal EfectivoEsperado { get; set; }

    public decimal EfectivoContado { get; set; }

    public decimal Diferencia { get; set; }

    [MaxLength(20)]
    public string Estado { get; set; } = "Abierto"; // Abierto | Cerrado

    [MaxLength(300)]
    public string Observaciones { get; set; } = string.Empty;

    [MaxLength(300)]
    public string RutaPdfCierre { get; set; } = string.Empty;
}
