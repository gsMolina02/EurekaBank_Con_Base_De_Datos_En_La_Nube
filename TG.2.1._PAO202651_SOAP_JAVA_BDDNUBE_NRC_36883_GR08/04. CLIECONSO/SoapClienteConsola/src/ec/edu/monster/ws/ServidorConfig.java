package ec.edu.monster.ws;

import java.io.File;
import java.nio.charset.StandardCharsets;
import java.nio.file.Files;

/**
 * Resuelve la URL del endpoint SOAP WSEurekaBank.
 * Prioridad: variable de entorno EUREKABANK_SOAP_URL, IP guardada con "Cambiar servidor"
 * (%APPDATA%\EurekaBankGR08, ver ServidorUsuario), archivo servidor_ip.txt (buscado desde la
 * carpeta actual y la del programa hacia arriba) y, por último, http://localhost:8080.
 * Acepta una IP ("192.168.1.10"), host:puerto, una URL base o la URL completa del servicio / WSDL.
 *
 * @author Grupo 08 (Gustavo Molina / Daniela Tituaña) - NRC 36883
 */
public final class ServidorConfig {

    public static final String CONTEXTO = "/WS_EurekaBank_SOAP";
    public static final String SERVICIO = "/WSEurekaBank";
    public static final int PUERTO_DEFECTO = 8080;
    public static final String ARCHIVO = "servidor_ip.txt";

    private ServidorConfig() {
    }

    /** URL completa del endpoint, por ejemplo http://localhost:8080/WS_EurekaBank_SOAP/WSEurekaBank */
    public static String obtenerEndpoint() {
        String env = System.getenv("EUREKABANK_SOAP_URL");
        if (env != null && !env.trim().isEmpty()) {
            return normalizar(env);
        }
        String guardado = ServidorUsuario.leerGuardado();
        if (guardado != null) {
            return normalizar(guardado);
        }
        String archivo = leerArchivo();
        if (archivo != null) {
            return normalizar(archivo);
        }
        return normalizar("localhost");
    }

    /** Convierte cualquier forma de dirección del servidor en la URL del endpoint SOAP. */
    public static String normalizar(String valor) {
        String v = valor == null ? "" : valor.trim();
        if (v.startsWith("﻿")) {
            v = v.substring(1).trim();
        }
        v = v.replace("\"", "").replace("'", "");
        if (v.isEmpty()) {
            v = "localhost";
        }
        int q = v.indexOf('?');
        if (q >= 0) {
            v = v.substring(0, q);
        }
        while (v.endsWith("/")) {
            v = v.substring(0, v.length() - 1);
        }
        if (!v.toLowerCase().startsWith("http://") && !v.toLowerCase().startsWith("https://")) {
            boolean tunel = v.toLowerCase().contains(".trycloudflare.com");
            String hostPuerto = v;
            int barra = hostPuerto.indexOf('/');
            String resto = "";
            if (barra >= 0) {
                resto = hostPuerto.substring(barra);
                hostPuerto = hostPuerto.substring(0, barra);
            }
            if (!tunel && !hostPuerto.contains(":")) {
                hostPuerto = hostPuerto + ":" + PUERTO_DEFECTO;
            }
            v = (tunel ? "https://" : "http://") + hostPuerto + resto;
        }
        String lower = v.toLowerCase();
        if (lower.endsWith(SERVICIO.toLowerCase())) {
            return v;
        }
        if (lower.endsWith(CONTEXTO.toLowerCase())) {
            return v + SERVICIO;
        }
        return v + CONTEXTO + SERVICIO;
    }

    private static String leerArchivo() {
        for (File dir : carpetasCandidatas()) {
            File f = dir;
            for (int i = 0; i < 6 && f != null; i++, f = f.getParentFile()) {
                File txt = new File(f, ARCHIVO);
                if (txt.isFile()) {
                    try {
                        String s = new String(Files.readAllBytes(txt.toPath()), StandardCharsets.UTF_8).trim();
                        if (s.startsWith("﻿")) {
                            s = s.substring(1).trim();
                        }
                        if (!s.isEmpty()) {
                            return s;
                        }
                    } catch (Exception ignored) {
                    }
                }
            }
        }
        return null;
    }

    private static File[] carpetasCandidatas() {
        File actual = new File(System.getProperty("user.dir", ".")).getAbsoluteFile();
        File programa = null;
        try {
            File origen = new File(ServidorConfig.class.getProtectionDomain().getCodeSource().getLocation().toURI());
            programa = origen.isFile() ? origen.getParentFile() : origen;
        } catch (Exception ignored) {
        }
        return programa == null ? new File[] { actual } : new File[] { actual, programa };
    }
}
