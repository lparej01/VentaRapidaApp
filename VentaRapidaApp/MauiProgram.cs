using Microsoft.Extensions.Logging;
using VentaRapidaApp.Data;
using VentaRapidaApp.Services;
using VentaRapidaApp.Views;

namespace VentaRapidaApp;

public static class MauiProgram
{
    public static MauiApp CreateMauiApp()
    {
        var builder = MauiApp.CreateBuilder();
        builder
            .UseMauiApp<App>()
            .ConfigureFonts(fonts =>
            {
                fonts.AddFont("OpenSans-Regular.ttf", "OpenSansRegular");
                fonts.AddFont("OpenSans-Semibold.ttf", "OpenSansSemibold");
            });

#if DEBUG
        builder.Logging.AddDebug();
#endif

        // Datos y servicios
        builder.Services.AddSingleton<DatabaseContext>();
        builder.Services.AddSingleton<AuthService>();
        builder.Services.AddSingleton<CajaService>();
        builder.Services.AddSingleton<VentaService>();
        builder.Services.AddSingleton<InventarioService>();
        builder.Services.AddSingleton<PdfCierreService>();
        builder.Services.AddSingleton<BackupService>();

        // Shell y páginas
        builder.Services.AddSingleton<AppShell>();
        builder.Services.AddTransient<LoginPage>();
        builder.Services.AddTransient<PosPage>();
        builder.Services.AddTransient<TurnoVivoPage>();
        builder.Services.AddTransient<CierreCajaPage>();
        builder.Services.AddTransient<CatalogoInventarioPage>();
        builder.Services.AddTransient<AdminAjustePage>();

        return builder.Build();
    }
}
