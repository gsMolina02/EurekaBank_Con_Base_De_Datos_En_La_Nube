using System.Globalization;
using System.Net.Http.Json;
using System.Text.Json;

namespace CLIMOV_EurekaBank_RESTDOTNET_GR08.Services
{
    /// <summary>
    /// Cliente de la API RESTful EurekaBank (/api/coreBancario) con HttpClient + System.Text.Json.
    /// Reemplaza a los proxies SOAP de TG.2.2 conservando la misma API publica que usan las vistas.
    /// </summary>
    public sealed class EurekaBankClient
    {
        // URL del servidor configurable (LAN, adb reverse o tunel Cloudflare). Se escribe en el campo "Servidor"
        // del login y la app la recuerda (Preferences); en el repositorio queda localhost.
        public static string BaseUrl { get; set; } = "http://localhost:5000";

        private const string ClaveServidor = "servidor_rest";

        /// <summary>Carga el servidor que se uso la ultima vez (si hay uno guardado en el telefono).</summary>
        public static void CargarServidorGuardado()
        {
            try
            {
                string guardado = Preferences.Default.Get(ClaveServidor, "");
                if (!string.IsNullOrWhiteSpace(guardado)) BaseUrl = guardado;
            }
            catch (Exception)
            {
                // Sin Preferences disponibles se usa el valor por defecto
            }
        }

        /// <summary>Guarda el servidor actual para la proxima vez (se llama cuando el servidor respondio).</summary>
        public static void GuardarServidor()
        {
            try
            {
                Preferences.Default.Set(ClaveServidor, BaseUrl);
            }
            catch (Exception)
            {
                // No poder guardar no impide usar la app
            }
        }

        private const int PuertoPorDefecto = 5000;
        private const string EmpleadoDefault = "0001";
        private static readonly JsonSerializerOptions JsonOpts = new(JsonSerializerDefaults.Web);
        private static readonly HttpClient Http = new() { Timeout = TimeSpan.FromSeconds(60) };

        /// <summary>
        /// "http(s)://host[:puerto]/api/coreBancario/". Sin puerto en http se asume 5000 (Kestrel);
        /// una URL https de tunel se usa tal cual (el portal web reenvia /api/coreBancario al servidor).
        /// </summary>
        private static string ApiRoot() => ServidorRaiz() + "/api/coreBancario/";

        /// <summary>"http(s)://host:puerto" del servidor REST (sin barra final). Tambien lo usa el MASHUP (/api/mashup).</summary>
        public static string ServidorRaiz()
        {
            string v = (BaseUrl ?? "").Trim().TrimEnd('/');
            int idx = v.IndexOf("/api/", StringComparison.OrdinalIgnoreCase);
            if (idx >= 0) v = v.Substring(0, idx);
            if (!v.StartsWith("http://", StringComparison.OrdinalIgnoreCase) &&
                !v.StartsWith("https://", StringComparison.OrdinalIgnoreCase))
            {
                v = (v.Contains(".trycloudflare.com") ? "https://" : "http://") + v;
            }
            if (Uri.TryCreate(v, UriKind.Absolute, out var uri) && uri.Scheme == Uri.UriSchemeHttp &&
                uri.IsDefaultPort && !v.EndsWith(":80"))
            {
                v = $"{uri.Scheme}://{uri.Host}:{PuertoPorDefecto}";
            }
            return v.TrimEnd('/');
        }

        private static async Task<T?> GetAsync<T>(string ruta)
        {
            using var resp = await Enviar(() => Http.GetAsync(ApiRoot() + ruta));
            resp.EnsureSuccessStatusCode();
            return await resp.Content.ReadFromJsonAsync<T>(JsonOpts);
        }

        private static async Task<T?> PostAsync<T>(string ruta, object cuerpo)
        {
            using var resp = await Enviar(() => Http.PostAsJsonAsync(ApiRoot() + ruta, cuerpo, JsonOpts));
            resp.EnsureSuccessStatusCode();
            return await resp.Content.ReadFromJsonAsync<T>(JsonOpts);
        }

