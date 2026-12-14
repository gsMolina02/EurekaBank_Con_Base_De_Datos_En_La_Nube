package ec.edu.monster.ws;

import java.io.ByteArrayOutputStream;
import java.io.File;
import java.io.IOException;
import java.io.InputStream;
import java.net.HttpURLConnection;
import java.net.SocketTimeoutException;
import java.net.URI;
import java.net.URISyntaxException;
import java.nio.charset.StandardCharsets;
import java.nio.file.Files;
import java.util.Locale;
import java.util.regex.Matcher;
import java.util.regex.Pattern;

/**
 * Servidor elegido con la opción "Cambiar servidor" de la consola o del escritorio.
 * Se guarda por usuario de Windows en %APPDATA%\EurekaBankGR08\servidor_TG23_REST_JAVA.txt, fuera del
 * repositorio: así un commit de un integrante no le cambia el servidor al otro.
 * Orden para resolver el servidor (CoreBancario): variable de entorno EUREKABANK_REST_URL, este archivo,
 * servidor_ip.txt (carpeta actual, dist, .. y ../..) y, por último, localhost:8080.
 *
 * @author Grupo 08 (Gustavo Molina / Daniela Tituaña) - NRC 36883
 */
public final class ServidorUsuario {

    public static final String CARPETA = "EurekaBankGR08";
    public static final String ARCHIVO = "servidor_TG23_REST_JAVA.txt";
    public static final String VARIABLE = "EUREKABANK_REST_URL";
    public static final int PUERTO_DEFECTO = 8080;
    public static final String EJEMPLO = "192.168.100.10";

    public static final String FORMATO = "Escriba la IP del equipo servidor (por ejemplo " + EJEMPLO
            + "), IP:puerto (" + EJEMPLO + ":" + PUERTO_DEFECTO + ") o la URL completa (http://" + EJEMPLO + ":"
            + PUERTO_DEFECTO + ").";

    private static final int TIEMPO_ESPERA_MS = 5000;
    private static final Pattern PATRON_NUMERICO = Pattern.compile("[0-9.]+");
    private static final Pattern PATRON_IPV4 = Pattern.compile("([0-9]{1,3})\\.([0-9]{1,3})\\.([0-9]{1,3})\\.([0-9]{1,3})");
    private static final Pattern PATRON_NOMBRE =
            Pattern.compile("[A-Za-z0-9]([A-Za-z0-9-]*[A-Za-z0-9])?(\\.[A-Za-z0-9]([A-Za-z0-9-]*[A-Za-z0-9])?)*");

    /** De dónde sale el servidor que usa el cliente en este momento. */
    public enum Origen { VARIABLE_ENTORNO, GUARDADO, PROYECTO }

    /** Resultado de la prueba de conexión. */
    public static final class Resultado {
        private final boolean exitoso;
        private final String mensaje;

        public Resultado(boolean exitoso, String mensaje) {
            this.exitoso = exitoso;
            this.mensaje = mensaje;
        }

        public boolean isExitoso() {
            return exitoso;
        }

        public String getMensaje() {
            return mensaje;
        }
    }

    private ServidorUsuario() {
    }

    // ------------------------------------------------------------------ Servidor actual

    /** URL que usa el cliente ahora mismo (la misma que usa CoreBancario). */
    public static String servidorActual() {
        return new CoreBancario().getBaseUri();
    }

    public static Origen origen() {
        if (variable() != null) {
            return Origen.VARIABLE_ENTORNO;
        }
        return leerGuardado() != null ? Origen.GUARDADO : Origen.PROYECTO;
    }

    public static String describirOrigen() {
        switch (origen()) {
            case VARIABLE_ENTORNO:
                return "variable de entorno " + VARIABLE;
            case GUARDADO:
                return "IP guardada en este equipo (" + archivo().getPath() + ")";
            default:
                return "archivo servidor_ip.txt del proyecto o localhost (no hay IP guardada)";
        }
    }

    /** Valor de la variable de entorno, o null si no está definida. */
    public static String variable() {
        String v = System.getenv(VARIABLE);
        return v == null || v.trim().isEmpty() ? null : v.trim();
    }

    // ------------------------------------------------------------------ Archivo por usuario

    public static File archivo() {
        String appData = System.getenv("APPDATA");
        File base = appData != null && !appData.trim().isEmpty()
                ? new File(appData) : new File(System.getProperty("user.home", "."));
        return new File(new File(base, CARPETA), ARCHIVO);
    }

