using CLIWEB_EuBank_RESTDOTNET_GR08.Models;

namespace CLIWEB_EuBank_RESTDOTNET_GR08.Services;

public interface IEurekaBankRestService
{
    string CurrentServerUrl { get; }
    Task<bool> LoginAsync(string usuario, string clave);
    Task<IReadOnlyList<Account>> GetCuentasAsync();
    IReadOnlyList<string> GetTiposMovimiento();
    Task<IReadOnlyList<Movement>> GetMovimientosAsync(string cuenta);
    Task<IReadOnlyList<Movement>> GetTodosMovimientosAsync();
    Task<OperationResult> ProcesarMovimientoAsync(string tipo, string cuentaOrigen, string? cuentaDestino, decimal importe);
}

/// <summary>
/// Acceso a la API RESTful /api/coreBancario (reemplaza a EurekaBankSoapService de TG.2.2).
/// URL del servidor, en orden de prioridad:
/// 1) variable de entorno EUREKABANK_API_URL
/// 2) RestServices:BaseUrl: %APPDATA%\EurekaBankGR08\portal_TG24_REST_DOTNET.json (lo escribe CONFIGURAR_IP_CLIENTES.ps1)
///    o, si no existe, appsettings.json (localhost:5000)
/// 3) servidor_ip.txt de la raiz del proyecto / http://localhost:5000
/// </summary>
public sealed class EurekaBankRestService : IEurekaBankRestService, IDisposable
{
    private readonly EuBankApiService _api;

    public EurekaBankRestService(IConfiguration configuration)
    {
        string? envUrl = Environment.GetEnvironmentVariable("EUREKABANK_API_URL");
        string? cfgUrl = configuration["RestServices:BaseUrl"];
        string servidor = !string.IsNullOrWhiteSpace(envUrl) ? ServerConfig.Normalizar(envUrl)
                        : !string.IsNullOrWhiteSpace(cfgUrl) ? ServerConfig.Normalizar(cfgUrl)
                        : ServerConfig.ObtenerServidor();
        _api = new EuBankApiService(servidor + ServerConfig.RutaApi);
    }

    public string CurrentServerUrl => _api.BaseUrl;

    public async Task<bool> LoginAsync(string usuario, string clave)
        => (await _api.LoginAsync(usuario, clave)).Success;

    public async Task<IReadOnlyList<Account>> GetCuentasAsync()
        => await _api.GetAllAccountsAsync();

    public IReadOnlyList<string> GetTiposMovimiento()
        => new[] { "DEPOSITO", "RETIRO", "TRANSFERENCIA" };

    public async Task<IReadOnlyList<Movement>> GetMovimientosAsync(string cuenta)
        => await _api.GetMovementsAsync(cuenta);

    public async Task<IReadOnlyList<Movement>> GetTodosMovimientosAsync()
        => await _api.GetAllMovementsAsync();

    public Task<OperationResult> ProcesarMovimientoAsync(string tipo, string cuentaOrigen, string? cuentaDestino, decimal importe)
        => _api.ProcessMovementAsync(new MovementRequest
        {
            Tipo = (tipo ?? "").Trim().ToUpperInvariant(),
            CuentaOrigen = cuentaOrigen,
            CuentaDestino = cuentaDestino,
            Importe = importe
        });

    public void Dispose() => _api.Dispose();
}
