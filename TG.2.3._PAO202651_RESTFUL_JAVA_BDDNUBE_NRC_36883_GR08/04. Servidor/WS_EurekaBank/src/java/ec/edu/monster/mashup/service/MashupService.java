package ec.edu.monster.mashup.service;

import ec.edu.monster.mashup.dto.AgenciaDTO;
import ec.edu.monster.mashup.dto.CodigoQRDTO;
import ec.edu.monster.mashup.dto.EstablecimientoDTO;
import ec.edu.monster.mashup.dto.PagoDTO;
import ec.edu.monster.mashup.dto.PerfilDTO;
import ec.edu.monster.mashup.dto.ResultadoDTO;
import ec.edu.monster.mashup.model.Agencia;
import ec.edu.monster.mashup.model.CodigoQR;
import ec.edu.monster.mashup.model.Cuenta;
import ec.edu.monster.mashup.model.Establecimiento;
import ec.edu.monster.mashup.model.Pago;
import ec.edu.monster.mashup.repository.CuentaRepository;
import ec.edu.monster.mashup.repository.PagoRepository;
import ec.edu.monster.modelo.CuentaDTO;
import java.math.BigDecimal;
import java.time.LocalDateTime;
import java.time.format.DateTimeFormatter;
import java.util.ArrayList;
import java.util.HashMap;
import java.util.List;
import java.util.Map;
import java.util.logging.Level;
import java.util.logging.Logger;

/**
 * Fachada del MASHUP para la capa de servicios web: aplica la seguridad por rol,
 * convierte las entidades JPA en DTO (nunca se envían entidades al cliente) y
 * traduce las excepciones de negocio a un ResultadoDTO sin revelar detalles internos.
 */
public class MashupService {

    private static final Logger LOG = Logger.getLogger(MashupService.class.getName());
    private static final DateTimeFormatter FECHA = DateTimeFormatter.ofPattern("dd/MM/yyyy HH:mm:ss");

    private final PerfilService perfiles = new PerfilService();
    private final QRService qrService = new QRService();
    private final PagoService pagoService = new PagoService();
    private final EstablecimientoService establecimientoService = new EstablecimientoService();
    private final AgenciaService agenciaService = new AgenciaService();
    private final CuentaRepository cuentas = new CuentaRepository();
    private final PagoRepository pagos = new PagoRepository();

    // ------------------------------------------------------------------ Perfil y cuentas

    public PerfilDTO perfil(String usuario) {
        return perfiles.comoDTO(usuario);
    }

    /** Cuentas activas del cliente autenticado (RF16). */
    public List<CuentaDTO> cuentasCliente(String usuario) {
        PerfilService.Perfil p = perfiles.exigirCliente(usuario);
        List<CuentaDTO> lista = new ArrayList<>();
        for (Cuenta c : cuentas.listarActivasDeCliente(p.cliente.getIdCliente())) {
            CuentaDTO dto = new CuentaDTO();
            dto.setCuenta(c.getIdCuenta());
            dto.setCliente(c.getCliente().getNombreCompleto());
            dto.setSaldo(c.getSaldo().doubleValue());
            dto.setMoneda(c.getMonedaIso());
            dto.setEstado(c.getEstado());
            dto.setContMov(c.getContadorMovimientos());
            lista.add(dto);
        }
        return lista;
    }

    // ------------------------------------------------------------------ Pagos QR (cliente)

    /** RF14: datos del comercio a partir del token; null si el QR no está disponible. */
    public EstablecimientoDTO identificarComercio(String usuario, String token) {
        perfiles.exigirCliente(usuario);
        CodigoQR qr = qrService.identificar(token);
        if (qr == null) {
            return null;
        }
        EstablecimientoDTO dto = establecimiento(qr.getEstablecimiento(), false);
        dto.setIdQR(qr.getIdQR());
        dto.setEstadoQR(qr.getEstado());
        return dto;
    }

    /** RF15 a RF18: procesa el pago y devuelve la referencia del comprobante. */
    public ResultadoDTO procesarPago(String usuario, String cuentaOrigen, String token,
            String importe, String claveIdempotencia) {
        try {
            BigDecimal monto;
            try {
                monto = new BigDecimal(importe == null ? "" : importe.trim().replace(',', '.'));
            } catch (NumberFormatException e) {
                throw new IllegalArgumentException("Importe inválido");
            }
            String referencia = pagoService.procesarPago(usuario, cuentaOrigen, token, monto, claveIdempotencia);
            ResultadoDTO r = ok("Pago QR confirmado");
            r.setReferencia(referencia);
            return r;
        } catch (RuntimeException e) {
            return error(e);
        }
    }

