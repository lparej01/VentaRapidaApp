using System.Security.Cryptography;
using VentaRapidaApp.Data;
using VentaRapidaApp.Models;

namespace VentaRapidaApp.Services;

public record AuthResult(bool Exito, Usuario? Usuario, string Mensaje);

public class AuthService
{
    private const int SaltSize = 16;
    private const int HashSize = 32;
    private const int Iterations = 100_000;

    private readonly DatabaseContext _db;
    private readonly SemaphoreSlim _seedLock = new(1, 1);
    private bool _seedDone;

    public AuthService(DatabaseContext db)
    {
        _db = db;
    }

    public Usuario? UsuarioActual { get; private set; }

    public bool EstaAutenticado => UsuarioActual is not null;

    public bool EsAdministrador =>
        string.Equals(UsuarioActual?.Rol, "Administrador", StringComparison.OrdinalIgnoreCase);

    public event Action? SesionCambiada;

    public async Task EnsureSeedAsync()
    {
        if (_seedDone)
        {
            return;
        }

        await _seedLock.WaitAsync();
        try
        {
            if (_seedDone)
            {
                return;
            }

            var conn = await _db.GetConnectionAsync();

            var usuariosCount = await conn.Table<Usuario>().CountAsync();
            if (usuariosCount == 0)
            {
                var (hash, salt) = HashPin("1234");
                await conn.InsertAsync(new Usuario
                {
                    Nombre = "Administrador",
                    Rol = "Administrador",
                    PinHash = hash,
                    PinSalt = salt,
                    Activo = true,
                    FechaCreacion = DateTime.Now
                });
            }

            var configCount = await conn.Table<LicenciaConfig>().CountAsync();
            if (configCount == 0)
            {
                await conn.InsertAsync(new LicenciaConfig
                {
                    NombreNegocio = "VentaRapidaApp",
                    EstadoLicencia = "Activa",
                    MetodosPagoHabilitados = "Efectivo,Transferencia,Pago Móvil,Punto de Venta",
                    PermitirDescuentos = true,
                    FechaActualizacion = DateTime.Now
                });
            }

            _seedDone = true;
        }
        finally
        {
            _seedLock.Release();
        }
    }

    public async Task<AuthResult> LoginConPinAsync(string pin)
    {
        var pinLimpio = (pin ?? string.Empty).Trim();
        if (!EsPinValido(pinLimpio))
        {
            return new AuthResult(false, null, "Ingrese un PIN numérico de 4 a 6 dígitos.");
        }

        await EnsureSeedAsync();

        var conn = await _db.GetConnectionAsync();
        var usuariosActivos = await conn.Table<Usuario>()
            .Where(u => u.Activo)
            .ToListAsync();

        foreach (var usuario in usuariosActivos)
        {
            if (VerifyPin(pinLimpio, usuario.PinHash, usuario.PinSalt))
            {
                UsuarioActual = usuario;
                SesionCambiada?.Invoke();
                return new AuthResult(true, usuario, $"Bienvenido, {usuario.Nombre}.");
            }
        }

        return new AuthResult(false, null, "PIN incorrecto o usuario inactivo.");
    }

    public void Logout()
    {
        UsuarioActual = null;
        SesionCambiada?.Invoke();
    }

    public async Task<List<Usuario>> ObtenerUsuariosAsync()
    {
        await EnsureSeedAsync();
        var conn = await _db.GetConnectionAsync();
        return await conn.Table<Usuario>()
            .OrderBy(u => u.Nombre)
            .ToListAsync();
    }

