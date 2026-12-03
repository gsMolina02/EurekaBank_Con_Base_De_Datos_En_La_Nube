package ec.edu.monster.controlador;

import com.google.gson.JsonArray;
import com.google.gson.JsonElement;
import com.google.gson.JsonObject;
import com.google.gson.JsonParser;
import java.io.BufferedReader;
import java.io.IOException;
import java.io.InputStreamReader;
import java.io.OutputStream;
import java.net.HttpURLConnection;
import java.net.URL;
import java.nio.charset.StandardCharsets;
import jakarta.servlet.ServletException;
import jakarta.servlet.annotation.WebServlet;
import jakarta.servlet.http.HttpServlet;
import jakarta.servlet.http.HttpServletRequest;
import jakarta.servlet.http.HttpServletResponse;
import jakarta.servlet.http.HttpSession;

/**
 * Controlador Web MVC (Servlet) para consumir WS_EurekaBank RESTful
 * Grupo 08 - Gustavo Molina y Daniela TituaÃ±a
 */
@WebServlet(name = "EurekaController", urlPatterns = {"/EurekaController"})
public class EurekaController extends HttpServlet {

    private String resolveBaseUri(HttpServletRequest request) {
        String customHost = request.getParameter("serverIp");
        if (customHost != null && !customHost.trim().isEmpty()) {
            request.getSession().setAttribute("SERVER_IP", customHost.trim());
        }
        Object sessionIp = request.getSession().getAttribute("SERVER_IP");
        if (sessionIp != null && !sessionIp.toString().isEmpty()) {
            String h = sessionIp.toString();
            return h.startsWith("http") ? h : ("http://" + h + "/Rest_EurekaBank/webresources/coreBancario");
        }
        String envUrl = System.getenv("EUREKABANK_REST_URL");
        if (envUrl != null && !envUrl.trim().isEmpty()) {
            return envUrl.trim();
        }
        return "http://localhost:8080/Rest_EurekaBank/webresources/coreBancario";
    }

    @Override
    protected void doGet(HttpServletRequest request, HttpServletResponse response)
            throws ServletException, IOException {
        String accion = request.getParameter("accion");
        String baseUri = resolveBaseUri(request);
        String jsonResponse = "[]";

        if ("cuentas".equalsIgnoreCase(accion)) {
            jsonResponse = sendGET(baseUri + "/cuentas");
        } else if ("cuenta".equalsIgnoreCase(accion)) {
            String numeroCuenta = request.getParameter("nCuenta");
            if (numeroCuenta == null || numeroCuenta.trim().isEmpty()) {
                numeroCuenta = (String) request.getSession().getAttribute("MI_CUENTA");
            }
            jsonResponse = (numeroCuenta != null && !numeroCuenta.trim().isEmpty())
                    ? sendGET(baseUri + "/cuenta/" + numeroCuenta.trim())
                    : "{}";
        } else if ("sessionInfo".equalsIgnoreCase(accion)) {
            HttpSession ses = request.getSession();
            String u = (String) ses.getAttribute("USER_LOGIN");
            String c = (String) ses.getAttribute("MI_CUENTA");
            String t = (String) ses.getAttribute("TITULAR");
            if (u == null) u = "";
            if (c == null) c = "";
            if (t == null) t = "";
            jsonResponse = String.format("{\"user\":\"%s\",\"cuenta\":\"%s\",\"titular\":\"%s\"}", u, c, t);
        } else {
            String numeroCuenta = request.getParameter("nCuenta");
            if (numeroCuenta == null || numeroCuenta.trim().isEmpty()) {
                numeroCuenta = (String) request.getSession().getAttribute("MI_CUENTA");
            }
            jsonResponse = (numeroCuenta != null && !numeroCuenta.trim().isEmpty())
                    ? sendGET(baseUri + "/movimientos/" + numeroCuenta.trim())
                    : "[]";
        }

        response.setContentType("application/json");
        response.setCharacterEncoding("UTF-8");
        response.getWriter().write(jsonResponse);
    }