    /** Dirección guardada por el usuario, o null si no hay una válida. */
    public static String leerGuardado() {
        try {
            File f = archivo();
            if (!f.isFile()) {
                return null;
            }
            String s = new String(Files.readAllBytes(f.toPath()), StandardCharsets.UTF_8).trim();
            if (s.startsWith("﻿")) {
                s = s.substring(1).trim();
            }
            return esUrlValida(s) ? s : null;
        } catch (IOException | RuntimeException ex) {
            // Un archivo dañado o inaccesible no debe impedir que el cliente arranque
            return null;
        }
    }

    public static void guardar(String url) {
        if (!esUrlValida(url)) {
            throw new IllegalArgumentException("La dirección del servidor no es válida. " + FORMATO);
        }
        try {
            File f = archivo();
            File carpeta = f.getParentFile();
            if (carpeta != null && !carpeta.isDirectory() && !carpeta.mkdirs()) {
                throw new IOException("no se pudo crear " + carpeta.getPath());
            }
            Files.write(f.toPath(), url.trim().getBytes(StandardCharsets.UTF_8));
        } catch (IOException ex) {
            throw new IllegalArgumentException("No se pudo guardar la dirección del servidor: " + ex.getMessage());
        }
    }

    /** Borra la IP guardada: el cliente vuelve a servidor_ip.txt o a localhost. */
    public static void borrarGuardado() {
        try {
            Files.deleteIfExists(archivo().toPath());
        } catch (IOException ex) {
            throw new IllegalArgumentException("No se pudo borrar la dirección guardada: " + ex.getMessage());
        }
    }

    // ------------------------------------------------------------------ Validación

    /**
     * Convierte lo que escribe el usuario en la dirección del servidor. Con solo la IP o el nombre del equipo
     * se completa el puerto 8080 (192.168.100.10 -> http://192.168.100.10:8080). Una URL con ruta se respeta.
     * Lanza IllegalArgumentException si no es una IP, un nombre de equipo o una URL http(s) bien formada.
     */
    public static String completar(String entrada) {
        String texto = entrada == null ? "" : entrada.trim().replace("\"", "").replace("'", "");
        if (texto.startsWith("﻿")) {
            texto = texto.substring(1).trim();
        }
        if (texto.isEmpty()) {
            throw new IllegalArgumentException("Escriba la dirección del servidor. " + FORMATO);
        }
        if (!texto.contains("://")) {
            boolean tunel = texto.toLowerCase(Locale.ROOT).contains(".trycloudflare.com");
            texto = (tunel ? "https://" : "http://") + texto;
        }

        String autoridad = extraerAutoridad(texto);
        int dosPuntos = autoridad.lastIndexOf(':');
        boolean tienePuerto = dosPuntos >= 0;
        String host = tienePuerto ? autoridad.substring(0, dosPuntos) : autoridad;
        if (host.isEmpty() || !esHostValido(host) || (tienePuerto && !esPuertoValido(autoridad.substring(dosPuntos + 1)))) {
            throw new IllegalArgumentException("La dirección del servidor no es válida. " + FORMATO);
        }

        URI uri;
        try {
            uri = new URI(texto);
        } catch (URISyntaxException ex) {
            throw new IllegalArgumentException("La dirección del servidor no es válida. " + FORMATO);
        }
        if (!esEsquemaHttp(uri.getScheme()) || uri.getHost() == null) {
            throw new IllegalArgumentException("La dirección del servidor no es válida. " + FORMATO);
        }

        String esquema = uri.getScheme().toLowerCase(Locale.ROOT);
        String ruta = uri.getRawPath() == null ? "" : uri.getRawPath();
        while (ruta.endsWith("/")) {
            ruta = ruta.substring(0, ruta.length() - 1);
        }
        int puerto = uri.getPort();
        if (puerto < 0 && ruta.isEmpty() && "http".equals(esquema)) {
            puerto = PUERTO_DEFECTO;
        }
        return esquema + "://" + uri.getHost().toLowerCase(Locale.ROOT) + (puerto >= 0 ? ":" + puerto : "") + ruta;
    }

    public static boolean esUrlValida(String url) {
        if (url == null || url.trim().isEmpty()) {
            return false;
        }
        try {
            URI uri = new URI(url.trim());
            return esEsquemaHttp(uri.getScheme()) && uri.getHost() != null && !uri.getHost().isEmpty();
        } catch (URISyntaxException ex) {
            return false;
        }
    }

