using System;
using System.IO;
using System.Net;
using System.ServiceModel;
using System.ServiceModel.Channels;
using System.Text;
using System.Text.RegularExpressions;
using CLIESC_EuBank_SOAPDOTNET_GR08.LoginService;
using CLIESC_EuBank_SOAPDOTNET_GR08.MovimientosService;

namespace CLIESC_EuBank_SOAPDOTNET_GR08.Services
{
    /// <summary>
    /// Servidor elegido con la opcion "Cambiar servidor" (Grupo 08 - NRC 36883).
    /// Se guarda por usuario de Windows en %APPDATA%\EurekaBankGR08\servidor_TG22_SOAP_DOTNET.txt, fuera del
    /// repositorio: un commit de un integrante no le cambia el servidor al otro.
    /// Prioridad: la IP guardada y, si no hay, los endpoints de App.config (http://localhost:62278).
    /// Con solo la IP se usa el puerto 5150: el portal web del equipo servidor (0.0.0.0:5150) reenvia
    /// /Services/* a IIS Express, que solo atiende a localhost:62278.
    /// </summary>
    public static class ServidorUsuario
    {
        public const string Carpeta = "EurekaBankGR08";
        public const string Archivo = "servidor_TG22_SOAP_DOTNET.txt";
        public const int PuertoPortal = 5150;
        public const int PuertoIisExpress = 62278;
        public const string Ejemplo = "192.168.100.10";

        public static readonly string Formato =
            "Escriba la IP del equipo servidor (por ejemplo " + Ejemplo + "), IP:puerto o la URL completa. " +
            "Con solo la IP se usa el puerto " + PuertoPortal + " (portal web del equipo servidor); " +
            "con localhost, el puerto " + PuertoIisExpress + " (IIS Express de este equipo).";

        private const int TiempoEsperaMs = 5000;
        private const string RutaLogin = "/Services/LoginService.svc";
        private const string RutaMovimientos = "/Services/MovimientosService.svc";

        private static readonly Regex PatronNumerico = new Regex(@"^[0-9.]+$");
        private static readonly Regex PatronIpv4 = new Regex(@"^([0-9]{1,3})\.([0-9]{1,3})\.([0-9]{1,3})\.([0-9]{1,3})$");
        private static readonly Regex PatronNombre =
            new Regex(@"^[A-Za-z0-9]([A-Za-z0-9-]*[A-Za-z0-9])?(\.[A-Za-z0-9]([A-Za-z0-9-]*[A-Za-z0-9])?)*$");

        // ------------------------------------------------------------ Clientes WCF

        /// <summary>LoginServiceClient apuntando a la IP guardada (o a App.config si no hay).</summary>
        public static LoginServiceClient CrearLogin()
        {
            string baseUrl = LeerGuardado();
            if (baseUrl == null) return new LoginServiceClient();
            var cliente = new LoginServiceClient("BasicHttpBinding_ILoginService", baseUrl + RutaLogin);
            AjustarSeguridad(cliente.Endpoint.Binding, baseUrl);
            return cliente;
        }

        /// <summary>MovimientosServiceClient apuntando a la IP guardada (o a App.config si no hay).</summary>
        public static MovimientosServiceClient CrearMovimientos()
        {
            string baseUrl = LeerGuardado();
            if (baseUrl == null) return new MovimientosServiceClient();
            var cliente = new MovimientosServiceClient("BasicHttpBinding_IMovimientosService", baseUrl + RutaMovimientos);
            AjustarSeguridad(cliente.Endpoint.Binding, baseUrl);
            return cliente;
        }

        // https (tunel) necesita seguridad de transporte; http, ninguna (igual que CONFIGURAR_IP_CLIENTES.ps1)
        private static void AjustarSeguridad(Binding binding, string baseUrl)
        {
            var basico = binding as BasicHttpBinding;
            if (basico == null) return;
            basico.Security.Mode = baseUrl.StartsWith("https://", StringComparison.OrdinalIgnoreCase)
                ? BasicHttpSecurityMode.Transport
                : BasicHttpSecurityMode.None;
        }

        // ------------------------------------------------------------ Servidor actual

        /// <summary>"http(s)://host:puerto" que usan ahora los clientes WCF.</summary>
        public static string ServidorActual()
        {
            string guardado = LeerGuardado();
            if (guardado != null) return guardado;
            var cliente = new LoginServiceClient();
            try
            {
                return QuitarRutaServicios(cliente.Endpoint.Address.Uri.ToString());
            }
            finally
            {
                cliente.Abort();
            }
        }

        public static bool HayGuardado() { return LeerGuardado() != null; }

        public static string DescribirOrigen()
        {
            return HayGuardado()
                ? "IP guardada en este equipo (" + RutaArchivo + ")"
                : "App.config del cliente (no hay IP guardada)";
        }