    public async Task<AuthResult> GuardarUsuarioAsync(
        string nombre,
        string rol,
        string pin,
        int? usuarioId = null,
        bool activo = true)
    {
        var nombreLimpio = (nombre ?? string.Empty).Trim();
        if (string.IsNullOrWhiteSpace(nombreLimpio))
        {
            return new AuthResult(false, null, "El nombre de usuario es obligatorio.");
        }

        var pinLimpio = (pin ?? string.Empty).Trim();
        if (!EsPinValido(pinLimpio))
        {
            return new AuthResult(false, null, "El PIN debe tener entre 4 y 6 dígitos numéricos.");
        }

        var rolNormalizado = NormalizarRol(rol);

        await EnsureSeedAsync();
        var conn = await _db.GetConnectionAsync();

        var existentes = await conn.Table<Usuario>().ToListAsync();
        foreach (var otro in existentes)
        {
            if (usuarioId.HasValue && otro.Id == usuarioId.Value)
            {
                continue;
            }

            if (otro.Activo && VerifyPin(pinLimpio, otro.PinHash, otro.PinSalt))
            {
                return new AuthResult(false, null, "Ya existe otro usuario activo con ese mismo PIN.");
            }
        }

        var (hash, salt) = HashPin(pinLimpio);

        if (usuarioId.HasValue)
        {
            var existente = await conn.FindAsync<Usuario>(usuarioId.Value);
            if (existente is null)
            {
                return new AuthResult(false, null, "Usuario no encontrado.");
            }

            if (existente.Rol == "Administrador" && (!activo || rolNormalizado != "Administrador"))
            {
                var otrosAdmins = existentes.Count(u =>
                    u.Id != existente.Id &&
                    u.Activo &&
                    string.Equals(u.Rol, "Administrador", StringComparison.OrdinalIgnoreCase));

                if (otrosAdmins == 0)
                {
                    return new AuthResult(false, null, "Debe permanecer al menos un Administrador activo.");
                }
            }

            existente.Nombre = nombreLimpio;
            existente.Rol = rolNormalizado;
            existente.PinHash = hash;
            existente.PinSalt = salt;
            existente.Activo = activo;

            await conn.UpdateAsync(existente);
            if (UsuarioActual?.Id == existente.Id)
            {
                UsuarioActual = existente;
                SesionCambiada?.Invoke();
            }

            return new AuthResult(true, existente, "Usuario actualizado.");
        }

        var nuevo = new Usuario
        {
            Nombre = nombreLimpio,
            Rol = rolNormalizado,
            PinHash = hash,
            PinSalt = salt,
            Activo = activo,
            FechaCreacion = DateTime.Now
        };

        await conn.InsertAsync(nuevo);
        return new AuthResult(true, nuevo, "Usuario creado correctamente.");
    }

    public async Task<bool> UsaPinInicialPorDefectoAsync()
    {
        await EnsureSeedAsync();
        var conn = await _db.GetConnectionAsync();
        var usuarios = await conn.Table<Usuario>().Where(u => u.Activo).ToListAsync();
        return usuarios.Count == 1 && VerifyPin("1234", usuarios[0].PinHash, usuarios[0].PinSalt);
    }

    public static bool EsPinValido(string pin) =>
        pin.Length is >= 4 and <= 6 && pin.All(char.IsDigit);

    private static string NormalizarRol(string rol) =>
        string.Equals(rol?.Trim(), "Administrador", StringComparison.OrdinalIgnoreCase)
            ? "Administrador"
            : "Cajero";

    private static (string Hash, string Salt) HashPin(string pin)
    {
        var saltBytes = RandomNumberGenerator.GetBytes(SaltSize);
        var hashBytes = Rfc2898DeriveBytes.Pbkdf2(
            pin,
            saltBytes,
            Iterations,
            HashAlgorithmName.SHA256,
            HashSize);

        return (Convert.ToBase64String(hashBytes), Convert.ToBase64String(saltBytes));
    }

    private static bool VerifyPin(string pin, string storedHashBase64, string storedSaltBase64)
    {
        if (string.IsNullOrWhiteSpace(storedHashBase64) || string.IsNullOrWhiteSpace(storedSaltBase64))
        {
            return false;
        }

        try
        {
            var saltBytes = Convert.FromBase64String(storedSaltBase64);
            var expectedHash = Convert.FromBase64String(storedHashBase64);
            var actualHash = Rfc2898DeriveBytes.Pbkdf2(
                pin,
                saltBytes,
                Iterations,
                HashAlgorithmName.SHA256,
                expectedHash.Length);

            return CryptographicOperations.FixedTimeEquals(actualHash, expectedHash);
        }
        catch (FormatException)
        {
            return false;
        }
    }
}