    private static boolean esEsquemaHttp(String esquema) {
        return "http".equalsIgnoreCase(esquema) || "https".equalsIgnoreCase(esquema);
    }

    // Una IP debe tener los cuatro números de 0 a 255 (192.168.1 no es una IP completa)
    private static boolean esHostValido(String host) {
        if (PATRON_NUMERICO.matcher(host).matches()) {
            Matcher m = PATRON_IPV4.matcher(host);
            if (!m.matches()) {
                return false;
            }
            for (int i = 1; i <= 4; i++) {
                if (Integer.parseInt(m.group(i)) > 255) {
                    return false;
                }
            }
            return true;
        }
        return PATRON_NOMBRE.matcher(host).matches();
    }

    private static boolean esPuertoValido(String puerto) {
        if (!puerto.matches("[0-9]{1,5}")) {
            return false;
        }
        int p = Integer.parseInt(puerto);
        return p >= 1 && p <= 65535;
    }

    // Host y puerto tal como los escribió el usuario
    private static String extraerAutoridad(String texto) {
        String resto = texto.substring(texto.indexOf("://") + 3);
        int fin = resto.length();
        for (char separador : new char[] {'/', '?', '#'}) {
            int posicion = resto.indexOf(separador);
            if (posicion >= 0 && posicion < fin) {
                fin = posicion;
            }
        }
        String autoridad = resto.substring(0, fin);
        return autoridad.substring(autoridad.lastIndexOf('@') + 1);
    }

    // ------------------------------------------------------------------ Prueba de conexión

    /** URL del recurso coreBancario para una dirección (misma regla que CoreBancario). */
    public static String urlServicio(String url) {
        String base = url.trim();
        while (base.endsWith("/")) {
            base = base.substring(0, base.length() - 1);
        }
        return base.contains("coreBancario") ? base : base + "/Rest_EurekaBank/webresources/coreBancario";
    }

    /**
     * Comprueba que en la dirección responda el servicio RESTful de EurekaBank:
     * GET .../Rest_EurekaBank/webresources/coreBancario/cuentas debe devolver una lista JSON.
     */
    public static Resultado probar(String url) {
        String servicio = urlServicio(url);
        HttpURLConnection conn = null;
        try {
            conn = (HttpURLConnection) URI.create(servicio + "/cuentas").toURL().openConnection();
            conn.setRequestMethod("GET");
            conn.setRequestProperty("Accept", "application/json");
            conn.setConnectTimeout(TIEMPO_ESPERA_MS);
            conn.setReadTimeout(TIEMPO_ESPERA_MS);
            int codigo = conn.getResponseCode();
            String cuerpo = leer(codigo >= 400 ? conn.getErrorStream() : conn.getInputStream()).trim();
            if (codigo == 200 && cuerpo.startsWith("[")) {
                return new Resultado(true, "Conexión correcta con el servidor REST en " + servicio + ".");
            }
            if (codigo == 404) {
                return new Resultado(false, "El equipo respondió 404 en " + servicio
                        + ". Revise que el servicio Rest_EurekaBank esté desplegado en Payara.");
            }
            return new Resultado(false, "La dirección " + servicio + " responde (código " + codigo
                    + "), pero no es el servicio REST de EurekaBank.");
        } catch (SocketTimeoutException ex) {
            return new Resultado(false, "El servidor en " + servicio + " no respondió en " + (TIEMPO_ESPERA_MS / 1000)
                    + " segundos. Verifique la IP, que ambos equipos estén en la misma red y que el firewall del "
                    + "servidor permita el puerto " + PUERTO_DEFECTO + ".");
        } catch (IOException | IllegalArgumentException ex) {
            return new Resultado(false, "No fue posible conectar con " + servicio + " (" + ex.getMessage()
                    + "). Verifique que Payara esté encendido con el servicio desplegado, la IP, el puerto y el firewall.");
        } finally {
            if (conn != null) {
                conn.disconnect();
            }
        }
    }

    private static String leer(InputStream is) throws IOException {
        if (is == null) {
            return "";
        }
        try (InputStream in = is; ByteArrayOutputStream out = new ByteArrayOutputStream()) {
            byte[] buf = new byte[8192];
            int n;
            while ((n = in.read(buf)) > 0 && out.size() < 1_000_000) {
                out.write(buf, 0, n);
            }
            return new String(out.toByteArray(), StandardCharsets.UTF_8);
        }
    }
}
