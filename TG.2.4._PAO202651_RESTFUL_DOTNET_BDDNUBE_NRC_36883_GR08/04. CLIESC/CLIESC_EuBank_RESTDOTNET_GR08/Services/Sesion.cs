using CLIESC_EuBank_RESTDOTNET_GR08.Models;

namespace CLIESC_EuBank_RESTDOTNET_GR08.Services
{
    /// <summary>
    /// Estado compartido del cliente de escritorio: un unico proxy REST (HttpClient reutilizado)
    /// y la regla para identificar la cuenta principal del usuario autenticado.
    /// </summary>
    public static class Sesion
    {
        public static EuBankApiService Api { get; private set; } = new EuBankApiService();

        /// <summary>Vuelve a crear el proxy REST con el servidor actual (despues de "Cambiar servidor").</summary>
        public static void Reconectar()
        {
            var anterior = Api;
            Api = new EuBankApiService();
            anterior.Dispose();
        }

        /// <summary>
        /// Cuenta principal del usuario: la primera cuyo titular contiene el nombre de usuario
        /// (misma regla que los clientes de TG.2.2); si no hay coincidencia, la primera cuenta.
        /// </summary>
        public static Account? CuentaPrincipal(List<Account> cuentas, string? usuario)
        {
            if (cuentas == null || cuentas.Count == 0) return null;
            string u = (usuario ?? "").Trim().ToLowerInvariant();
            return cuentas.FirstOrDefault(c => u.Length > 0 && (c.NombreCliente ?? "").ToLowerInvariant().Contains(u))
                   ?? cuentas[0];
        }
    }
}
