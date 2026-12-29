namespace VentaRapidaApp.Views;

public partial class TurnoVivoPage : ContentPage
{
    public TurnoVivoPage()
    {
        InitializeComponent();
    }

    private async void OnRegistrarGastoClicked(object? sender, EventArgs e)
    {
        await DisplayAlertAsync("Gasto Operativo", "Aquí conectaremos el registro de gastos en CajaService.", "OK");
    }

    private async void OnIrACierreClicked(object? sender, EventArgs e)
    {
        await Navigation.PushAsync(new CierreCajaPage());
    }
}