package ec.edu.monster.mashup.controlador;

import ec.edu.monster.mashup.integration.FrankfurterClient;
import ec.edu.monster.mashup.service.ConversionService;
import jakarta.servlet.ServletException;
import jakarta.servlet.annotation.WebServlet;
import jakarta.servlet.http.HttpServletRequest;
import jakarta.servlet.http.HttpServletResponse;
import java.io.IOException;
import java.math.BigDecimal;
import java.util.List;
import java.util.Map;

/**
 * Parte 1 del MASHUP: saldo de EurekaBank (MySQL, vía SOAP) + tasa de cambio de Frankfurter (REST externo).
 * GET muestra el formulario; POST calcula la conversión con BigDecimal en Java.
 *
 * @author Grupo 08 (Gustavo Molina / Daniela Tituaña) - NRC 36883
 */
@WebServlet("/conversion")
public class ConversionServlet extends MashupServlet {

    private static final long serialVersionUID = 1L;
    private final transient ConversionService servicio = new ConversionService();

    @Override
    protected void doGet(HttpServletRequest request, HttpServletResponse response)
            throws ServletException, IOException {
        String usuario = exigirSesion(request, response);
        if (usuario == null) {
            return;
        }
        cuentasCliente(request, usuario);
        vista(request, response, "conversion");
    }

    @Override
    protected void doPost(HttpServletRequest request, HttpServletResponse response)
            throws ServletException, IOException {
        String usuario = exigirSesion(request, response);
        if (usuario == null) {
            return;
        }
        if (!csrfValido(request)) {
            response.sendError(HttpServletResponse.SC_FORBIDDEN);
            return;
        }
        List<Map<String, String>> cuentas = cuentasCliente(request, usuario);
        String origen = mayusculas(request.getParameter("origen"));
        String destino = mayusculas(request.getParameter("destino"));
        String cuenta = request.getParameter("cuenta");
        request.setAttribute("origen", origen);
        request.setAttribute("destino", destino);
        request.setAttribute("cuentaSel", cuenta);
        try {
            BigDecimal importe;
            if (cuenta != null && !cuenta.isEmpty()) {
                // Saldo leído del servidor, nunca el que envía el navegador.
                Map<String, String> c = cuentas.stream().filter(x -> cuenta.equals(x.get("cuenta")))
                        .findFirst().orElseThrow(() -> new IllegalArgumentException("Cuenta no válida"));
                importe = new BigDecimal(c.get("saldo"));
                origen = c.get("moneda");
                request.setAttribute("origen", origen);
            } else {
                importe = new BigDecimal(request.getParameter("importe").trim().replace(',', '.'));
            }
            request.setAttribute("importe", importe);
            request.setAttribute("conversion", servicio.convertir(importe, origen, destino));
        } catch (FrankfurterClient.ServicioExternoException e) {
            log("Frankfurter no disponible: " + e.getMessage());
            request.setAttribute("aviso", "No fue posible obtener la tasa de cambio: el servicio externo "
                    + "no está disponible en este momento. Su saldo se muestra sin conversión.");
        } catch (IllegalArgumentException | NullPointerException e) {
            request.setAttribute("aviso", e instanceof NumberFormatException || e instanceof NullPointerException
                    ? "Importe inválido" : e.getMessage());
        }
        vista(request, response, "conversion");
    }

    private static String mayusculas(String s) {
        return s == null ? null : s.trim().toUpperCase();
    }
}
