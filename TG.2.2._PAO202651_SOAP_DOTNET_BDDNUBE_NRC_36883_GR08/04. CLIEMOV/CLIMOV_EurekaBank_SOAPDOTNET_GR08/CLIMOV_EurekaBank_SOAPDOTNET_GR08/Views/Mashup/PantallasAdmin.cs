using System.Globalization;
using CLIMOV_EurekaBank_SOAPDOTNET_GR08.Models.Mashup;
using CLIMOV_EurekaBank_SOAPDOTNET_GR08.Services.Mashup;
using Microsoft.Maui.Controls.Shapes;

namespace CLIMOV_EurekaBank_SOAPDOTNET_GR08.Views.Mashup
{
    // =========================================================================
    // MASHUP - Administrador (establecimiento): registrar, activar/desactivar,
    // generar el QR de cobro (QRCoder) y ver / cancelar solicitudes.
    // =========================================================================

    public sealed class EstablecimientosScreen : MashupPage
    {
        private readonly Entry _nombre = Campo("Nombre comercial");
        private readonly Entry _ruc = Campo("RUC (13 dígitos)", Keyboard.Numeric);
        private readonly Entry _direccion = Campo("Dirección (opcional)");
        private readonly Entry _telefono = Campo("Teléfono (opcional)", Keyboard.Telephone);
        private readonly Entry _correo = Campo("Correo (opcional)", Keyboard.Email);
        private readonly Entry _cuenta = Campo("Cuenta receptora (8 dígitos)", Keyboard.Numeric);
        private readonly VerticalStackLayout _lista = new() { Spacing = 8 };
        private bool _cargado;

        public EstablecimientosScreen(MashupContexto ctx) : base(ctx, "Establecimientos")
        {
            var registrar = Boton("➕ Registrar establecimiento");
            registrar.Clicked += async (s, e) => await EjecutarAsync(RegistrarAsync);
            Cuerpo.Children.Add(Tarjeta(Titulo("NUEVO ESTABLECIMIENTO"), _nombre, _ruc, _direccion, _telefono, _correo, _cuenta, registrar));
            Cuerpo.Children.Add(Titulo("ESTABLECIMIENTOS REGISTRADOS"));
            Cuerpo.Children.Add(_lista);
        }

        protected override async void OnAppearing()
        {
            base.OnAppearing();
            if (_cargado) return;
            _cargado = true;
            await EjecutarAsync(RecargarAsync);
        }

        private async Task RegistrarAsync()
        {
            var d = new RegistrarEstablecimientoDatos
            {
                NombreComercial = (_nombre.Text ?? "").Trim(),
                IdentificacionTributaria = (_ruc.Text ?? "").Trim(),
                Direccion = Opcional(_direccion.Text),
                Telefono = Opcional(_telefono.Text),
                Correo = Opcional(_correo.Text),
                IdCuentaReceptora = (_cuenta.Text ?? "").Trim()
            };
            // Validaciones de usabilidad (las mismas del portal); las reglas definitivas las aplica el servidor.
            if (d.NombreComercial.Length == 0 || d.NombreComercial.Length > 120)
                throw new MashupApiException(400, "El nombre comercial es obligatorio (máximo 120 caracteres).");
            if (d.IdentificacionTributaria.Length != 13 || !d.IdentificacionTributaria.All(char.IsDigit))
                throw new MashupApiException(400, "El RUC debe tener 13 dígitos.");
            if (d.IdCuentaReceptora.Length != 8 || !d.IdCuentaReceptora.All(char.IsDigit))
                throw new MashupApiException(400, "La cuenta receptora tiene 8 dígitos.");

            var nuevo = await Ctx.Api.RegistrarEstablecimientoAsync(Ctx.Usuario, d);
            foreach (var c in new[] { _nombre, _ruc, _direccion, _telefono, _correo, _cuenta }) c.Text = "";
            await DisplayAlert("Establecimiento", $"Se registró \"{nuevo.NombreComercial}\" con el id {nuevo.IdEstablecimiento}.", "Aceptar");
            await RecargarAsync();
        }

        private static string? Opcional(string? v) => string.IsNullOrWhiteSpace(v) ? null : v.Trim();

