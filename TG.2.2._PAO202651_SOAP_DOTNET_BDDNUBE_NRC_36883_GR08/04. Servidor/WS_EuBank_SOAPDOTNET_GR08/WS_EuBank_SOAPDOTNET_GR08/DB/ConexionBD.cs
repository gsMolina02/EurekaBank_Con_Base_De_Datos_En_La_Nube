using System;
using System.Configuration;
using MySql.Data.MySqlClient;

namespace WS_EuBank_SOAPDOTNET_GR08.DB
{
    /// <summary>
    /// Clase de acceso a datos ADO.NET hacia MySQL 8.0 en la nube (AWS RDS - Grupo 08 / NRC 36883).
    /// Prioridad de configuracion:
    /// 1) Variable de entorno EUREKABANK_AWS_CONNECTION_STRING (si esta definida)
    /// 2) Cadena EurekaBankDB definida en Web.config
    /// 3) Respaldo por defecto con TLS habilitado para AWS RDS
    /// </summary>
    public static class ConexionBD
    {
        private static readonly string DefaultConnectionString =
            "Server=eurekabank-db.cz8wc8myqc2l.us-east-2.rds.amazonaws.com;Port=3306;Database=eurekabank;Uid=admin;Pwd=TU_PASSWORD_AWS_RDS;CharSet=utf8mb4;SslMode=Required;ConnectionTimeout=30;";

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

        public static MySqlConnection ObtenerConexion()
        {
            string connStr = ObtenerConnectionString();
            var cn = new MySqlConnection(connStr);
            cn.Open();
            return cn;
        }
    }
}
