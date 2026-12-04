using Microsoft.Data.SqlClient;

namespace WS_EuBank_RESTDOTNET_GR08.DB
{
    /// <summary>
    /// Clase de acceso a datos ADO.NET (Microsoft.Data.SqlClient) hacia SQL Server en la nube (AWS RDS - Grupo 08 / NRC 36883).
    /// Prioridad de configuracion:
    /// 1) Variable de entorno EUREKABANK_AWS_CONNECTION_STRING (si esta definida)
    /// 2) Cadena ConnectionStrings:EurekaBankDB definida en appsettings.json
    /// 3) Respaldo por defecto con TLS habilitado para AWS RDS for SQL Server
    /// </summary>
    public static class AccesoDB
    {
        private static readonly string DefaultConnectionString =
            "Server=eurekabank-sqlserver.cz8wc8myqc2l.us-east-2.rds.amazonaws.com,1433;Database=eurekabank;User Id=admin;Password=TU_PASSWORD_AWS_RDS;Encrypt=True;TrustServerCertificate=True;Connection Timeout=30;";

        /// <summary>Cadena leida de appsettings.json (la asigna Program.cs al iniciar).</summary>
        public static string? ConfiguredConnectionString { get; set; }

        public static string ObtenerConnectionString()
        {
            string? envConn = Environment.GetEnvironmentVariable("EUREKABANK_AWS_CONNECTION_STRING");
            if (!string.IsNullOrWhiteSpace(envConn))
            {
                return envConn;
            }

            return !string.IsNullOrWhiteSpace(ConfiguredConnectionString)
                ? ConfiguredConnectionString
                : DefaultConnectionString;
        }

        /// <summary>Host configurado (para mensajes de diagnostico, sin exponer credenciales).</summary>
        public static string ObtenerHost()
        {
            try
            {
                return new SqlConnectionStringBuilder(ObtenerConnectionString()).DataSource;
            }
            catch
            {
                return "(cadena de conexion invalida)";
            }
        }

        public static async Task<SqlConnection> ObtenerConexionAsync()
        {
            var cn = new SqlConnection(ObtenerConnectionString());
            try
            {
                await cn.OpenAsync();
                return cn;
            }
            catch (Exception ex)
            {
                await cn.DisposeAsync();
                throw new InvalidOperationException(
                    $"ERROR, no se tiene acceso al servidor SQL Server en AWS RDS ({ObtenerHost()}): {ex.Message}", ex);
            }
        }
    }
}
