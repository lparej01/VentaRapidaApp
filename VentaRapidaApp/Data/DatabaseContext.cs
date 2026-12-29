using SQLite;
using VentaRapidaApp.Models;

namespace VentaRapidaApp.Data;

public class DatabaseContext
{
    public const string DbFileName = "ventarapida.db3";

    private readonly SemaphoreSlim _initLock = new(1, 1);
    private SQLiteAsyncConnection? _connection;
    private bool _initialized;

    public string DatabasePath => Path.Combine(FileSystem.AppDataDirectory, DbFileName);

    public async Task<SQLiteAsyncConnection> GetConnectionAsync()
    {
        await EnsureInitializedAsync();
        return _connection!;
    }

    public async Task EnsureInitializedAsync()
    {
        if (_initialized && _connection is not null)
        {
            return;
        }

        await _initLock.WaitAsync();
        try
        {
            if (_initialized && _connection is not null)
            {
                return;
            }

            var dbDirectory = Path.GetDirectoryName(DatabasePath);
            if (!string.IsNullOrWhiteSpace(dbDirectory))
            {
                Directory.CreateDirectory(dbDirectory);
            }

            SQLitePCL.Batteries_V2.Init();

            _connection = new SQLiteAsyncConnection(
                DatabasePath,
                SQLiteOpenFlags.ReadWrite | SQLiteOpenFlags.Create | SQLiteOpenFlags.SharedCache);

            // Mejora concurrencia y estabilidad en operaciones locales
            await _connection.ExecuteScalarAsync<string>("PRAGMA journal_mode=WAL;");
            await _connection.ExecuteAsync("PRAGMA foreign_keys=ON;");

            await _connection.CreateTablesAsync(
                CreateFlags.None,
                typeof(Usuario),
                typeof(TurnoCaja),
                typeof(GastoOperativo),
                typeof(Categoria),
                typeof(Producto),
                typeof(Insumo),
                typeof(RecetaItem),
                typeof(Complemento),
                typeof(Modificador),
                typeof(ProductoModificador),
                typeof(Compra),
                typeof(CompraDetalle),
                typeof(Venta),
                typeof(VentaDetalle),
                typeof(LicenciaConfig)
            );

            _initialized = true;
        }
        finally
        {
            _initLock.Release();
        }
    }

    public async Task RunInTransactionAsync(Func<SQLiteConnection, Task> action)
    {
        var conn = await GetConnectionAsync();
        await conn.RunInTransactionAsync(tran =>
        {
            action(tran).GetAwaiter().GetResult();
        });
    }

    /// <summary>
    /// Fuerza el volcado de WAL al archivo principal antes de copiar un respaldo.
    /// </summary>
    public async Task CheckpointAsync()
    {
        if (_connection is null)
        {
            return;
        }

        try
        {
            await _connection.ExecuteAsync("PRAGMA wal_checkpoint(TRUNCATE);");
        }
        catch
        {
            // En caso de que no esté en modo WAL o el archivo no esté activo
        }
    }

    /// <summary>
    /// Cierra la conexión actual para permitir reemplazar el archivo .db3 durante una restauración.
    /// </summary>
    public async Task CloseAndResetAsync()
    {
        await _initLock.WaitAsync();
        try
        {
            if (_connection is not null)
            {
                await CheckpointAsync();
                await _connection.CloseAsync();
                _connection = null;
            }

            _initialized = false;
        }
        finally
        {
            _initLock.Release();
        }
    }
}