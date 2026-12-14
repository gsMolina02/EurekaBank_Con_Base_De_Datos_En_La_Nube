using System.Globalization;
using CLIMOV_EurekaBank_RESTDOTNET_GR08.Models.Mashup;
using CLIMOV_EurekaBank_RESTDOTNET_GR08.Services.Mashup;
using ZXing.Net.Maui;
using ZXing.Net.Maui.Controls;

namespace CLIMOV_EurekaBank_RESTDOTNET_GR08.Views.Mashup
{
    // =========================================================================
    // MASHUP - Cliente: pagar con QR (camara ZXing o token manual), confirmar,
    // comprobante, historial de pagos QR y conversion de divisas (Frankfurter).
    // =========================================================================

    /// <summary>Lee el QR de cobro con la camara. Solo obtiene el token: el pago se confirma en otra pantalla.</summary>
    public sealed class PagarQRScreen : MashupPage
    {
        private readonly Border _marcoCamara;
        private readonly Button _botonCamara;
        private readonly Entry _manual;
        private CameraBarcodeReaderView? _lector;
        private bool _procesando;

        public PagarQRScreen(MashupContexto ctx) : base(ctx, "Pagar con QR")
        {
            _marcoCamara = new Border
            {
                HeightRequest = 320,
                BackgroundColor = Colors.Black,
                StrokeThickness = 0,
                IsVisible = false
            };
            _botonCamara = Boton("📷 Escanear con la cámara");
            _botonCamara.Clicked += async (s, e) => await AlternarCamaraAsync();

            _manual = Campo("Token (64 hex) o URL .../PagosQR/Resolver/{token}");
            var continuar = Boton("Continuar con el token", "#FFFFFF", "#1565C0");
            continuar.BorderColor = Color.FromArgb("#1565C0");
            continuar.BorderWidth = 1;
            continuar.Clicked += async (s, e) => await ContinuarAsync(_manual.Text);

            Cuerpo.Children.Add(Tarjeta(
                Titulo("1. ESCANEE EL QR DEL ESTABLECIMIENTO"),
                Texto("Apunte la cámara al código QR de cobro. El importe lo define el servidor; "
                      + "antes de debitar verá el detalle para confirmarlo.", 12, "#616161"),
                _botonCamara,
                _marcoCamara));
            Cuerpo.Children.Add(Tarjeta(
                Titulo("RESPALDO: PEGAR O ESCRIBIR EL TOKEN"),
                _manual,
                continuar));
        }

        private async Task AlternarCamaraAsync()
        {
            if (_lector != null)
            {
                DetenerCamara();
                return;
            }

            var permiso = await Permissions.CheckStatusAsync<Permissions.Camera>();
            if (permiso != PermissionStatus.Granted)
                permiso = await Permissions.RequestAsync<Permissions.Camera>();
            if (permiso != PermissionStatus.Granted)
            {
                await DisplayAlert("Cámara", "Sin permiso de cámara no se puede escanear. Puede pegar el token manualmente.", "Aceptar");
                return;
            }

            _lector = new CameraBarcodeReaderView
            {
                Options = new BarcodeReaderOptions { Formats = BarcodeFormat.QrCode, AutoRotate = true, Multiple = false },
                IsDetecting = true
            };
            _lector.BarcodesDetected += OnDetectado;
            _marcoCamara.Content = _lector;
            _marcoCamara.IsVisible = true;
            _botonCamara.Text = "⏹ Detener cámara";
        }

        private void DetenerCamara()
        {
            if (_lector != null)
            {
                _lector.IsDetecting = false;
                _lector.BarcodesDetected -= OnDetectado;
                _lector.Handler?.DisconnectHandler();
                _lector = null;
            }
            _marcoCamara.Content = null;
            _marcoCamara.IsVisible = false;
            _botonCamara.Text = "📷 Escanear con la cámara";
        }

        private void OnDetectado(object? sender, BarcodeDetectionEventArgs e)
        {
            string? valor = e.Results?.FirstOrDefault()?.Value;
            if (string.IsNullOrWhiteSpace(valor) || _procesando) return;
            _procesando = true;
            MainThread.BeginInvokeOnMainThread(async () =>
            {
                if (_lector != null) _lector.IsDetecting = false;
                await ContinuarAsync(valor);
                if (_lector != null) _lector.IsDetecting = true;
                _procesando = false;
            });
        }

        private async Task ContinuarAsync(string? contenido)
        {
            string? token = QrPago.ExtraerToken(contenido);
            if (token == null)
            {
                await DisplayAlert("QR no válido",
                    "El código no corresponde a un cobro de EurekaBank (se espera .../PagosQR/Resolver/{token} con 64 caracteres hexadecimales).",
                    "Aceptar");
                return;
            }
            DetenerCamara();
            Ir(new ConfirmarPagoScreen(Ctx, token));
        }

