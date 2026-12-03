package ec.edu.monster.ws;

import com.google.gson.Gson;
import com.google.gson.JsonObject;
import ec.edu.monster.mashup.dto.EstablecimientoDTO;
import ec.edu.monster.mashup.dto.PagoDTO;
import ec.edu.monster.mashup.service.MashupService;
import jakarta.ws.rs.Consumes;
import jakarta.ws.rs.GET;
import jakarta.ws.rs.POST;
import jakarta.ws.rs.Path;
import jakarta.ws.rs.PathParam;
import jakarta.ws.rs.Produces;
import jakarta.ws.rs.QueryParam;
import jakarta.ws.rs.core.MediaType;
import jakarta.ws.rs.core.Response;
import java.util.function.Supplier;
import java.util.logging.Level;
import java.util.logging.Logger;

/**
 * Recurso RESTful del MASHUP EurekaBank (/webresources/mashup): pagos QR y agencias, persistidos con
 * Hibernate/JPA. El cliente web lo combina con servicios externos (Frankfurter, OpenStreetMap, OSRM).
 *
 * Errores: 400 datos no válidos, 403 operación no permitida al usuario, 404 recurso inexistente,
 * 500 error interno (sin detalles). Las operaciones de pago devuelven siempre un ResultadoDTO.
 *
 * @author Grupo 08 (Gustavo Molina / Daniela Tituaña) - NRC 36883
 */
@Path("mashup")
@Produces(MediaType.APPLICATION_JSON + ";charset=UTF-8")
public class MashupResource {

    private static final Logger LOG = Logger.getLogger(MashupResource.class.getName());
    private final Gson gson = new Gson();
    private final MashupService service = new MashupService();

    @GET
    @Path("perfil/{usuario}")
    public Response perfil(@PathParam("usuario") String usuario) {
        return responder(() -> service.perfil(usuario));
    }

    @GET
    @Path("cuentas/{usuario}")
    public Response cuentasCliente(@PathParam("usuario") String usuario) {
        return responder(() -> service.cuentasCliente(usuario));
    }

    /** RF14: establecimiento del código QR; 404 si no existe, está inactivo o expiró. */
    @GET
    @Path("comercio")
    public Response identificarComercio(@QueryParam("usuario") String usuario, @QueryParam("token") String token) {
        return responder(() -> {
            EstablecimientoDTO e = service.identificarComercio(usuario, token);
            if (e == null) {
                throw new NoEncontrado("Código QR no disponible");
            }
            return e;
        });
    }

    /** RF15 a RF18: body {usuario, cuentaOrigen, token, importe, claveIdempotencia}. */
    @POST
    @Path("pagos")
    @Consumes(MediaType.APPLICATION_JSON)
    public Response procesarPago(String body) {
        return responder(() -> {
            JsonObject j = json(body);
            return service.procesarPago(texto(j, "usuario"), texto(j, "cuentaOrigen"), texto(j, "token"),
                    texto(j, "importe"), texto(j, "claveIdempotencia"));
        });
    }

    /** RF19: comprobante de un pago CONFIRMADO del propio cliente. */
    @GET
    @Path("pagos/{referencia}")
    public Response comprobante(@PathParam("referencia") String referencia, @QueryParam("usuario") String usuario) {
        return responder(() -> {
            PagoDTO p = service.comprobante(usuario, referencia);
            if (p == null) {
                throw new NoEncontrado("Comprobante no encontrado");
            }
            return p;
        });
    }

    /** RF20: historial de pagos QR del cliente. */
    @GET
    @Path("pagos")
    public Response historialPagos(@QueryParam("usuario") String usuario) {
        return responder(() -> service.historialPagos(usuario));
    }

    // ------------------------------------------------------------------ Administrador

    @GET
    @Path("admin/establecimientos")
    public Response listarEstablecimientos(@QueryParam("usuario") String usuario) {
        return responder(() -> service.listarEstablecimientos(usuario));
    }

