using System;
using System.Configuration;
using System.Data.SqlClient;

namespace WS_EuBank_SOAPDOTNET_GR08.DB
{
    /// <summary>
    /// Clase de acceso a datos ADO.NET hacia Microsoft SQL Server en la nube (AWS RDS - Grupo 08 / NRC 36883).
    /// Prioridad de configuracion:
    /// 1) Variable de entorno EUREKABANK_AWS_CONNECTION_STRING (si esta definida)
    /// 2) Cadena EurekaBankDB definida en Web.config
    /// 3) Respaldo por defecto con TLS habilitado para AWS RDS for SQL Server
    /// </summary>
    public static class ConexionBD
    {
        private static readonly string DefaultConnectionString =
            "Server=eurekabank-sqlserver.cz8wc8myqc2l.us-east-2.rds.amazonaws.com,1433;Database=eurekabank;User Id=admin;Password=TU_PASSWORD_AWS_RDS;Encrypt=True;TrustServerCertificate=True;Connection Timeout=30;";

        public static string ObtenerConnectionString()
        {
            string envConn = Environment.GetEnvironmentVariable("EUREKABANK_AWS_CONNECTION_STRING");
            if (!string.IsNullOrWhiteSpace(envConn))
            {
                return envConn;
            }

            return ConfigurationManager.ConnectionStrings["EurekaBankDB"] != null
                ? ConfigurationManager.ConnectionStrings["EurekaBankDB"].ConnectionString
                : DefaultConnectionString;
        }

        public static SqlConnection ObtenerConexion()
        {
            string connStr = ObtenerConnectionString();
            var cn = new SqlConnection(connStr);
            cn.Open();
            return cn;
        }
    }
}