        protected override void OnDisappearing()
        {
            base.OnDisappearing();
            DetenerCamara();
        }
    }

    /// <summary>Muestra la solicitud resuelta por el servidor y ejecuta el pago (sin enviar el importe).</summary>
    public sealed class ConfirmarPagoScreen : MashupPage
    {
        private readonly string _token;
        private readonly VerticalStackLayout _detalle = new() { Spacing = 6 };
        private readonly Picker _cuentas = Selector("Seleccione la cuenta a debitar...");
        private readonly Button _pagar = Boton("✅ Confirmar pago", "#2E7D32");
        private List<CuentaClienteDto> _listaCuentas = new();
        private bool _cargado;

        public ConfirmarPagoScreen(MashupContexto ctx, string token) : base(ctx, "Confirmar pago")
        {
            _token = token;
            _pagar.IsEnabled = false;
            _pagar.Clicked += async (s, e) => await PagarAsync();
            var volver = Boton("Escanear otro QR", "#ECEFF1", "#37474F");
            volver.Clicked += (s, e) => Ir(new PagarQRScreen(Ctx));

            Cuerpo.Children.Add(Tarjeta(Titulo("DETALLE DEL COBRO (DATOS DEL SERVIDOR)"), _detalle));
            Cuerpo.Children.Add(Tarjeta(Titulo("CUENTA ORIGEN"), _cuentas, _pagar));
            Cuerpo.Children.Add(volver);
        }

        protected override async void OnAppearing()
        {
            base.OnAppearing();
            if (_cargado) return;
            _cargado = true;
            await EjecutarAsync(RecargarAsync);
        }

        protected override async Task RecargarAsync()
        {
            _detalle.Children.Clear();
            _pagar.IsEnabled = false;
            SolicitudDto s;
            try
            {
                s = await Ctx.Api.ResolverAsync(Ctx.Usuario, _token);
            }
            catch (MashupApiException ex)
            {
                _detalle.Children.Add(Texto("⚠️ " + ex.Message, 14, "#C62828", true));
                return;
            }

            _detalle.Children.Add(Texto(s.NombreComercial, 18, "#212121", true));
            _detalle.Children.Add(Texto("Importe a pagar: " + Dinero(s.Importe, s.Moneda), 20, "#1565C0", true));
            if (!string.IsNullOrWhiteSpace(s.Descripcion)) _detalle.Children.Add(Texto("Concepto: " + s.Descripcion, 13, "#424242"));
            _detalle.Children.Add(Texto("Vence: " + Fecha(s.FechaExpiracionUtc), 12, "#757575"));
            _detalle.Children.Add(Texto("Estado: " + s.Estado, 13, ColorEstado(s.Estado), true));
            _detalle.Children.Add(Texto("Token: " + s.Token[..12] + "…", 11, "#9E9E9E"));

            _listaCuentas = (await Ctx.Api.CuentasAsync(Ctx.Usuario)).Where(c => c.Estado == "ACTIVO").ToList();
            _cuentas.ItemsSource = _listaCuentas.Select(c => c.Display).ToList();
            if (_listaCuentas.Count > 0) _cuentas.SelectedIndex = 0;

            bool pendiente = string.Equals(s.Estado, "PENDIENTE", StringComparison.OrdinalIgnoreCase);
            _pagar.IsEnabled = pendiente && _listaCuentas.Count > 0;
            if (!pendiente)
                _detalle.Children.Add(Texto("Esta solicitud ya no se puede pagar.", 13, "#C62828", true));
            else if (_listaCuentas.Count == 0)
                _detalle.Children.Add(Texto("No tiene cuentas activas para pagar.", 13, "#C62828", true));
        }

        private async Task PagarAsync()
        {
            if (_cuentas.SelectedIndex < 0) return;
            var cuenta = _listaCuentas[_cuentas.SelectedIndex];
            if (!await DisplayAlert("Confirmar pago", $"¿Debitar el importe del cobro de la cuenta {cuenta.Cuenta}?", "Pagar", "Cancelar"))
                return;

            _pagar.IsEnabled = false;
            await EjecutarAsync(async () =>
            {
                try
                {
                    // La misma clave se reutiliza si este intento se reenvia (p. ej. tras un error de red).
                    var r = await Ctx.Api.PagarAsync(Ctx.Usuario, _token, cuenta.Cuenta, QrPago.ClaveIdempotencia(_token));
                    Ir(new ComprobanteScreen(Ctx, r.Referencia.ToString(), r.Mensaje));
                }
                finally
                {
                    _pagar.IsEnabled = true;
                }
            });
        }
    }

