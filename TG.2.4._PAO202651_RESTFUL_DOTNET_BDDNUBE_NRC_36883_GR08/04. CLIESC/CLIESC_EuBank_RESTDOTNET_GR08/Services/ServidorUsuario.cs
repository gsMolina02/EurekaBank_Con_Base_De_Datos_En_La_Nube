using System.Text;
using System.Text.RegularExpressions;

namespace CLIESC_EuBank_RESTDOTNET_GR08.Services
{
    /// <summary>
    /// Servidor elegido con la opcion "Cambiar servidor" (Grupo 08 - NRC 36883).
    /// Se guarda por usuario de Windows en %APPDATA%\EurekaBankGR08\servidor_TG24_REST_DOTNET.txt, fuera del
    /// repositorio: un commit de un integrante no le cambia el servidor al otro. Lo escriben esta opcion y
    /// CONFIGURAR_IP_CLIENTES.ps1 ([8] CONFIG IP del menu principal).
    /// Orden para resolver el servidor (ServerConfig): variable EUREKABANK_API_URL, este archivo,
    /// servidor_ip.txt del proyecto y, por ultimo, http://localhost:5000.
    /// </summary>
    public static class ServidorUsuario
    {
        public const string Carpeta = "EurekaBankGR08";
        public const string Archivo = "servidor_TG24_REST_DOTNET.txt";
        public const string Variable = "EUREKABANK_API_URL";
        public const string Ejemplo = "192.168.100.10";

        public static readonly string Formato =
            $"Escriba la IP del equipo servidor (por ejemplo {Ejemplo}), IP:puerto ({Ejemplo}:{ServerConfig.PuertoPorDefecto}) " +
            $"o la URL completa (http://{Ejemplo}:{ServerConfig.PuertoPorDefecto}).";

        private static readonly HttpClient Http = new() { Timeout = TimeSpan.FromSeconds(5) };
        private static readonly Regex PatronNumerico = new(@"^[0-9.]+$");
        private static readonly Regex PatronIpv4 = new(@"^([0-9]{1,3})\.([0-9]{1,3})\.([0-9]{1,3})\.([0-9]{1,3})$");
        private static readonly Regex PatronNombre =
            new(@"^[A-Za-z0-9]([A-Za-z0-9-]*[A-Za-z0-9])?(\.[A-Za-z0-9]([A-Za-z0-9-]*[A-Za-z0-9])?)*$");

        // ------------------------------------------------------------ Servidor actual

        /// <summary>"http(s)://host:puerto" que usa el cliente ahora mismo.</summary>
        public static string ServidorActual() => ServerConfig.ObtenerServidor();

        public static bool HayGuardado() => LeerGuardado() != null;

        /// <summary>Nombre de la variable de entorno si esta definida (tiene prioridad), o null.</summary>
        public static string? VariableEntorno() =>
            string.IsNullOrWhiteSpace(Environment.GetEnvironmentVariable(Variable)) ? null : Variable;

        public static string DescribirOrigen() =>
            VariableEntorno() != null ? $"variable de entorno {Variable}"
            : HayGuardado() ? $"IP guardada en este equipo ({RutaArchivo})"
            : "archivo servidor_ip.txt del proyecto o localhost (no hay IP guardada)";

        // ------------------------------------------------------------ Archivo por usuario

        // Misma carpeta que usan CONFIGURAR_IP_CLIENTES.ps1 ($env:APPDATA) y el portal web
        public static string RutaArchivo => Path.Combine(
            Environment.GetEnvironmentVariable("APPDATA") is { Length: > 0 } appData
                ? appData : Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData),
            Carpeta, Archivo);

        /// <summary>Direccion guardada por el usuario, o null si no hay una valida.</summary>
        public static string? LeerGuardado()
        {
            try
            {
                if (!File.Exists(RutaArchivo)) return null;
                string s = File.ReadAllText(RutaArchivo, Encoding.UTF8).Trim().TrimStart('﻿').Trim();
                return EsUrlValida(s) ? s.TrimEnd('/') : null;
            }
            catch (Exception)
            {
                // Un archivo danado o inaccesible no debe impedir que el cliente arranque
                return null;
            }
        }

        public static void Guardar(string url)
        {
            if (!EsUrlValida(url)) throw new ArgumentException("La dirección del servidor no es válida. " + Formato);
            try
            {
                Directory.CreateDirectory(Path.GetDirectoryName(RutaArchivo)!);
                File.WriteAllText(RutaArchivo, url.Trim(), new UTF8Encoding(false));
            }
            catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
            {
                throw new ArgumentException("No se pudo guardar la dirección del servidor: " + ex.Message);
            }
        }

        /// <summary>Borra la IP guardada: el cliente vuelve a servidor_ip.txt o a localhost.</summary>
        public static void BorrarGuardado()
        {
            try
            {
                if (File.Exists(RutaArchivo)) File.Delete(RutaArchivo);
            }
            catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
            {
                throw new ArgumentException("No se pudo borrar la dirección guardada: " + ex.Message);
            }
        }

        // ------------------------------------------------------------ Validacion