    /** RF19: comprobante consultado desde el registro persistido, solo del propio cliente. */
    public PagoDTO comprobante(String usuario, String referencia) {
        PerfilService.Perfil p = perfiles.exigirCliente(usuario);
        Pago pago = pagos.buscarDelCliente(referencia, p.cliente.getIdCliente());
        if (pago == null || !"CONFIRMADO".equals(pago.getEstado())) {
            return null;
        }
        return pago(pago);
    }

    /** RF20: historial de pagos del cliente autenticado. */
    public List<PagoDTO> historialPagos(String usuario) {
        PerfilService.Perfil p = perfiles.exigirCliente(usuario);
        List<PagoDTO> lista = new ArrayList<>();
        for (Pago pago : pagos.listarPorCliente(p.cliente.getIdCliente())) {
            lista.add(pago(pago));
        }
        return lista;
    }

    // ------------------------------------------------------------------ Administrador

    /** RF11: establecimientos con su último QR activo. */
    public List<EstablecimientoDTO> listarEstablecimientos(String usuario) {
        perfiles.exigirAdministrador(usuario);
        Map<Long, CodigoQR> ultimoQr = new HashMap<>();
        for (CodigoQR q : qrService.listar()) {
            if ("ACTIVO".equals(q.getEstado())) {
                ultimoQr.putIfAbsent(q.getEstablecimiento().getIdEstablecimiento(), q);
            }
        }
        List<EstablecimientoDTO> lista = new ArrayList<>();
        for (Establecimiento e : establecimientoService.listar()) {
            EstablecimientoDTO dto = establecimiento(e, true);
            CodigoQR q = ultimoQr.get(e.getIdEstablecimiento());
            if (q != null) {
                dto.setIdQR(q.getIdQR());
                dto.setEstadoQR(q.getEstado());
            }
            lista.add(dto);
        }
        return lista;
    }

    public ResultadoDTO registrarEstablecimiento(String usuario, String nombre, String ruc, String direccion,
            String telefono, String correo, String cuentaReceptora) {
        try {
            perfiles.exigirAdministrador(usuario);
            Long id = establecimientoService.registrar(nombre, ruc, direccion, telefono, correo, cuentaReceptora);
            // Al registrar el establecimiento EurekaBank genera su token QR único (RF12).
            qrService.generarCodigo(id);
            ResultadoDTO r = ok("Establecimiento registrado y código QR generado");
            r.setId(id);
            return r;
        } catch (RuntimeException e) {
            return error(e);
        }
    }

    /** RF12: genera un código QR único para el establecimiento. */
    public ResultadoDTO generarCodigoQR(String usuario, Long idEstablecimiento) {
        try {
            perfiles.exigirAdministrador(usuario);
            ResultadoDTO r = ok("Código QR generado");
            r.setId(qrService.generarCodigo(idEstablecimiento));
            return r;
        } catch (RuntimeException e) {
            return error(e);
        }
    }

    public List<CodigoQRDTO> listarCodigosQR(String usuario) {
        perfiles.exigirAdministrador(usuario);
        List<CodigoQRDTO> lista = new ArrayList<>();
        for (CodigoQR q : qrService.listar()) {
            CodigoQRDTO dto = new CodigoQRDTO();
            dto.setIdQR(q.getIdQR());
            dto.setIdEstablecimiento(q.getEstablecimiento().getIdEstablecimiento());
            dto.setEstablecimiento(q.getEstablecimiento().getNombre());
            dto.setToken(q.getToken());
            dto.setContenido(q.getContenido());
            dto.setEstado(q.getEstado());
            dto.setFechaCreacion(fecha(q.getFechaCreacion()));
            dto.setFechaExpiracion(fecha(q.getFechaExpiracion()));
            lista.add(dto);
        }
        return lista;
    }

    /** Contenido EUREKABANK|PAY|token de un QR activo, para generar su imagen. */
    public String contenidoCodigoQR(String usuario, Long idQR) {
        perfiles.exigirAdministrador(usuario);
        return qrService.contenido(idQR);
    }

