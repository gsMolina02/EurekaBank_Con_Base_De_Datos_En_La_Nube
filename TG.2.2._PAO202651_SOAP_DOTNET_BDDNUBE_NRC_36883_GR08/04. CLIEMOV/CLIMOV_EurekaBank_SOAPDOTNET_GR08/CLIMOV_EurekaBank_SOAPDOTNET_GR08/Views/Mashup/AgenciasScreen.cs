using System.Globalization;
using System.Text.Json;

namespace CLIMOV_EurekaBank_SOAPDOTNET_GR08.Views.Mashup
{
    /// <summary>
    /// Encuentra tu agencia: mapa Leaflet + OSRM Table/Route en un WebView (Resources/Raw/agencias_movil.html,
    /// adaptado de wwwroot/js/agencias.js del portal). La app aporta la ubicacion del GPS y las agencias del servidor.
    /// </summary>
    public sealed class AgenciasScreen : MashupPage
    {
        // Ubicacion de prueba sin GPS (ESPE Sangolqui), la misma del portal web.
        private const double LatPrueba = -0.3125, LonPrueba = -78.4453;
        // Origen https ficticio: OpenStreetMap exige Referer en las teselas y el WebView no lo envia desde file://.
        private const string OrigenPagina = "https://appassets.androidplatform.net/";

        private readonly WebView _web = new() { VerticalOptions = LayoutOptions.Fill };
        private readonly TaskCompletionSource _listo = new();
        private bool _hayUbicacion;

        public AgenciasScreen(MashupContexto ctx) : base(ctx, "Agencias")
        {
            var gps = MashupPage.Boton("📍 Mi ubicación");
            var prueba = MashupPage.Boton("🏫 ESPE", "#ECEFF1", "#37474F");
            var buscar = MashupPage.Boton("🔎 Buscar", "#2E7D32");
            gps.Clicked += async (s, e) => await EjecutarAsync(UbicacionGpsAsync);
            prueba.Clicked += async (s, e) => await EjecutarAsync(() => FijarAsync(LatPrueba, LonPrueba, "de prueba (ESPE)"));
            buscar.Clicked += async (s, e) => await EjecutarAsync(BuscarAsync);

            var botones = new Grid
            {
                Padding = new Thickness(8, 6),
                ColumnSpacing = 6,
                ColumnDefinitions = { new ColumnDefinition(GridLength.Star), new ColumnDefinition(GridLength.Star), new ColumnDefinition(GridLength.Star) }
            };
            botones.Add(gps, 0, 0);
            botones.Add(prueba, 1, 0);
            botones.Add(buscar, 2, 0);

            _web.Navigated += (s, e) => _listo.TrySetResult();
            ReemplazarCuerpo(new Grid
            {
                RowDefinitions = { new RowDefinition(GridLength.Auto), new RowDefinition(GridLength.Star) },
                Children = { botones.Row(0), _web.Row(1) }
            });
            _ = CargarPaginaAsync();
        }

        private async Task CargarPaginaAsync()
        {
            using var stream = await FileSystem.OpenAppPackageFileAsync("agencias_movil.html");
            using var lector = new StreamReader(stream);
            _web.Source = new HtmlWebViewSource { Html = await lector.ReadToEndAsync(), BaseUrl = OrigenPagina };
        }

        private async Task UbicacionGpsAsync()
        {
            var permiso = await Permissions.CheckStatusAsync<Permissions.LocationWhenInUse>();
            if (permiso != PermissionStatus.Granted)
                permiso = await Permissions.RequestAsync<Permissions.LocationWhenInUse>();
            if (permiso != PermissionStatus.Granted)
            {
                await DisplayAlert("Ubicación", "Sin permiso de ubicación. Puede usar la ubicación de prueba (ESPE).", "Aceptar");
                return;
            }

            var pos = await Geolocation.Default.GetLocationAsync(new GeolocationRequest(GeolocationAccuracy.High, TimeSpan.FromSeconds(15)))
                      ?? await Geolocation.Default.GetLastKnownLocationAsync();
            if (pos == null)
            {
                await DisplayAlert("Ubicación", "No fue posible obtener su ubicación (¿GPS apagado?). Use la ubicación de prueba (ESPE).", "Aceptar");
                return;
            }
            await FijarAsync(pos.Latitude, pos.Longitude, "del GPS");
        }

        private async Task FijarAsync(double lat, double lon, string origen)
        {
            await _listo.Task;
            string js = string.Format(CultureInfo.InvariantCulture, "fijarUbicacion({0}, {1}, {2})", lat, lon, JsonSerializer.Serialize(origen));
            await _web.EvaluateJavaScriptAsync(js);
            _hayUbicacion = true;
        }

        private async Task BuscarAsync()
        {
            if (!_hayUbicacion)
            {
                await DisplayAlert("Agencias", "Primero obtenga su ubicación (GPS o ubicación de prueba).", "Aceptar");
                return;
            }
            var agencias = await Ctx.Api.AgenciasAsync();
            string json = JsonSerializer.Serialize(agencias, new JsonSerializerOptions(JsonSerializerDefaults.Web));
            await _listo.Task;
            await _web.EvaluateJavaScriptAsync($"mostrarAgencias({json})");
        }
    }
}
