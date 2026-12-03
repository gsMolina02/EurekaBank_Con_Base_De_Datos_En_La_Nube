using MySqlConnector;

namespace WS_EuBank_RESTDOTNET_GR08.DB
{
    /// <summary>
    /// Clase de acceso a datos ADO.NET (MySqlConnector) hacia MySQL 8.0 en la nube (AWS RDS - Grupo 08 / NRC 36883).
    /// Prioridad de configuracion:
    /// 1) Variable de entorno EUREKABANK_AWS_CONNECTION_STRING (si esta definida)
    /// 2) Cadena ConnectionStrings:EurekaBankDB definida en appsettings.json
    /// 3) Respaldo por defecto con TLS habilitado para AWS RDS
    /// </summary>
    public static class AccesoDB
    {
        private static readonly string DefaultConnectionString =
            "Server=eurekabank-db.cz8wc8myqc2l.us-east-2.rds.amazonaws.com;Port=3306;Database=eurekabank;Uid=admin;Pwd=TU_PASSWORD_AWS_RDS;CharSet=utf8mb4;SslMode=Required;ConnectionTimeout=30;";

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
                return new MySqlConnectionStringBuilder(ObtenerConnectionString()).Server;
            }
            catch
            {
                return "(cadena de conexion invalida)";
            }
        }

        public static async Task<MySqlConnection> ObtenerConexionAsync()
        {
            var cn = new MySqlConnection(ObtenerConnectionString());
            try
            {
                await cn.OpenAsync();
                return cn;
            }
            catch (Exception ex)
            {
                await cn.DisposeAsync();
                throw new InvalidOperationException(
                    $"ERROR, no se tiene acceso al servidor MySQL en AWS RDS ({ObtenerHost()}): {ex.Message}", ex);
            }
        }
    }
}