        private static async Task<HttpResponseMessage> Enviar(Func<Task<HttpResponseMessage>> llamada)
        {
            try
            {
                return await llamada();
            }
            catch (TaskCanceledException ex)
            {
                throw new HttpRequestException($"Tiempo de espera agotado al conectar a {BaseUrl}. Verifica que el servidor esté activo.", ex);
            }
            catch (HttpRequestException ex)
            {
                throw new HttpRequestException($"Error al conectar a {BaseUrl}: {ex.Message}", ex);
            }
        }

        // ------------------------------------------------------------ POST /login
        public async Task<bool> LoginAsync(string usuario, string clave)
        {
            var resp = await PostAsync<LoginDto>("login", new { usuario, clave });
            return resp?.Success == true;
        }

        // ------------------------------------------------------------ GET /cuentas
        public async Task<List<AccountSummary>> GetAccountsAsync()
        {
            try
            {
                var cuentas = await GetAsync<List<CuentaDto>>("cuentas") ?? new List<CuentaDto>();
                return cuentas
                    .Where(c => !string.IsNullOrWhiteSpace(c.Cuenta))
                    .Select(c => new AccountSummary(c.Cuenta, c.Cliente, c.Moneda, c.Saldo, c.Estado, c.ContMov))
                    .ToList();
            }
            catch (Exception ex)
            {
                System.Diagnostics.Debug.WriteLine($"[EurekaBankClient] Error al obtener cuentas: {ex.Message}");
                throw;
            }
        }

        // ------------------------------------------------------------ GET /movimientos/{cuenta}
        /// <summary>Movimientos del mas reciente al mas antiguo, con el saldo resultante de cada uno.</summary>
        public async Task<List<MovementSummary>> GetMovementsAsync(string account)
        {
            try
            {
                string cuenta = Uri.EscapeDataString((account ?? "").Trim());
                var movsTask = GetAsync<List<MovimientoDto>>("movimientos/" + cuenta);
                var cuentaTask = GetAsync<CuentaDto>("cuenta/" + cuenta);
                await Task.WhenAll(movsTask, cuentaTask);

                var dtos = (movsTask.Result ?? new List<MovimientoDto>()).OrderBy(m => m.Nromov).ToList();
                decimal saldo = cuentaTask.Result?.Saldo ?? 0m;

                var lista = new List<MovementSummary>();
                for (int i = dtos.Count - 1; i >= 0; i--)
                {
                    var m = dtos[i];
                    string tipo = m.Tipo ?? "";
                    string referencia = "";
                    int sep = tipo.IndexOf(" | ", StringComparison.Ordinal);
                    if (sep >= 0)
                    {
                        referencia = tipo.Substring(sep + 3).Trim();
                        tipo = tipo.Substring(0, sep).Trim();
                    }
                    decimal importe = string.Equals(m.Accion, "INGRESO", StringComparison.OrdinalIgnoreCase) ? m.Importe : -m.Importe;
                    lista.Add(new MovementSummary(tipo, importe, m.Fecha, referencia, saldo));
                    saldo -= importe;
                }
                return lista;
            }
            catch (Exception ex)
            {
                System.Diagnostics.Debug.WriteLine($"[EurekaBankClient] Error al obtener movimientos: {ex.Message}");
                throw;
            }
        }

        public Task<List<string>> GetMovementTypesAsync()
            => Task.FromResult(new List<string> { "DEPOSITO", "RETIRO", "TRANSFERENCIA" });