    /** Pagos de todos los clientes, para que el Administrador gestione anulaciones. */
    public List<PagoDTO> listarPagos(String usuario) {
        perfiles.exigirAdministrador(usuario);
        List<PagoDTO> lista = new ArrayList<>();
        for (Pago pago : pagos.listarTodos()) {
            lista.add(pago(pago));
        }
        return lista;
    }

    /** RF21: anulación autorizada y auditada. */
    public ResultadoDTO anularPago(String usuario, String referencia) {
        try {
            ResultadoDTO r = ok("Pago anulado");
            r.setReferencia(pagoService.anularPago(usuario, referencia));
            return r;
        } catch (RuntimeException e) {
            return error(e);
        }
    }

    // ------------------------------------------------------------------ Agencias

    public List<AgenciaDTO> listarAgencias() {
        List<AgenciaDTO> lista = new ArrayList<>();
        for (Agencia a : agenciaService.obtenerAgenciasDisponibles()) {
            AgenciaDTO dto = new AgenciaDTO();
            dto.setIdAgencia(a.getIdAgencia());
            dto.setCodigo(a.getCodigo());
            dto.setNombre(a.getNombre());
            dto.setDireccion(a.getDireccion());
            dto.setCiudad(a.getCiudad());
            dto.setProvincia(a.getProvincia());
            dto.setTelefono(a.getTelefono());
            dto.setCorreo(a.getCorreo());
            dto.setLatitud(a.getLatitud());
            dto.setLongitud(a.getLongitud());
            dto.setHorario(a.getHorario());
            dto.setServicios(a.getServicios());
            dto.setEstado(a.getEstado());
            lista.add(dto);
        }
        return lista;
    }

    // ------------------------------------------------------------------ Conversión a DTO

    private static EstablecimientoDTO establecimiento(Establecimiento e, boolean conCuenta) {
        EstablecimientoDTO dto = new EstablecimientoDTO();
        dto.setIdEstablecimiento(e.getIdEstablecimiento());
        dto.setNombre(e.getNombre());
        dto.setRuc(e.getRuc());
        dto.setDireccion(e.getDireccion());
        dto.setTelefono(e.getTelefono());
        dto.setCorreo(e.getCorreo());
        dto.setEstado(e.getEstado());
        if (conCuenta) {
            // El número de cuenta del comercio solo lo ve el Administrador
            dto.setCuentaReceptora(e.getCuentaReceptora().getIdCuenta());
        }
        return dto;
    }

    private static PagoDTO pago(Pago p) {
        PagoDTO dto = new PagoDTO();
        dto.setReferencia(p.getReferencia());
        dto.setCliente(p.getCliente().getNombreCompleto());
        dto.setCuentaOrigen(p.getCuentaOrigen().getIdCuenta());
        dto.setEstablecimiento(p.getEstablecimiento().getNombre());
        dto.setRucEstablecimiento(p.getEstablecimiento().getRuc());
        dto.setImporte(p.getImporte());
        dto.setMoneda(p.getMoneda());
        dto.setEstado(p.getEstado());
        dto.setFechaPago(fecha(p.getFechaPago()));
        dto.setTipoOperacion("Pago QR");
        return dto;
    }

    private static String fecha(LocalDateTime f) {
        return f == null ? "" : f.format(FECHA);
    }

    private static ResultadoDTO ok(String mensaje) {
        ResultadoDTO r = new ResultadoDTO();
        r.setExito(true);
        r.setCodigo("OK");
        r.setMensaje(mensaje);
        return r;
    }

    /** Errores de negocio con su mensaje; errores internos sin detalles. */
    private static ResultadoDTO error(RuntimeException e) {
        ResultadoDTO r = new ResultadoDTO();
        r.setExito(false);
        if (e instanceof SecurityException) {
            r.setCodigo("PROHIBIDO");
            r.setMensaje(e.getMessage());
        } else if (e instanceof IllegalStateException) {
            r.setCodigo("DUPLICADO");
            r.setMensaje(e.getMessage());
        } else if (e instanceof IllegalArgumentException) {
            r.setCodigo("DATOS");
            r.setMensaje(e.getMessage());
        } else {
            LOG.log(Level.SEVERE, "Error interno del MASHUP", e);
            r.setCodigo("ERROR");
            r.setMensaje("No se pudo procesar la operación. Intente nuevamente.");
        }
        return r;
    }
}