        protected override async Task RecargarAsync()
        {
            var lista = await Ctx.Api.EstablecimientosAsync(Ctx.Usuario, soloActivos: false);
            _lista.Children.Clear();
            if (lista.Count == 0) _lista.Children.Add(Texto("No hay establecimientos registrados.", 14, "#757575"));
            foreach (var e in lista)
            {
                var est = e;
                var cambiar = Boton(est.Activo ? "Desactivar" : "Activar", est.Activo ? "#FFEBEE" : "#E8F5E9", est.Activo ? "#C62828" : "#2E7D32");
                cambiar.Clicked += async (s, a) => await EjecutarAsync(async () =>
                {
                    if (!await DisplayAlert("Establecimiento", $"¿{(est.Activo ? "Desactivar" : "Activar")} \"{est.NombreComercial}\"?", "Sí", "No"))
                        return;
                    await Ctx.Api.CambiarEstadoEstablecimientoAsync(Ctx.Usuario, est.IdEstablecimiento, !est.Activo);
                    await RecargarAsync();
                });
                var contacto = string.Join(" • ", new[] { est.Direccion, est.Telefono, est.Correo }.Where(x => !string.IsNullOrWhiteSpace(x)));
                var filas = new List<View>
                {
                    Texto($"{est.IdEstablecimiento} - {est.NombreComercial}", 15, "#212121", true),
                    Texto($"RUC {est.IdentificacionTributaria} • cuenta {est.IdCuentaReceptora}", 12, "#616161")
                };
                if (contacto.Length > 0) filas.Add(Texto(contacto, 12, "#757575")); // sin linea vacia si no hay datos de contacto
                filas.Add(Texto(est.Activo ? "ACTIVO" : "INACTIVO", 12, est.Activo ? "#2E7D32" : "#C62828", true));
                filas.Add(cambiar);
                _lista.Children.Add(Tarjeta(filas.ToArray()));
            }
        }
    }

    /// <summary>Genera una solicitud de cobro (QR dinamico) y muestra la imagen del QR.</summary>
    public sealed class GenerarQRScreen : MashupPage
    {
        private readonly Picker _establecimiento = Selector("Seleccione el establecimiento...");
        private readonly Entry _importe = Campo("Importe (0,01 a 100.000,00)", Keyboard.Numeric);
        private readonly Entry _descripcion = Campo("Descripción (opcional, máx. 100)");
        private List<EstablecimientoDto> _establecimientos = new();
        private bool _cargado;

        public GenerarQRScreen(MashupContexto ctx) : base(ctx, "Generar QR de cobro")
        {
            _descripcion.MaxLength = 100;
            var generar = Boton("🔳 Generar QR");
            generar.Clicked += async (s, e) => await EjecutarAsync(GenerarAsync);
            Cuerpo.Children.Add(Tarjeta(Titulo("DATOS DEL COBRO"), _establecimiento, _importe, _descripcion, generar));
            Cuerpo.Children.Add(Texto("Solo se listan establecimientos activos. El QR caduca según la vigencia que fija el servidor.", 12, "#757575"));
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
            _establecimientos = await Ctx.Api.EstablecimientosAsync(Ctx.Usuario, soloActivos: true);
            _establecimiento.ItemsSource = _establecimientos.Select(e => e.Display).ToList();
            if (_establecimientos.Count > 0) _establecimiento.SelectedIndex = 0;
        }

        private async Task GenerarAsync()
        {
            if (_establecimiento.SelectedIndex < 0)
                throw new MashupApiException(400, "Seleccione el establecimiento.");
            if (!decimal.TryParse((_importe.Text ?? "").Replace(',', '.'), NumberStyles.Number, CultureInfo.InvariantCulture, out var importe)
                || importe < 0.01m || importe > 100000m)
                throw new MashupApiException(400, "El importe debe estar entre 0,01 y 100.000,00.");

            var est = _establecimientos[_establecimiento.SelectedIndex];
            var solicitud = await Ctx.Api.CrearSolicitudAsync(Ctx.Usuario, est.IdEstablecimiento, importe,
                string.IsNullOrWhiteSpace(_descripcion.Text) ? null : _descripcion.Text.Trim());
            Ir(new QRGeneradoScreen(Ctx, solicitud));
        }
    }