        /// <summary>Este proyecto no tiene variable de entorno para el servidor.</summary>
        public static string VariableEntorno() { return null; }

        // ------------------------------------------------------------ Archivo por usuario

        public static string RutaArchivo
        {
            get
            {
                // Misma carpeta que usan CONFIGURAR_IP_CLIENTES.ps1 ($env:APPDATA) y los clientes Java
                string appData = Environment.GetEnvironmentVariable("APPDATA");
                if (string.IsNullOrWhiteSpace(appData))
                    appData = Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData);
                return Path.Combine(Path.Combine(appData, Carpeta), Archivo);
            }
        }

        /// <summary>Direccion guardada por el usuario, o null si no hay una valida.</summary>
        public static string LeerGuardado()
        {
            try
            {
                if (!File.Exists(RutaArchivo)) return null;
                string s = File.ReadAllText(RutaArchivo, Encoding.UTF8).Trim().TrimStart('﻿').Trim();
                return EsUrlValida(s) ? QuitarRutaServicios(s) : null;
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
                Directory.CreateDirectory(Path.GetDirectoryName(RutaArchivo));
                File.WriteAllText(RutaArchivo, url.Trim(), new UTF8Encoding(false));
            }
            catch (Exception ex) when (ex is IOException || ex is UnauthorizedAccessException)
            {
                throw new ArgumentException("No se pudo guardar la dirección del servidor: " + ex.Message);
            }
        }

        /// <summary>Borra la IP guardada: los clientes vuelven a App.config (localhost:62278).</summary>
        public static void BorrarGuardado()
        {
            try
            {
                if (File.Exists(RutaArchivo)) File.Delete(RutaArchivo);
            }
            catch (Exception ex) when (ex is IOException || ex is UnauthorizedAccessException)
            {
                throw new ArgumentException("No se pudo borrar la dirección guardada: " + ex.Message);
            }
        }

        // ------------------------------------------------------------ Validacion

        /// <summary>
        /// Convierte lo que escribe el usuario en "http(s)://host:puerto". Con solo la IP o el nombre del equipo
        /// se usa el puerto 5150 (localhost: 62278). Quita /Services/... si se pego la URL de un servicio.
        /// Lanza ArgumentException si no es una IP, un nombre de equipo o una URL http(s) bien formada.
        /// </summary>
        public static string Completar(string entrada)
        {
            string texto = (entrada ?? "").Trim().TrimStart('﻿').Replace("\"", "").Replace("'", "").Trim();
            if (texto.Length == 0) throw new ArgumentException("Escriba la dirección del servidor. " + Formato);
            if (texto.IndexOf("://", StringComparison.Ordinal) < 0)
            {
                bool tunel = texto.IndexOf(".trycloudflare.com", StringComparison.OrdinalIgnoreCase) >= 0;
                texto = (tunel ? "https://" : "http://") + texto;
            }

            string autoridad = ExtraerAutoridad(texto);
            int dosPuntos = autoridad.LastIndexOf(':');
            bool tienePuerto = dosPuntos >= 0;
            string host = tienePuerto ? autoridad.Substring(0, dosPuntos) : autoridad;
            if (host.Length == 0 || !EsHostValido(host) || (tienePuerto && !EsPuertoValido(autoridad.Substring(dosPuntos + 1))))
                throw new ArgumentException("La dirección del servidor no es válida. " + Formato);

            Uri uri;
            if (!Uri.TryCreate(texto, UriKind.Absolute, out uri) ||
                (uri.Scheme != Uri.UriSchemeHttp && uri.Scheme != Uri.UriSchemeHttps) || uri.Host.Length == 0)
                throw new ArgumentException("La dirección del servidor no es válida. " + Formato);

            string ruta = QuitarRutaServicios(uri.AbsolutePath).TrimEnd('/');
            string hostMin = uri.Host.ToLowerInvariant();
            int puerto = tienePuerto ? uri.Port : -1;
            if (!tienePuerto && ruta.Length == 0 && uri.Scheme == Uri.UriSchemeHttp)
                puerto = PuertoPorDefecto(hostMin);
            return uri.Scheme + "://" + hostMin + (puerto > 0 ? ":" + puerto : "") + ruta;
        }

        /// <summary>localhost usa IIS Express (62278); otra IP, el portal web del equipo servidor (5150).</summary>
        public static int PuertoPorDefecto(string host)
        {
            return host == "localhost" || host == "127.0.0.1" ? PuertoIisExpress : PuertoPortal;
        }

        public static bool EsUrlValida(string url)
        {
            Uri uri;
            return !string.IsNullOrWhiteSpace(url) && Uri.TryCreate(url.Trim(), UriKind.Absolute, out uri) &&
                   (uri.Scheme == Uri.UriSchemeHttp || uri.Scheme == Uri.UriSchemeHttps) && uri.Host.Length > 0;
        }