    public sealed class ComprobanteScreen : MashupPage
    {
        private readonly string _referencia;
        private readonly string? _aviso;
        private readonly VerticalStackLayout _datos = new() { Spacing = 6 };
        private bool _cargado;

        public ComprobanteScreen(MashupContexto ctx, string referencia, string? aviso = null) : base(ctx, "Comprobante")
        {
            _referencia = referencia;
            _aviso = aviso;
            Cuerpo.Children.Add(Tarjeta(Titulo("COMPROBANTE DE PAGO QR"), _datos));
            if (ctx.Perfil.EsCliente)
            {
                var historial = Boton("Ver historial de pagos", "#ECEFF1", "#37474F");
                historial.Clicked += (s, e) => Ir(new HistorialPagosScreen(Ctx));
                Cuerpo.Children.Add(historial);
            }
        }

        protected override async void OnAppearing()
        {
            base.OnAppearing();
            if (_cargado) return;
            _cargado = true;
            await EjecutarAsync(RecargarAsync);
        }

        protected override async Task RecargarAsync()
        {
            var c = await Ctx.Api.ComprobanteAsync(Ctx.Usuario, _referencia);
            _datos.Children.Clear();
            if (!string.IsNullOrWhiteSpace(_aviso)) _datos.Children.Add(Texto("✅ " + _aviso, 15, "#2E7D32", true));
            _datos.Children.Add(Texto(Dinero(c.Importe, c.Moneda), 24, "#1565C0", true));
            _datos.Children.Add(Texto("Estado: " + c.Estado, 13, ColorEstado(c.Estado), true));
            _datos.Children.Add(Texto("Fecha: " + Fecha(c.FechaPagoUtc), 13));
            _datos.Children.Add(Texto("Establecimiento: " + c.NombreComercial, 13));
            _datos.Children.Add(Texto("RUC: " + c.IdentificacionTributaria, 13));
            _datos.Children.Add(Texto("Cliente: " + c.Cliente, 13));
            _datos.Children.Add(Texto($"Cuenta origen: {c.CuentaOrigen}  →  destino: {c.CuentaDestino}", 13));
            if (!string.IsNullOrWhiteSpace(c.Descripcion)) _datos.Children.Add(Texto("Concepto: " + c.Descripcion, 13));
            _datos.Children.Add(Texto("Referencia: " + c.Referencia, 11, "#757575"));
        }
    }

    public sealed class HistorialPagosScreen : MashupPage
    {
        private readonly Picker _cuenta = Selector("Todas las cuentas");
        private readonly VerticalStackLayout _lista = new() { Spacing = 8 };
        private List<string> _cuentas = new();
        private bool _cargado;

        public HistorialPagosScreen(MashupContexto ctx) : base(ctx, "Historial de pagos QR")
        {
            _cuenta.SelectedIndexChanged += async (s, e) => { if (_cargado) await EjecutarAsync(CargarPagosAsync); };
            Cuerpo.Children.Add(Tarjeta(Titulo("FILTRAR POR CUENTA"), _cuenta));
            Cuerpo.Children.Add(_lista);
        }

        protected override async void OnAppearing()
        {
            base.OnAppearing();
            if (_cargado) return;
            await EjecutarAsync(RecargarAsync);
            _cargado = true;
        }

        protected override async Task RecargarAsync()
        {
            _cuentas = new List<string> { "Todas las cuentas" };
            _cuentas.AddRange((await Ctx.Api.CuentasAsync(Ctx.Usuario)).Select(c => c.Cuenta));
            _cuenta.ItemsSource = _cuentas;
            _cuenta.SelectedIndex = 0;
            await CargarPagosAsync();
        }

        private async Task CargarPagosAsync()
        {
            string? cuenta = _cuenta.SelectedIndex > 0 ? _cuentas[_cuenta.SelectedIndex] : null;
            var pagos = await Ctx.Api.HistorialAsync(Ctx.Usuario, cuenta);
            _lista.Children.Clear();
            if (pagos.Count == 0)
            {
                _lista.Children.Add(Texto("No hay pagos QR registrados.", 14, "#757575"));
                return;
            }
            foreach (var p in pagos)
            {
                var tarjeta = Tarjeta(
                    Texto(p.NombreComercial, 15, "#212121", true),
                    Texto("- " + Dinero(p.Importe, p.Moneda), 16, "#C62828", true),
                    Texto($"{Fecha(p.FechaPagoUtc)} • cta. {p.CuentaOrigen} • {p.Estado}", 12, "#757575"),
                    Texto("Toque para ver el comprobante", 11, "#1565C0"));
                var referencia = p.Referencia.ToString();
                var tap = new TapGestureRecognizer();
                tap.Tapped += (s, e) => Ir(new ComprobanteScreen(Ctx, referencia));
                tarjeta.GestureRecognizers.Add(tap);
                _lista.Children.Add(tarjeta);
            }
        }
    }