        /// <summary>
        /// Convierte lo que escribe el usuario en "http(s)://host:puerto". Con solo la IP o el nombre del equipo se
        /// completa el puerto 5000 (192.168.100.10 -> http://192.168.100.10:5000). Quita /api/... si se pego la URL
        /// de la API. Lanza ArgumentException si no es una IP, un nombre de equipo o una URL http(s) bien formada.
        /// </summary>
        public static string Completar(string? entrada)
        {
            string texto = (entrada ?? "").Trim().TrimStart('﻿').Replace("\"", "").Replace("'", "").Trim();
            if (texto.Length == 0) throw new ArgumentException("Escriba la dirección del servidor. " + Formato);
            if (!texto.Contains("://", StringComparison.Ordinal))
            {
                bool tunel = texto.Contains(".trycloudflare.com", StringComparison.OrdinalIgnoreCase);
                texto = (tunel ? "https://" : "http://") + texto;
            }

            string autoridad = ExtraerAutoridad(texto);
            int dosPuntos = autoridad.LastIndexOf(':');
            bool tienePuerto = dosPuntos >= 0;
            string host = tienePuerto ? autoridad[..dosPuntos] : autoridad;
            if (host.Length == 0 || !EsHostValido(host) || (tienePuerto && !EsPuertoValido(autoridad[(dosPuntos + 1)..])))
                throw new ArgumentException("La dirección del servidor no es válida. " + Formato);

            if (!Uri.TryCreate(texto, UriKind.Absolute, out var uri) ||
                (uri.Scheme != Uri.UriSchemeHttp && uri.Scheme != Uri.UriSchemeHttps) || uri.Host.Length == 0)
                throw new ArgumentException("La dirección del servidor no es válida. " + Formato);

            string ruta = uri.AbsolutePath;
            int idxApi = ruta.IndexOf("/api", StringComparison.OrdinalIgnoreCase);
            if (idxApi >= 0) ruta = ruta[..idxApi];
            ruta = ruta.TrimEnd('/');
            int puerto = tienePuerto ? uri.Port : -1;
            if (!tienePuerto && ruta.Length == 0 && uri.Scheme == Uri.UriSchemeHttp) puerto = ServerConfig.PuertoPorDefecto;
            return $"{uri.Scheme}://{uri.Host.ToLowerInvariant()}{(puerto > 0 ? ":" + puerto : "")}{ruta}";
        }

        public static bool EsUrlValida(string? url) =>
            !string.IsNullOrWhiteSpace(url) && Uri.TryCreate(url.Trim(), UriKind.Absolute, out var uri) &&
            (uri.Scheme == Uri.UriSchemeHttp || uri.Scheme == Uri.UriSchemeHttps) && uri.Host.Length > 0;

        // Una IP debe tener los cuatro numeros de 0 a 255 (192.168.1 no es una IP completa)
        private static bool EsHostValido(string host)
        {
            if (PatronNumerico.IsMatch(host))
            {
                var m = PatronIpv4.Match(host);
                return m.Success && Enumerable.Range(1, 4).All(i => int.Parse(m.Groups[i].Value) <= 255);
            }
            return PatronNombre.IsMatch(host);
        }

        private static bool EsPuertoValido(string puerto) =>
            Regex.IsMatch(puerto, @"^[0-9]{1,5}$") && int.TryParse(puerto, out int p) && p is >= 1 and <= 65535;

        // Host y puerto tal como los escribio el usuario
        private static string ExtraerAutoridad(string texto)
        {
            string resto = texto[(texto.IndexOf("://", StringComparison.Ordinal) + 3)..];
            int fin = resto.Length;
            foreach (char separador in new[] { '/', '?', '#' })
            {
                int posicion = resto.IndexOf(separador);
                if (posicion >= 0 && posicion < fin) fin = posicion;
            }
            string autoridad = resto[..fin];
            return autoridad[(autoridad.LastIndexOf('@') + 1)..];
        }

        // ------------------------------------------------------------ Prueba de conexion

        /// <summary>
        /// Comprueba que en la direccion responda la API REST de EurekaBank:
        /// GET /api/coreBancario/cuentas debe devolver una lista JSON (sirve el puerto 5000 o el portal 5250).
        /// </summary>
        public static ResultadoPrueba Probar(string url)
        {
            string api = ServerConfig.Normalizar(url) + ServerConfig.RutaApi;
            try
            {
                using var peticion = new HttpRequestMessage(HttpMethod.Get, api + "cuentas");
                using var respuesta = Http.Send(peticion);
                string cuerpo = new StreamReader(respuesta.Content.ReadAsStream(), Encoding.UTF8).ReadToEnd().Trim();
                int codigo = (int)respuesta.StatusCode;
                if (codigo == 200 && cuerpo.StartsWith('['))
                    return new ResultadoPrueba(true, $"Conexión correcta con el servidor REST en {api}.");
                if (codigo == 502)
                    return new ResultadoPrueba(false, $"El portal respondió 502 en {api}: el servidor REST (puerto 5000) no está iniciado en ese equipo.");
                return new ResultadoPrueba(false, $"La dirección {api} responde (código {codigo}), pero no es la API REST de EurekaBank.");
            }
            catch (TaskCanceledException)
            {
                return new ResultadoPrueba(false, $"El servidor en {api} no respondió en 5 segundos. Verifique la IP, que ambos equipos " +
                    "estén en la misma red y que el firewall del servidor permita el puerto (DESBLOQUEAR_FIREWALL.bat).");
            }
            catch (Exception ex) when (ex is HttpRequestException or InvalidOperationException or UriFormatException)
            {
                return new ResultadoPrueba(false, $"No fue posible conectar con {api} ({ex.Message}). Verifique que el servidor REST " +
                    "(INICIAR_SERVIDOR_REST.bat) esté iniciado, la IP, el puerto y el firewall.");
            }
        }
    }

    /// <summary>Resultado de la prueba de conexion.</summary>
    public sealed class ResultadoPrueba
    {
        public ResultadoPrueba(bool exitoso, string mensaje)
        {
            Exitoso = exitoso;
            Mensaje = mensaje;
        }

        public bool Exitoso { get; }
        public string Mensaje { get; }
    }
}