        // ------------------------------------------------------------ POST /deposito | /retiro | /transferencia
        public async Task<OperationResult> ProcessMovementAsync(string tipo, string cuentaOrigen, string cuentaDestino, decimal importe)
        {
            try
            {
                OperacionDto? r = (tipo ?? "").Trim().ToUpperInvariant() switch
                {
                    "DEPOSITO" => await PostAsync<OperacionDto>("deposito", new { cuenta = cuentaOrigen, importe, codEmp = EmpleadoDefault }),
                    "RETIRO" => await PostAsync<OperacionDto>("retiro", new { cuenta = cuentaOrigen, importe, codEmp = EmpleadoDefault }),
                    "TRANSFERENCIA" => await PostAsync<OperacionDto>("transferencia", new { cuentaOrigen, cuentaDestino, importe, codEmp = EmpleadoDefault }),
                    _ => new OperacionDto { Success = false, Message = "Tipo de movimiento no válido." }
                };

                if (r == null) return new OperationResult(-1, "Respuesta vacía del servidor REST.");
                if (!r.Success) return new OperationResult(-1, r.Message);

                string detalle = string.Format(CultureInfo.CurrentCulture,
                    "{0}\nN° movimiento: {1}\nNuevo saldo: $ {2:N2}", r.Message, r.Nromov, r.NuevoSaldo);
                return new OperationResult(1, detalle);
            }
            catch (Exception ex)
            {
                return new OperationResult(-1, ex.Message ?? "No se pudo conectar al servicio REST.");
            }
        }

        // ------------------------------------------------------------ DTOs JSON del servidor
        private sealed class LoginDto { public bool Success { get; set; } public string Message { get; set; } = ""; }

        private sealed class CuentaDto
        {
            public string Cuenta { get; set; } = "";
            public string Cliente { get; set; } = "";
            public decimal Saldo { get; set; }
            public string Moneda { get; set; } = "";
            public string Estado { get; set; } = "";
            public int ContMov { get; set; }
        }

        private sealed class MovimientoDto
        {
            public string Cuenta { get; set; } = "";
            public int Nromov { get; set; }
            public DateTime Fecha { get; set; }
            public string Tipo { get; set; } = "";
            public string Accion { get; set; } = "";
            public decimal Importe { get; set; }
        }

        private sealed class OperacionDto
        {
            public bool Success { get; set; }
            public string Message { get; set; } = "";
            public decimal NuevoSaldo { get; set; }
            public int Nromov { get; set; }
            public string? Titular { get; set; }
        }
    }

    public sealed record AccountSummary(string Codigo, string NombreCliente, string Moneda, decimal Saldo, string Estado, int ContMov)
    {
        /// <summary>La API REST no expone el email del cliente (se mantiene para compatibilidad con las vistas).</summary>
        public string Email => string.Empty;
        public bool EsSoles => false;
        public string SimboloMoneda => "$";
        public string NombreMoneda => string.IsNullOrWhiteSpace(Moneda) ? "Dolares" : Moneda;
        public string MonedaCompleta => $"{NombreMoneda} ({SimboloMoneda})";

        public string ClienteMoneda => $"{NombreCliente} • {MonedaCompleta}";
        public string SaldoTexto => $"Saldo: {SimboloMoneda} {Saldo:N2}";
        public string EstadoEmail => $"{Estado} • {ContMov} movimientos";

        public string DisplayTransferencia => $"{Codigo} - {NombreCliente} [{MonedaCompleta}] • Saldo: {SimboloMoneda} {Saldo:N2}";
        public string DisplayPicker => $"{Codigo} - {NombreCliente} [{MonedaCompleta}]";
    }

    public sealed record MovementSummary(string Tipo, decimal Importe, DateTime FechaReal, string ReferenciaBase, decimal Saldo)
    {
        public string TipoImporte => $"{Tipo} {(Importe >= 0 ? "+" : string.Empty)}{Importe:N2}";
        public string Fecha => FechaReal == DateTime.MinValue ? string.Empty : FechaReal.ToString("dd/MM/yyyy HH:mm", CultureInfo.CurrentCulture);
        public string Referencia => string.IsNullOrWhiteSpace(ReferenciaBase) ? string.Empty : $"Ref: {ReferenciaBase}";
        public string SaldoTexto => $"Saldo: $ {Saldo:N2}";
        public Color Color => Importe >= 0 ? Color.FromArgb("#388E3C") : Color.FromArgb("#D32F2F");
    }

    public sealed record OperationResult(int Codigo, string Mensaje)
    {
        public bool Success => Codigo == 1;
    }
}
