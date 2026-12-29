using VentaRapidaApp.Data;
using VentaRapidaApp.Models;

namespace VentaRapidaApp.Services;

public record CajaResult(bool Exito, string Mensaje, TurnoCaja? Turno = null);

public class ResumenTurnoDto
{
    public required TurnoCaja Turno { get; init; }
    public decimal TotalVentasCobradas { get; init; }
    public decimal VentasEfectivo { get; init; }
    public decimal VentasOtrosMetodos { get; init; }
    public int CantidadVentasCobradas { get; init; }
    public int CantidadPendientes { get; init; }
    public int CantidadAnuladas { get; init; }
    public decimal TotalGastos { get; init; }
    public decimal GastosEfectivo { get; init; }
    public decimal EfectivoEsperado { get; init; }
    public Dictionary<string, decimal> VentasPorMetodo { get; init; } = new();
    public List<GastoOperativo> Gastos { get; init; } = [];
}

public class CajaService
{
    private readonly DatabaseContext _db;

    public CajaService(DatabaseContext db)
    {
        _db = db;
    }

    public async Task<TurnoCaja?> ObtenerTurnoAbiertoAsync()
    {
        var conn = await _db.GetConnectionAsync();
        var abiertos = await conn.Table<TurnoCaja>()
            .Where(t => t.Estado == "Abierto")
            .ToListAsync();

        return abiertos.OrderByDescending(t => t.Id).FirstOrDefault();
    }

    public async Task<TurnoCaja?> ObtenerTurnoPorIdAsync(int turnoId)
    {
        var conn = await _db.GetConnectionAsync();
        return await conn.FindAsync<TurnoCaja>(turnoId);
    }

    public async Task<CajaResult> AbrirTurnoAsync(decimal montoInicial, int usuarioId, string nombreUsuario)
    {
        if (montoInicial < 0)
        {
            return new CajaResult(false, "El fondo inicial no puede ser negativo.");
        }

        var abierto = await ObtenerTurnoAbiertoAsync();
        if (abierto is not null)
        {
            return new CajaResult(false, $"Ya existe un turno abierto (#{abierto.Id}).", abierto);
        }

        var conn = await _db.GetConnectionAsync();
        var turno = new TurnoCaja
        {
            UsuarioId = usuarioId,
            NombreUsuario = string.IsNullOrWhiteSpace(nombreUsuario) ? "Usuario" : nombreUsuario.Trim(),
            FechaApertura = DateTime.Now,
            MontoInicial = montoInicial,
            TotalVentas = 0,
            TotalGastos = 0,
            EfectivoEsperado = montoInicial,
            EfectivoContado = 0,
            Diferencia = 0,
            Estado = "Abierto"
        };

        await conn.InsertAsync(turno);
        return new CajaResult(true, $"Turno #{turno.Id} abierto con fondo de ${montoInicial:N2}.", turno);
    }

    public async Task<ResumenTurnoDto?> ObtenerResumenTurnoAsync(int turnoId)
    {
        var conn = await _db.GetConnectionAsync();
        var turno = await conn.FindAsync<TurnoCaja>(turnoId);
        if (turno is null)
        {
            return null;
        }

        var ventas = await conn.Table<Venta>()
            .Where(v => v.TurnoCajaId == turnoId)
            .ToListAsync();

        var pagadas = ventas.Where(v => string.Equals(v.Estado, "Pagada", StringComparison.OrdinalIgnoreCase)).ToList();
        var pendientes = ventas.Count(v => string.Equals(v.Estado, "Pendiente", StringComparison.OrdinalIgnoreCase));
        var anuladas = ventas.Count(v => string.Equals(v.Estado, "Anulada", StringComparison.OrdinalIgnoreCase));

        var totalVentas = pagadas.Sum(v => v.Total);
        var ventasEfectivo = pagadas
            .Where(v => EsEfectivo(v.MetodoPago))
            .Sum(v => v.Total);
        var ventasOtros = totalVentas - ventasEfectivo;

        var ventasPorMetodo = pagadas
            .GroupBy(v => string.IsNullOrWhiteSpace(v.MetodoPago) ? "Efectivo" : v.MetodoPago)
            .ToDictionary(g => g.Key, g => g.Sum(x => x.Total));

        var gastos = await conn.Table<GastoOperativo>()
            .Where(g => g.TurnoCajaId == turnoId)
            .ToListAsync();

        var gastosOrdenados = gastos.OrderByDescending(g => g.FechaRegistro).ToList();
        var totalGastos = gastosOrdenados.Sum(g => g.Monto);
        var gastosEfectivo = gastosOrdenados
            .Where(g => EsEfectivo(g.MetodoPago))
            .Sum(g => g.Monto);

        var efectivoEsperado = turno.MontoInicial + ventasEfectivo - gastosEfectivo;

        return new ResumenTurnoDto
        {
            Turno = turno,
            TotalVentasCobradas = totalVentas,
            VentasEfectivo = ventasEfectivo,
            VentasOtrosMetodos = ventasOtros,
            CantidadVentasCobradas = pagadas.Count,
            CantidadPendientes = pendientes,
            CantidadAnuladas = anuladas,
            TotalGastos = totalGastos,
            GastosEfectivo = gastosEfectivo,
            EfectivoEsperado = efectivoEsperado,
            VentasPorMetodo = ventasPorMetodo,
            Gastos = gastosOrdenados
        };
    }