    /** RF11: body {usuario, nombre, ruc, direccion, telefono, correo, cuentaReceptora}. */
    @POST
    @Path("admin/establecimientos")
    @Consumes(MediaType.APPLICATION_JSON)
    public Response registrarEstablecimiento(String body) {
        return responder(() -> {
            JsonObject j = json(body);
            return service.registrarEstablecimiento(texto(j, "usuario"), texto(j, "nombre"), texto(j, "ruc"),
                    texto(j, "direccion"), texto(j, "telefono"), texto(j, "correo"), texto(j, "cuentaReceptora"));
        });
    }

    /** RF12: body {usuario}. */
    @POST
    @Path("admin/establecimientos/{id}/qr")
    @Consumes(MediaType.APPLICATION_JSON)
    public Response generarCodigoQR(@PathParam("id") Long idEstablecimiento, String body) {
        return responder(() -> service.generarCodigoQR(texto(json(body), "usuario"), idEstablecimiento));
    }

    @GET
    @Path("admin/qr")
    public Response listarCodigosQR(@QueryParam("usuario") String usuario) {
        return responder(() -> service.listarCodigosQR(usuario));
    }

    /** Contenido EUREKABANK|PAY|token del QR activo, para generar la imagen en el cliente web. */
    @GET
    @Path("admin/qr/{id}")
    public Response contenidoCodigoQR(@PathParam("id") Long idQR, @QueryParam("usuario") String usuario) {
        return responder(() -> {
            String contenido = service.contenidoCodigoQR(usuario, idQR);
            if (contenido == null) {
                throw new NoEncontrado("Código QR no disponible");
            }
            JsonObject j = new JsonObject();
            j.addProperty("idQR", idQR);
            j.addProperty("contenido", contenido);
            return j;
        });
    }

    @GET
    @Path("admin/pagos")
    public Response listarPagos(@QueryParam("usuario") String usuario) {
        return responder(() -> service.listarPagos(usuario));
    }

    /** RF21: anulación autorizada y auditada. Body {usuario}. */
    @POST
    @Path("admin/pagos/{referencia}/anulacion")
    @Consumes(MediaType.APPLICATION_JSON)
    public Response anularPago(@PathParam("referencia") String referencia, String body) {
        return responder(() -> service.anularPago(texto(json(body), "usuario"), referencia));
    }

    // ------------------------------------------------------------------ Agencias

    /** Agencias ACTIVAS con coordenadas válidas (Parte 3: Leaflet + OSRM). */
    @GET
    @Path("agencias")
    public Response listarAgencias() {
        return responder(service::listarAgencias);
    }

    // ------------------------------------------------------------------ Utilidades

    private Response responder(Supplier<Object> accion) {
        try {
            return Response.ok(gson.toJson(accion.get())).build();
        } catch (NoEncontrado e) {
            return error(Response.Status.NOT_FOUND, e.getMessage());
        } catch (SecurityException e) {
            return error(Response.Status.FORBIDDEN, e.getMessage());
        } catch (IllegalArgumentException | IllegalStateException e) {
            return error(Response.Status.BAD_REQUEST, e.getMessage());
        } catch (RuntimeException e) {
            LOG.log(Level.SEVERE, "Error en el MASHUP", e);
            return error(Response.Status.INTERNAL_SERVER_ERROR, "No se pudo procesar la solicitud");
        }
    }

    private Response error(Response.Status estado, String mensaje) {
        JsonObject j = new JsonObject();
        j.addProperty("mensaje", mensaje);
        return Response.status(estado).entity(j.toString()).build();
    }

    private JsonObject json(String body) {
        try {
            JsonObject j = gson.fromJson(body, JsonObject.class);
            if (j == null) {
                throw new IllegalArgumentException("Cuerpo JSON vacío");
            }
            return j;
        } catch (com.google.gson.JsonParseException e) {
            throw new IllegalArgumentException("JSON no válido");
        }
    }

    private static String texto(JsonObject j, String campo) {
        return j.has(campo) && !j.get(campo).isJsonNull() ? j.get(campo).getAsString() : null;
    }

    private static final class NoEncontrado extends RuntimeException {
        private static final long serialVersionUID = 1L;

        NoEncontrado(String mensaje) {
            super(mensaje);
        }
    }
}