    /// <summary>Imagen del QR (URL .../PagosQR/Resolver/{token}) para mostrarla en la caja del comercio.</summary>
    public sealed class QRGeneradoScreen : MashupPage
    {
        public QRGeneradoScreen(MashupContexto ctx, SolicitudDto s) : base(ctx, "QR de cobro")
        {
            string url = MashupApi.UrlPago(s.Token);
            byte[] png = QrPago.GenerarPng(url);
            var imagen = new Image
            {
                Source = ImageSource.FromStream(() => new MemoryStream(png)),
                WidthRequest = 280,
                HeightRequest = 280,
                HorizontalOptions = LayoutOptions.Center,
                AutomationId = "ImagenQR"
            };
            var copiar = Boton("📋 Copiar token", "#ECEFF1", "#37474F");
            copiar.Clicked += async (a, e) =>
            {
                await Clipboard.Default.SetTextAsync(s.Token);
                await DisplayAlert("QR", "Token copiado al portapapeles.", "Aceptar");
            };
            var otro = Boton("Generar otro QR");
            otro.Clicked += (a, e) => Ir(new GenerarQRScreen(Ctx));
            var solicitudes = Boton("Ver solicitudes", "#ECEFF1", "#37474F");
            solicitudes.Clicked += (a, e) => Ir(new SolicitudesScreen(Ctx));

            Cuerpo.Children.Add(Tarjeta(
                Texto(s.NombreComercial, 17, "#212121", true),
                Texto(Dinero(s.Importe, s.Moneda), 24, "#1565C0", true),
                Texto(string.IsNullOrWhiteSpace(s.Descripcion) ? "" : "Concepto: " + s.Descripcion, 13, "#424242"),
                new Border
                {
                    BackgroundColor = Colors.White,
                    Stroke = Color.FromArgb("#E0E0E0"),
                    StrokeShape = new RoundRectangle { CornerRadius = 8 },
                    Padding = 8,
                    HorizontalOptions = LayoutOptions.Center,
                    Content = imagen
                },
                Texto("Estado: " + s.Estado, 13, ColorEstado(s.Estado), true),
                Texto("Vence: " + Fecha(s.FechaExpiracionUtc), 12, "#757575"),
                Texto("Token: " + s.Token, 11, "#757575"),
                Texto(url, 10, "#9E9E9E"),
                copiar));
            Cuerpo.Children.Add(otro);
            Cuerpo.Children.Add(solicitudes);
        }
    }

    public sealed class SolicitudesScreen : MashupPage
    {
        private readonly VerticalStackLayout _lista = new() { Spacing = 8 };
        private bool _cargado;

        public SolicitudesScreen(MashupContexto ctx) : base(ctx, "Solicitudes de cobro")
        {
            Cuerpo.Children.Add(_lista);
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
            var lista = await Ctx.Api.SolicitudesAsync(Ctx.Usuario);
            _lista.Children.Clear();
            if (lista.Count == 0) _lista.Children.Add(Texto("No hay solicitudes registradas.", 14, "#757575"));
            foreach (var item in lista)
            {
                var s = item;
                var tarjeta = Tarjeta(
                    Texto(s.NombreComercial, 15, "#212121", true),
                    Texto(Dinero(s.Importe, s.Moneda) + (string.IsNullOrWhiteSpace(s.Descripcion) ? "" : " • " + s.Descripcion), 14, "#1565C0", true),
                    Texto($"Creada {Fecha(s.FechaCreacionUtc)} • vence {Fecha(s.FechaExpiracionUtc)}", 12, "#757575"),
                    Texto(s.Estado, 12, ColorEstado(s.Estado), true));
                var acciones = new List<Button>();
                if (string.Equals(s.Estado, "PENDIENTE", StringComparison.OrdinalIgnoreCase))
                {
                    var ver = Boton("Ver QR");
                    ver.Clicked += (a, e) => Ir(new QRGeneradoScreen(Ctx, s));
                    var cancelar = Boton("Cancelar", "#FFEBEE", "#C62828");
                    cancelar.Clicked += async (a, e) => await EjecutarAsync(async () =>
                    {
                        if (!await DisplayAlert("Cancelar solicitud", $"¿Cancelar el cobro de {Dinero(s.Importe, s.Moneda)}?", "Sí, cancelar", "No"))
                            return;
                        await Ctx.Api.CancelarSolicitudAsync(Ctx.Usuario, s.Token);
                        await DisplayAlert("Solicitud", "Solicitud cancelada.", "Aceptar");
                        await RecargarAsync();
                    });
                    acciones.Add(ver);
                    acciones.Add(cancelar);
                }
                if (!string.IsNullOrWhiteSpace(s.ReferenciaPago))
                {
                    var comprobante = Boton("Ver comprobante", "#E8F5E9", "#2E7D32");
                    comprobante.Clicked += (a, e) => Ir(new ComprobanteScreen(Ctx, s.ReferenciaPago!));
                    acciones.Add(comprobante);
                }
                if (acciones.Count > 0)
                {
                    // Botones en columnas iguales que ocupan todo el ancho, como el resto de botones.
                    var fila = new Grid { ColumnSpacing = 8 };
                    for (var i = 0; i < acciones.Count; i++)
                    {
                        fila.ColumnDefinitions.Add(new ColumnDefinition(GridLength.Star));
                        fila.Add(acciones[i], i, 0);
                    }
                    ((VerticalStackLayout)tarjeta.Content!).Children.Add(fila);
                }
                _lista.Children.Add(tarjeta);
            }
        }
    }
}