    public async Task<CajaResult> RegistrarGastoAsync(
        int turnoId,
        int usuarioId,
        string concepto,
        decimal monto,
        string metodoPago = "Efectivo")
    {
        var conceptoLimpio = (concepto ?? string.Empty).Trim();
        if (string.IsNullOrWhiteSpace(conceptoLimpio))
        {
            return new CajaResult(false, "Indica el concepto del gasto.");
        }

        if (monto <= 0)
        {
            return new CajaResult(false, "El monto del gasto debe ser mayor a 0.");
        }

        var conn = await _db.GetConnectionAsync();
        var turno = await conn.FindAsync<TurnoCaja>(turnoId);
        if (turno is null || !string.Equals(turno.Estado, "Abierto", StringComparison.OrdinalIgnoreCase))
        {
            return new CajaResult(false, "No hay un turno abierto para registrar el gasto.");
        }

        var metodo = string.IsNullOrWhiteSpace(metodoPago) ? "Efectivo" : metodoPago.Trim();

        await _db.RunInTransactionAsync(tran =>
        {
            tran.Insert(new GastoOperativo
            {
                TurnoCajaId = turnoId,
                UsuarioId = usuarioId,
                Concepto = conceptoLimpio,
                MetodoPago = metodo,
                Monto = monto,
                FechaRegistro = DateTime.Now
            });

            var gastos = tran.Table<GastoOperativo>()
                .Where(g => g.TurnoCajaId == turnoId)
                .ToList();
            turno.TotalGastos = gastos.Sum(g => g.Monto);
            tran.Update(turno);

            return Task.CompletedTask;
        });

        return new CajaResult(true, "Gasto operativo registrado.", turno);
    }

    public async Task<CajaResult> EliminarGastoAsync(int gastoId)
    {
        var conn = await _db.GetConnectionAsync();
        var gasto = await conn.FindAsync<GastoOperativo>(gastoId);
        if (gasto is null)
        {
            return new CajaResult(false, "Gasto no encontrado.");
        }

        var turno = await conn.FindAsync<TurnoCaja>(gasto.TurnoCajaId);
        if (turno is null || !string.Equals(turno.Estado, "Abierto", StringComparison.OrdinalIgnoreCase))
        {
            return new CajaResult(false, "Solo se pueden eliminar gastos de un turno abierto.");
        }

        await _db.RunInTransactionAsync(tran =>
        {
            tran.Delete<GastoOperativo>(gastoId);
            var restantes = tran.Table<GastoOperativo>()
                .Where(g => g.TurnoCajaId == turno.Id)
                .ToList();
            turno.TotalGastos = restantes.Sum(g => g.Monto);
            tran.Update(turno);
            return Task.CompletedTask;
        });

        return new CajaResult(true, "Gasto eliminado.", turno);
    }

    public async Task<CajaResult> CerrarTurnoAsync(
        int turnoId,
        decimal efectivoContado,
        string observaciones = "",
        string rutaPdf = "")
    {
        if (efectivoContado < 0)
        {
            return new CajaResult(false, "El efectivo contado no puede ser negativo.");
        }

        var resumen = await ObtenerResumenTurnoAsync(turnoId);
        if (resumen is null)
        {
            return new CajaResult(false, "Turno no encontrado.");
        }

        if (!string.Equals(resumen.Turno.Estado, "Abierto", StringComparison.OrdinalIgnoreCase))
        {
            return new CajaResult(false, "Este turno ya fue cerrado.", resumen.Turno);
        }

        var turno = resumen.Turno;
        turno.TotalVentas = resumen.TotalVentasCobradas;
        turno.TotalGastos = resumen.TotalGastos;
        turno.EfectivoEsperado = resumen.EfectivoEsperado;
        turno.EfectivoContado = efectivoContado;
        turno.Diferencia = efectivoContado - resumen.EfectivoEsperado;
        turno.FechaCierre = DateTime.Now;
        turno.Estado = "Cerrado";
        turno.Observaciones = (observaciones ?? string.Empty).Trim();
        if (!string.IsNullOrWhiteSpace(rutaPdf))
        {
            turno.RutaPdfCierre = rutaPdf.Trim();
        }

        var conn = await _db.GetConnectionAsync();
        await conn.UpdateAsync(turno);

        return new CajaResult(true, $"Turno #{turno.Id} cerrado correctamente.", turno);
    }

    public async Task ActualizarRutaPdfTurnoAsync(int turnoId, string rutaPdf)
    {
        if (string.IsNullOrWhiteSpace(rutaPdf))
        {
            return;
        }

        var conn = await _db.GetConnectionAsync();
        var turno = await conn.FindAsync<TurnoCaja>(turnoId);
        if (turno is not null)
        {
            turno.RutaPdfCierre = rutaPdf.Trim();
            await conn.UpdateAsync(turno);
        }
    }

    private static bool EsEfectivo(string? metodo) =>
        string.IsNullOrWhiteSpace(metodo) ||
        string.Equals(metodo.Trim(), "Efectivo", StringComparison.OrdinalIgnoreCase);
}
