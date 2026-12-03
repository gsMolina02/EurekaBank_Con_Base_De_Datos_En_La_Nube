using System.Net.Http.Json;
using System.Text.Json;
using CLICON_EuBank_RESTDOTNET_GR08.Models;

namespace CLICON_EuBank_RESTDOTNET_GR08.Services
{
    /// <summary>
    /// Proxy REST hacia /api/coreBancario usando HttpClient + System.Text.Json
    /// (reemplaza a los proxies SOAP LoginServiceClient / MovimientosServiceClient de TG.2.2).
    /// </summary>
    public class EuBankApiService : IDisposable
    {
        private static readonly JsonSerializerOptions JsonOpts = new(JsonSerializerDefaults.Web);
        public const string EmpleadoDefault = "0001";

        private readonly HttpClient _http;
        public string BaseUrl { get; }

        public EuBankApiService() : this(ServerConfig.ObtenerUrlApi()) { }

        public EuBankApiService(string baseUrl)
        {
            BaseUrl = baseUrl.EndsWith("/") ? baseUrl : baseUrl + "/";
            _http = new HttpClient { BaseAddress = new Uri(BaseUrl), Timeout = TimeSpan.FromSeconds(30) };
        }

        // ---------------------------------------------------------------- Login
        public async Task<LoginResponse> LoginAsync(string usuario, string clave)
        {
            var resp = await PostAsync<LoginResponse>("login", new { usuario, clave });
            return resp ?? new LoginResponse { Success = false, Message = "Respuesta vacía del servidor." };
        }

        // ---------------------------------------------------------------- Cuentas
        public async Task<List<Account>> GetAllAccountsAsync()
        {
            var lista = await GetAsync<List<CuentaDto>>("cuentas") ?? new List<CuentaDto>();
            return lista.Select(MapearCuenta).ToList();
        }

        public async Task<Account?> GetAccountAsync(string cuenta)
        {
            using var resp = await EnviarAsync(() => _http.GetAsync("cuenta/" + Uri.EscapeDataString(cuenta.Trim())));
            if (resp.StatusCode == System.Net.HttpStatusCode.NotFound) return null;
            await AsegurarExitoAsync(resp);
            var dto = await resp.Content.ReadFromJsonAsync<CuentaDto>(JsonOpts);
            return dto == null ? null : MapearCuenta(dto);
        }

        private static Account MapearCuenta(CuentaDto c) => new Account
        {
            Codigo = c.Cuenta,
            NombreCliente = c.Cliente,
            Moneda = c.Moneda,
            Saldo = c.Saldo,
            Estado = c.Estado,
            ContMov = c.ContMov
        };

        // ---------------------------------------------------------------- Movimientos
        /// <summary>
        /// Movimientos de una cuenta, del mas reciente al mas antiguo, con el saldo despues de cada movimiento
        /// (se reconstruye hacia atras a partir del saldo actual de la cuenta).
        /// </summary>
        public async Task<List<Movement>> GetMovementsAsync(string cuenta)
        {
            cuenta = (cuenta ?? "").Trim();
            if (cuenta.Length == 0) return new List<Movement>();

            var movsTask = GetAsync<List<MovimientoDto>>("movimientos/" + Uri.EscapeDataString(cuenta));
            var cuentaTask = GetAccountAsync(cuenta);
            await Task.WhenAll(movsTask, cuentaTask);

            var dtos = (movsTask.Result ?? new List<MovimientoDto>()).OrderBy(m => m.Nromov).ToList();
            decimal saldo = cuentaTask.Result?.Saldo ?? 0m;
            string titular = cuentaTask.Result?.NombreCliente ?? "";

            var lista = new List<Movement>();
            for (int i = dtos.Count - 1; i >= 0; i--)
            {
                var m = Mapear(dtos[i]);
                m.NombreCliente = titular;
                m.SaldoActual = saldo;
                saldo -= m.Importe;
                lista.Add(m);
            }
            return lista;
        }

        /// <summary>Movimientos de todas las cuentas (la API REST se consulta cuenta por cuenta).</summary>
        public async Task<List<Movement>> GetAllMovementsAsync()
        {
            var cuentas = await GetAllAccountsAsync();
            var tareas = cuentas.Select(c => GetMovementsAsync(c.Codigo));
            var resultados = await Task.WhenAll(tareas);
            return resultados.SelectMany(x => x)
                .OrderByDescending(m => m.Fecha).ThenBy(m => m.CodigoCuenta).ThenByDescending(m => m.Numero)
                .ToList();
        }