    /// <summary>Conversion informativa con Frankfurter (no modifica saldos ni registra movimientos).</summary>
    public sealed class DivisasScreen : MashupPage
    {
        private readonly Picker _cuenta = Selector("Cantidad manual");
        private readonly Entry _cantidad = Campo("Cantidad a convertir", Keyboard.Numeric);
        private readonly Picker _origen = Selector("Moneda origen");
        private readonly Picker _destino = Selector("Moneda destino");
        private readonly VerticalStackLayout _resultado = new() { Spacing = 4 };
        private List<CuentaClienteDto> _cuentas = new();
        private bool _cargado;

        public DivisasScreen(MashupContexto ctx) : base(ctx, "Conversión de divisas")
        {
            _origen.ItemsSource = TipoCambioService.Monedas;
            _destino.ItemsSource = TipoCambioService.Monedas;
            _origen.SelectedIndex = 0;
            _destino.SelectedIndex = 1;
            _cuenta.SelectedIndexChanged += (s, e) =>
            {
                bool porCuenta = _cuenta.SelectedIndex > 0;
                _cantidad.IsEnabled = _origen.IsEnabled = !porCuenta;
                if (porCuenta)
                {
                    var c = _cuentas[_cuenta.SelectedIndex - 1];
                    _cantidad.Text = c.Saldo.ToString("0.00", CultureInfo.CurrentCulture);
                    _origen.SelectedIndex = 0; // las cuentas de EurekaBank estan en USD
                }
            };
            var convertir = Boton("💱 Convertir");
            convertir.Clicked += async (s, e) => await EjecutarAsync(ConvertirAsync);

            Cuerpo.Children.Add(Tarjeta(
                Titulo("SALDO DE UNA CUENTA PROPIA O CANTIDAD"),
                _cuenta, _cantidad,
                Titulo("DE"), _origen,
                Titulo("A"), _destino,
                convertir));
            Cuerpo.Children.Add(Tarjeta(Titulo("RESULTADO (FRANKFURTER API)"), _resultado));
        }

        protected override async void OnAppearing()
        {
            base.OnAppearing();
            if (_cargado) return;
            _cargado = true;
            await EjecutarAsync(RecargarAsync);
        }

        protected override async Task RecargarAsync()
        {
            _cuentas = Ctx.Perfil.EsCliente ? await Ctx.Api.CuentasAsync(Ctx.Usuario) : new List<CuentaClienteDto>();
            var items = new List<string> { "Cantidad manual" };
            items.AddRange(_cuentas.Select(c => c.Display));
            _cuenta.ItemsSource = items;
            _cuenta.SelectedIndex = 0;
        }

        private async Task ConvertirAsync()
        {
            _resultado.Children.Clear();
            decimal cantidad;
            if (_cuenta.SelectedIndex > 0)
            {
                // El saldo viene del servidor (solo cuentas del cliente autenticado).
                cantidad = _cuentas[_cuenta.SelectedIndex - 1].Saldo;
            }
            else if (!decimal.TryParse((_cantidad.Text ?? "").Replace(',', '.'), NumberStyles.Number, CultureInfo.InvariantCulture, out cantidad))
            {
                cantidad = 0;
            }
            if (cantidad <= 0)
            {
                _resultado.Children.Add(Texto("Ingrese una cantidad mayor que cero o seleccione una cuenta.", 13, "#C62828", true));
                return;
            }

            string origen = TipoCambioService.Monedas[Math.Max(0, _origen.SelectedIndex)];
            string destino = TipoCambioService.Monedas[Math.Max(0, _destino.SelectedIndex)];
            try
            {
                var c = await TipoCambioService.ObtenerTasaAsync(origen, destino);
                decimal resultado = Math.Round(cantidad * c.Tasa, 2);
                _resultado.Children.Add(Texto($"{cantidad:N2} {origen} = {resultado:N2} {destino}", 20, "#1565C0", true));
                _resultado.Children.Add(Texto($"Tasa: 1 {origen} = {c.Tasa:0.######} {destino}", 13));
                _resultado.Children.Add(Texto("Fecha de la tasa: " + c.Fecha, 12, "#757575"));
                _resultado.Children.Add(Texto("Conversión informativa: no modifica saldos.", 11, "#9E9E9E"));
            }
            catch (Exception)
            {
                _resultado.Children.Add(Texto("No fue posible consultar el servicio de tipos de cambio (Frankfurter). Intente más tarde.", 13, "#C62828", true));
            }
        }
    }
}