    @Override
    protected void doPost(HttpServletRequest request, HttpServletResponse response)
            throws ServletException, IOException {
        request.setCharacterEncoding("UTF-8");
        String accion = request.getParameter("accion");
        if (accion == null) accion = "deposito";
        String baseUri = resolveBaseUri(request);

        if ("setMiCuenta".equalsIgnoreCase(accion)) {
            String nuevaCuenta = request.getParameter("cuenta");
            String nuevoTitular = request.getParameter("titular");
            if (nuevaCuenta != null && !nuevaCuenta.trim().isEmpty()) {
                request.getSession().setAttribute("MI_CUENTA", nuevaCuenta.trim());
            }
            if (nuevoTitular != null && !nuevoTitular.trim().isEmpty()) {
                request.getSession().setAttribute("TITULAR", nuevoTitular.trim());
            }
            response.setContentType("application/json");
            response.setCharacterEncoding("UTF-8");
            response.getWriter().write("{\"success\":true}");
            return;
        }

        String endpoint = baseUri + "/" + accion;
        String payload;
        if ("login".equalsIgnoreCase(accion)) {
            String u = request.getParameter("usuario");
            String c = request.getParameter("clave");
            payload = String.format("{\"usuario\":\"%s\",\"clave\":\"%s\"}", u, c);
            String jsonResp = sendPOST(endpoint, payload);

            if (jsonResp.contains("\"success\":true") || jsonResp.contains("\"success\": true")) {
                request.getSession().setAttribute("USER_LOGIN", u);

                // Obtener cuenta y titular reales directamente desde la BD en AWS RDS
                String miCuenta = "";
                String titular = u;
                String ctaSel = request.getParameter("cuentaElegida");
                try {
                    String cuentasJson = sendGET(baseUri + "/cuentas");
                    JsonArray arr = new JsonParser().parse(cuentasJson).getAsJsonArray();
                    JsonObject seleccionada = null;
                    String uLower = (u != null) ? u.trim().toLowerCase() : "";
                    for (JsonElement el : arr) {
                        JsonObject obj = el.getAsJsonObject();
                        String cod = obj.has("cuenta") ? obj.get("cuenta").getAsString() : "";
                        String cli = obj.has("cliente") ? obj.get("cliente").getAsString() : "";
                        if (ctaSel != null && !ctaSel.trim().isEmpty() && cod.equals(ctaSel.trim())) {
                            seleccionada = obj;
                            break;
                        }
                        if (seleccionada == null && !uLower.isEmpty() && cli.toLowerCase().contains(uLower)) {
                            seleccionada = obj;
                        }
                    }
                    if (seleccionada == null && arr.size() > 0) {
                        seleccionada = arr.get(0).getAsJsonObject();
                    }
                    if (seleccionada != null) {
                        miCuenta = seleccionada.has("cuenta") ? seleccionada.get("cuenta").getAsString() : "";
                        titular = seleccionada.has("cliente") ? seleccionada.get("cliente").getAsString() : u;
                    }
                } catch (Exception ignored) {
                }

                if (ctaSel != null && !ctaSel.trim().isEmpty() && miCuenta.isEmpty()) {
                    miCuenta = ctaSel.trim();
                }

                request.getSession().setAttribute("MI_CUENTA", miCuenta);
                request.getSession().setAttribute("TITULAR", titular);
            }

            response.setContentType("application/json");
            response.setCharacterEncoding("UTF-8");
            response.getWriter().write(jsonResp);
            return;

        } else if ("transferencia".equalsIgnoreCase(accion)) {
            String orig = request.getParameter("cuentaOrigen");
            String dest = request.getParameter("cuentaDestino");
            String imp = request.getParameter("importe");
            payload = String.format("{\"cuentaOrigen\":\"%s\",\"cuentaDestino\":\"%s\",\"importe\":%s}", orig, dest, imp);
        } else {
            String cta = request.getParameter("cuenta");
            String imp = request.getParameter("importe");
            payload = String.format("{\"cuenta\":\"%s\",\"importe\":%s}", cta, imp);
        }

        String jsonResponse = sendPOST(endpoint, payload);
        response.setContentType("application/json");
        response.setCharacterEncoding("UTF-8");
        response.getWriter().write(jsonResponse);
    }

    private String sendGET(String uri) throws IOException {
        URL url = new URL(uri);
        HttpURLConnection conn = (HttpURLConnection) url.openConnection();
        conn.setRequestMethod("GET");
        conn.setRequestProperty("Accept", "application/json");
        conn.setConnectTimeout(6000);

        int code = conn.getResponseCode();
        StringBuilder result = new StringBuilder();
        try (BufferedReader rd = new BufferedReader(
                new InputStreamReader(code >= 400 ? conn.getErrorStream() : conn.getInputStream(), StandardCharsets.UTF_8))) {
            String line;
            while ((line = rd.readLine()) != null) {
                result.append(line);
            }
        }
        return result.toString();
    }

    private String sendPOST(String uri, String jsonBody) throws IOException {
        URL url = new URL(uri);
        HttpURLConnection conn = (HttpURLConnection) url.openConnection();
        conn.setRequestMethod("POST");
        conn.setRequestProperty("Content-Type", "application/json; charset=UTF-8");
        conn.setRequestProperty("Accept", "application/json");
        conn.setDoOutput(true);
        conn.setConnectTimeout(6000);

        try (OutputStream os = conn.getOutputStream()) {
            os.write(jsonBody.getBytes(StandardCharsets.UTF_8));
        }

        int code = conn.getResponseCode();
        StringBuilder result = new StringBuilder();
        try (BufferedReader rd = new BufferedReader(
                new InputStreamReader(code >= 400 ? conn.getErrorStream() : conn.getInputStream(), StandardCharsets.UTF_8))) {
            String line;
            while ((line = rd.readLine()) != null) {
                result.append(line);
            }
        }
        return result.toString();
    }
}



