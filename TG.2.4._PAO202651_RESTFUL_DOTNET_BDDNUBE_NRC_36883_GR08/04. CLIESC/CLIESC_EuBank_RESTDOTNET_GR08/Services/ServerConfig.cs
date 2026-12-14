namespace CLIESC_EuBank_RESTDOTNET_GR08.Services
{
    /// <summary>
    /// Resuelve la URL base de la API REST.
    /// Prioridad:
    /// 1) Variable de entorno EUREKABANK_API_URL
    /// 2) IP guardada por el usuario en %APPDATA%\EurekaBankGR08 (opcion "Cambiar servidor" o CONFIGURAR_IP_CLIENTES.ps1)
    /// 3) Archivo servidor_ip.txt (se busca subiendo desde la carpeta del ejecutable; en el repositorio queda localhost)
    /// 4) http://localhost:5000
    /// Acepta "192.168.1.10", "192.168.1.10:5000", "http://host:5000" o una URL https de tunel.
    /// </summary>
    public static class ServerConfig
    {
        public const int PuertoPorDefecto = 5000;
        public const string ArchivoServidor = "servidor_ip.txt";
        public const string RutaApi = "/api/coreBancario/";

        public static string ObtenerServidor()
        {
            string? env = Environment.GetEnvironmentVariable("EUREKABANK_API_URL");
            if (!string.IsNullOrWhiteSpace(env)) return Normalizar(env);

            string? guardado = ServidorUsuario.LeerGuardado();
            if (guardado != null) return Normalizar(guardado);

            foreach (string inicio in new[] { AppContext.BaseDirectory, Directory.GetCurrentDirectory() })
            {
                var dir = new DirectoryInfo(inicio);
                while (dir != null)
                {
                    string candidato = Path.Combine(dir.FullName, ArchivoServidor);
                    if (File.Exists(candidato))
                    {
                        string contenido = File.ReadAllText(candidato).Trim();
                        if (contenido.Length > 0) return Normalizar(contenido);
                    }
                    dir = dir.Parent;
                }
            }
            return Normalizar("localhost");
        }

        /// <summary>URL base completa de la API, terminada en "/api/coreBancario/".</summary>
        public static string ObtenerUrlApi() => ObtenerServidor() + RutaApi;

        public static string Normalizar(string valor)
        {
            string v = valor.Trim().Trim('"', '\'').TrimEnd('/');
            int idxApi = v.IndexOf("/api/", StringComparison.OrdinalIgnoreCase);
            if (idxApi >= 0) v = v.Substring(0, idxApi);

            if (!v.StartsWith("http://", StringComparison.OrdinalIgnoreCase) &&
                !v.StartsWith("https://", StringComparison.OrdinalIgnoreCase))
            {
                v = "http://" + v;
            }

            var uri = new Uri(v);
            // Sin puerto explicito en http -> puerto 5000 del servidor Kestrel
            if (uri.IsDefaultPort && uri.Scheme == Uri.UriSchemeHttp && !v.EndsWith(":80"))
            {
                v = $"{uri.Scheme}://{uri.Host}:{PuertoPorDefecto}";
            }
            return v.TrimEnd('/');
        }
    }
}
