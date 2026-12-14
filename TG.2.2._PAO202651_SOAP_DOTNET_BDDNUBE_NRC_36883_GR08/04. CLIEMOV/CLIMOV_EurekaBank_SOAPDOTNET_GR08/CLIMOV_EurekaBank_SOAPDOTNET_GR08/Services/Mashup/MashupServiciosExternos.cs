using System.Net.Http.Json;
using System.Text.RegularExpressions;
using QRCoder;

namespace CLIMOV_EurekaBank_SOAPDOTNET_GR08.Services.Mashup
{
    /// <summary>Tipos de cambio con Frankfurter API v2, consultada directamente desde la app (taller, Parte V).</summary>
    public static class TipoCambioService
    {
        public static readonly string[] Monedas = { "USD", "EUR", "GBP", "JPY", "CAD", "CHF", "COP", "PEN", "MXN", "BRL" };

        private static readonly HttpClient Http = new() { Timeout = TimeSpan.FromSeconds(15) };

        public sealed record Cotizacion(decimal Tasa, string Fecha);

        public static async Task<Cotizacion> ObtenerTasaAsync(string origen, string destino)
        {
            if (!Monedas.Contains(origen) || !Monedas.Contains(destino))
                throw new ArgumentException("Moneda no soportada.");
            if (origen == destino)
                return new Cotizacion(1m, DateTime.Today.ToString("yyyy-MM-dd"));

            var r = await Http.GetFromJsonAsync<Respuesta>($"https://api.frankfurter.dev/v2/rate/{origen}/{destino}");
            if (r == null || r.Rate <= 0)
                throw new InvalidOperationException("No se obtuvo una cotización válida.");
            return new Cotizacion(r.Rate, r.Date ?? "");
        }

        private sealed class Respuesta
        {
            public string? Date { get; set; }
            public decimal Rate { get; set; }
        }
    }

    /// <summary>Utilidades del pago con QR dinamico: lectura del token, imagen del QR e idempotencia.</summary>
    public static class QrPago
    {
        private static readonly Regex TokenSolo = new("^[0-9A-Fa-f]{64}$", RegexOptions.Compiled);
        private static readonly Regex TokenEnUrl = new(@"/PagosQR/Resolver/([0-9A-Fa-f]{64})/?$", RegexOptions.Compiled | RegexOptions.IgnoreCase);

        /// <summary>
        /// Extrae el token (64 hex) del contenido leido: la URL .../PagosQR/Resolver/{token} o el token solo.
        /// Es solo una ayuda de usabilidad: el servidor siempre verifica token, vigencia y estado.
        /// </summary>
        public static string? ExtraerToken(string? contenido)
        {
            string v = (contenido ?? "").Trim();
            if (TokenSolo.IsMatch(v)) return v.ToUpperInvariant();
            if (Uri.TryCreate(v, UriKind.Absolute, out var uri) &&
                (uri.Scheme == Uri.UriSchemeHttp || uri.Scheme == Uri.UriSchemeHttps))
            {
                var m = TokenEnUrl.Match(uri.AbsolutePath);
                if (m.Success) return m.Groups[1].Value.ToUpperInvariant();
            }
            return null;
        }

        /// <summary>PNG del codigo QR (QRCoder, nivel de correccion Q, igual que el portal web).</summary>
        public static byte[] GenerarPng(string contenido)
        {
            using var generador = new QRCodeGenerator();
            using var datos = generador.CreateQrCode(contenido, QRCodeGenerator.ECCLevel.Q);
            return new PngByteQRCode(datos).GetGraphic(10);
        }

        // Una clave de idempotencia (Guid) por intento de pago de cada solicitud: si el envio falla
        // (red, tiempo agotado) y el cliente reintenta, se reutiliza la misma clave y el servidor no debita dos veces.
        private static readonly Dictionary<string, string> Claves = new();

        public static string ClaveIdempotencia(string token)
        {
            lock (Claves)
            {
                if (!Claves.TryGetValue(token, out var clave))
                {
                    clave = Guid.NewGuid().ToString();
                    Claves[token] = clave;
                }
                return clave;
            }
        }
    }
}