        private static string QuitarRutaServicios(string url)
        {
            string v = (url ?? "").Trim();
            int idx = v.IndexOf("/Services", StringComparison.OrdinalIgnoreCase);
            if (idx >= 0) v = v.Substring(0, idx);
            return v.TrimEnd('/');
        }

        // Una IP debe tener los cuatro numeros de 0 a 255 (192.168.1 no es una IP completa)
        private static bool EsHostValido(string host)
        {
            if (PatronNumerico.IsMatch(host))
            {
                Match m = PatronIpv4.Match(host);
                if (!m.Success) return false;
                for (int i = 1; i <= 4; i++)
                    if (int.Parse(m.Groups[i].Value) > 255) return false;
                return true;
            }
            return PatronNombre.IsMatch(host);
        }

        private static bool EsPuertoValido(string puerto)
        {
            int p;
            return Regex.IsMatch(puerto, @"^[0-9]{1,5}$") && int.TryParse(puerto, out p) && p >= 1 && p <= 65535;
        }

        // Host y puerto tal como los escribio el usuario
        private static string ExtraerAutoridad(string texto)
        {
            string resto = texto.Substring(texto.IndexOf("://", StringComparison.Ordinal) + 3);
            int fin = resto.Length;
            foreach (char separador in new[] { '/', '?', '#' })
            {
                int posicion = resto.IndexOf(separador);
                if (posicion >= 0 && posicion < fin) fin = posicion;
            }
            string autoridad = resto.Substring(0, fin);
            return autoridad.Substring(autoridad.LastIndexOf('@') + 1);
        }

        // ------------------------------------------------------------ Prueba de conexion

        /// <summary>
        /// Comprueba que en la direccion respondan los servicios WCF: pide el WSDL de LoginService
        /// (GET /Services/LoginService.svc?wsdl) y revisa que lo describa.
        /// </summary>
        public static ResultadoPrueba Probar(string url)
        {
            string servicio = QuitarRutaServicios(url) + RutaLogin;
            try
            {
                var peticion = (HttpWebRequest)WebRequest.Create(servicio + "?wsdl");
                peticion.Method = "GET";
                peticion.Timeout = TiempoEsperaMs;
                peticion.ReadWriteTimeout = TiempoEsperaMs;
                peticion.AllowAutoRedirect = false;
                using (var respuesta = (HttpWebResponse)peticion.GetResponse())
                using (var lector = new StreamReader(respuesta.GetResponseStream(), Encoding.UTF8))
                {
                    string cuerpo = lector.ReadToEnd();
                    if ((int)respuesta.StatusCode == 200 && cuerpo.IndexOf("LoginService", StringComparison.Ordinal) >= 0)
                        return new ResultadoPrueba(true, "Conexión correcta con el servidor SOAP en " + servicio + ".");
                    return new ResultadoPrueba(false, "La dirección " + servicio + " responde (código " +
                        (int)respuesta.StatusCode + "), pero no es el servicio SOAP de EurekaBank.");
                }
            }
            catch (WebException ex) when (ex.Response is HttpWebResponse)
            {
                int codigo = (int)((HttpWebResponse)ex.Response).StatusCode;
                ex.Response.Dispose();
                if (codigo == 400)
                    return new ResultadoPrueba(false, "El equipo respondió 400 (Bad Request) en " + servicio +
                        ". IIS Express solo atiende a localhost: desde otra PC use el puerto " + PuertoPortal +
                        " y verifique que el portal web (INICIAR_WEB.bat) esté abierto en el equipo servidor.");
                if (codigo == 502 || codigo == 500)
                    return new ResultadoPrueba(false, "El portal respondió " + codigo + " en " + servicio +
                        ". Verifique que el servidor SOAP (INICIAR_SERVIDOR_SOAP.bat) esté iniciado en el equipo servidor.");
                return new ResultadoPrueba(false, "La dirección " + servicio + " responde (código " + codigo +
                    "), pero no es el servicio SOAP de EurekaBank.");
            }
            catch (WebException ex) when (ex.Status == WebExceptionStatus.Timeout)
            {
                return new ResultadoPrueba(false, "El servidor en " + servicio + " no respondió en " + TiempoEsperaMs / 1000 +
                    " segundos. Verifique la IP, que ambos equipos estén en la misma red y que el firewall del servidor permita el puerto.");
            }
            catch (Exception ex) when (ex is WebException || ex is UriFormatException || ex is NotSupportedException)
            {
                return new ResultadoPrueba(false, "No fue posible conectar con " + servicio + " (" + ex.Message +
                    "). Verifique la IP, el puerto, el firewall y que el portal web y el servidor SOAP estén abiertos en el equipo servidor.");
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

        public bool Exitoso { get; private set; }
        public string Mensaje { get; private set; }
    }
}
