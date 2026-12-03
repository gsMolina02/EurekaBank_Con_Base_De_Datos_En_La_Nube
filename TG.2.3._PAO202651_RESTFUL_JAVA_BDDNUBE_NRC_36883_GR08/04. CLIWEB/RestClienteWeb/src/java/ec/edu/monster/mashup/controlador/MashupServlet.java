package ec.edu.monster.mashup.controlador;

import ec.edu.monster.ws.MashupClient;
import jakarta.servlet.ServletException;
import jakarta.servlet.http.HttpServlet;
import jakarta.servlet.http.HttpServletRequest;
import jakarta.servlet.http.HttpServletResponse;
import jakarta.servlet.http.HttpSession;
import java.io.IOException;
import java.nio.charset.StandardCharsets;
import java.security.MessageDigest;
import java.util.List;
import java.util.Map;
import java.util.UUID;

/**
 * Base de los controladores del MASHUP: sesión iniciada en Login.jsp (USER_LOGIN), perfil del usuario
 * consultado al recurso REST mashup (rol CLIENTE o ADMIN), token CSRF de la sesión y acceso al servicio REST.
 *
 * @author Grupo 08 (Gustavo Molina / Daniela Tituaña) - NRC 36883
 */
public abstract class MashupServlet extends HttpServlet {

    private static final long serialVersionUID = 1L;

    static final String PERFIL = "PERFIL_MASHUP";
    static final String ROL = "rol";
    static final String CSRF = "CSRF_TOKEN";

    /** Si el servidor REST no responde se informa sin revelar detalles internos. */
    @Override
    protected void service(HttpServletRequest request, HttpServletResponse response)
            throws ServletException, IOException {
        try {
            super.service(request, response);
        } catch (MashupClient.ServicioException e) {
            log("MashupResource: " + e.getMessage());
            if (!response.isCommitted()) {
                response.resetBuffer();
                response.setStatus(HttpServletResponse.SC_SERVICE_UNAVAILABLE);
                error(request, response, "No fue posible comunicarse con el servidor de EurekaBank. "
                        + "Intente nuevamente en unos minutos.");
            }
        }
    }

    /** Usuario autenticado o null; si es null ya se redirigió a Login.jsp. */
    protected String exigirSesion(HttpServletRequest request, HttpServletResponse response) throws IOException {
        HttpSession session = request.getSession(false);
        Object usuario = session == null ? null : session.getAttribute("USER_LOGIN");
        if (usuario == null || usuario.toString().isEmpty()) {
            response.sendRedirect(request.getContextPath() + "/Login.jsp");
            return null;
        }
        token(session);
        return usuario.toString();
    }

    /**
     * Mismo servidor que usa EurekaController.resolveBaseUri: IP guardada en la sesión, variable de entorno
     * EUREKABANK_REST_URL o el servidor local.
     */
    protected MashupClient servicio(HttpServletRequest request) {
        HttpSession ses = request.getSession(false);
        Object enSesion = ses == null ? null : ses.getAttribute("SERVER_IP");
        if (enSesion != null && !enSesion.toString().isEmpty()) {
            String h = enSesion.toString();
            return new MashupClient(h.startsWith("http") ? h : ("http://" + h + "/Rest_EurekaBank/webresources/coreBancario"));
        }
        String env = System.getenv("EUREKABANK_REST_URL");
        if (env != null && !env.trim().isEmpty()) {
            return new MashupClient(env.trim());
        }
        return new MashupClient("http://localhost:8080/Rest_EurekaBank/webresources/coreBancario");
    }

    /** Perfil del usuario (se consulta una vez por sesión). Guarda el rol en la sesión. */
    @SuppressWarnings("unchecked")
    protected Map<String, String> perfil(HttpServletRequest request, String usuario) {
        HttpSession session = request.getSession();
        Map<String, String> perfil = (Map<String, String>) session.getAttribute(PERFIL);
        if (perfil == null) {
            perfil = servicio(request).perfil(usuario);
            session.setAttribute(PERFIL, perfil);
            session.setAttribute(ROL, "true".equals(perfil.get("administrador")) ? "ADMIN" : "CLIENTE");
        }
        request.setAttribute("perfil", perfil);
        return perfil;
    }

    /** Cuentas activas del cliente autenticado (vacía si el usuario no es cliente). */
    protected List<Map<String, String>> cuentasCliente(HttpServletRequest request, String usuario) {
        Map<String, String> perfil = perfil(request, usuario);
        List<Map<String, String>> cuentas = esCliente(perfil) ? servicio(request).cuentasCliente(usuario) : List.of();
        request.setAttribute("cuentas", cuentas);
        return cuentas;
    }

    protected static boolean esCliente(Map<String, String> perfil) {
        return perfil.get("idCliente") != null && !perfil.get("idCliente").isEmpty();
    }

    protected static boolean esAdmin(HttpServletRequest request) {
        HttpSession session = request.getSession(false);
        return session != null && "ADMIN".equals(session.getAttribute(ROL));
    }

    /** Token CSRF asociado a la sesión, se envía como campo oculto en cada formulario POST. */
    static String token(HttpSession session) {
        String t = (String) session.getAttribute(CSRF);
        if (t == null) {
            t = UUID.randomUUID().toString();
            session.setAttribute(CSRF, t);
        }
        return t;
    }

    protected static boolean csrfValido(HttpServletRequest request) {
        HttpSession session = request.getSession(false);
        String esperado = session == null ? null : (String) session.getAttribute(CSRF);
        String recibido = request.getParameter("csrf");
        return esperado != null && recibido != null
                && MessageDigest.isEqual(esperado.getBytes(StandardCharsets.UTF_8),
                                         recibido.getBytes(StandardCharsets.UTF_8));
    }

    protected void vista(HttpServletRequest request, HttpServletResponse response, String nombre)
            throws ServletException, IOException {
        request.getRequestDispatcher("/WEB-INF/views/" + nombre + ".jsp").forward(request, response);
    }

    protected void error(HttpServletRequest request, HttpServletResponse response, String mensaje)
            throws ServletException, IOException {
        request.setAttribute("mensaje", mensaje);
        vista(request, response, "pago-error");
    }
}