        private static Movement Mapear(MovimientoDto m)
        {
            // El servidor concatena la referencia de transferencias: "Tipo | Para: Nombre (cuenta)"
            string tipo = m.Tipo ?? "";
            string? referencia = null;
            int sep = tipo.IndexOf(" | ", StringComparison.Ordinal);
            if (sep >= 0)
            {
                referencia = tipo.Substring(sep + 3).Trim();
                tipo = tipo.Substring(0, sep).Trim();
            }
            bool ingreso = string.Equals(m.Accion, "INGRESO", StringComparison.OrdinalIgnoreCase);
            return new Movement
            {
                Numero = m.Nromov,
                Fecha = m.Fecha,
                Tipo = tipo,
                Referencia = referencia,
                Accion = m.Accion ?? "",
                Importe = ingreso ? m.Importe : -m.Importe,
                CodigoCuenta = m.Cuenta
            };
        }

        // ---------------------------------------------------------------- Operaciones
        public Task<OperationResult> DepositoAsync(string cuenta, decimal importe)
            => OperarAsync("deposito", new { cuenta, importe, codEmp = EmpleadoDefault });

        public Task<OperationResult> RetiroAsync(string cuenta, decimal importe)
            => OperarAsync("retiro", new { cuenta, importe, codEmp = EmpleadoDefault });

        public Task<OperationResult> TransferenciaAsync(string cuentaOrigen, string cuentaDestino, decimal importe)
            => OperarAsync("transferencia", new { cuentaOrigen, cuentaDestino, importe, codEmp = EmpleadoDefault });

        public Task<OperationResult> ProcessMovementAsync(MovementRequest r) => r.Tipo switch
        {
            "DEPOSITO" => DepositoAsync(r.CuentaOrigen, r.Importe),
            "RETIRO" => RetiroAsync(r.CuentaOrigen, r.Importe),
            "TRANSFERENCIA" => TransferenciaAsync(r.CuentaOrigen, r.CuentaDestino ?? "", r.Importe),
            _ => Task.FromResult(new OperationResult { Success = false, Message = "Tipo de movimiento no válido." })
        };

        private async Task<OperationResult> OperarAsync(string ruta, object cuerpo)
        {
            try
            {
                return await PostAsync<OperationResult>(ruta, cuerpo)
                       ?? new OperationResult { Success = false, Message = "Respuesta vacía del servidor." };
            }
            catch (Exception ex)
            {
                return new OperationResult { Success = false, Message = ex.Message };
            }
        }

        // ---------------------------------------------------------------- HTTP
        private async Task<T?> GetAsync<T>(string ruta)
        {
            using var resp = await EnviarAsync(() => _http.GetAsync(ruta));
            await AsegurarExitoAsync(resp);
            return await resp.Content.ReadFromJsonAsync<T>(JsonOpts);
        }

        private async Task<T?> PostAsync<T>(string ruta, object cuerpo)
        {
            using var resp = await EnviarAsync(() => _http.PostAsJsonAsync(ruta, cuerpo, JsonOpts));
            await AsegurarExitoAsync(resp);
            return await resp.Content.ReadFromJsonAsync<T>(JsonOpts);
        }

        private async Task<HttpResponseMessage> EnviarAsync(Func<Task<HttpResponseMessage>> llamada)
        {
            try
            {
                return await llamada();
            }
            catch (HttpRequestException ex)
            {
                throw new InvalidOperationException($"No se pudo conectar con el servidor REST ({BaseUrl}): {ex.Message}", ex);
            }
            catch (TaskCanceledException ex)
            {
                throw new InvalidOperationException($"Tiempo de espera agotado al contactar el servidor REST ({BaseUrl}).", ex);
            }
        }

        private static async Task AsegurarExitoAsync(HttpResponseMessage resp)
        {
            if (resp.IsSuccessStatusCode) return;
            string detalle = await resp.Content.ReadAsStringAsync();
            try
            {
                using var doc = JsonDocument.Parse(detalle);
                if (doc.RootElement.TryGetProperty("error", out var err)) detalle = err.GetString() ?? detalle;
            }
            catch (JsonException) { }
            throw new InvalidOperationException($"El servidor respondió HTTP {(int)resp.StatusCode}: {detalle}");
        }

        public void Dispose() => _http.Dispose();
    }
}
