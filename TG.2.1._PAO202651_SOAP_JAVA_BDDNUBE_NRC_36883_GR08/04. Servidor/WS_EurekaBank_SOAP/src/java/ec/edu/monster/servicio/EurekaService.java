package ec.edu.monster.servicio;

import ec.edu.monster.db.AccesoDB;
import ec.edu.monster.modelo.CuentaDTO;
import ec.edu.monster.modelo.Movimiento;
import ec.edu.monster.modelo.OperationResult;
import java.math.BigDecimal;
import java.math.RoundingMode;
import java.sql.Connection;
import java.sql.PreparedStatement;
import java.sql.ResultSet;
import java.sql.SQLException;
import java.sql.Timestamp;
import java.util.ArrayList;
import java.util.List;
import java.util.Locale;

/**
 * Lógica de negocio del Core Bancario EurekaBank (SOAP Java) sobre MySQL / AWS RDS.
 * Cada operación es una transacción ACID: SELECT ... FOR UPDATE, commit y rollback.
 *
 * @author Grupo 08 (Gustavo Molina / Daniela Tituaña) - NRC 36883
 */
public class EurekaService {

    /** Empleado por defecto que registra los movimientos hechos desde los clientes. */
    public static final String EMPLEADO_DEFAULT = "0001";

    private static final String TIPO_DEPOSITO = "003";
    private static final String TIPO_RETIRO = "004";
    private static final String TIPO_TRANSF_INGRESO = "008";
    private static final String TIPO_TRANSF_SALIDA = "009";

    private static final String SQL_CUENTA_BASE =
            "SELECT c.chr_cuencodigo, c.dec_cuensaldo, c.vch_cuenestado, c.int_cuencontmov, "
          + "TRIM(CONCAT(cl.vch_clienombre, ' ', cl.vch_cliepaterno, ' ', cl.vch_cliematerno)) AS titular, "
          + "m.vch_monedescripcion "
          + "FROM Cuenta c "
          + "JOIN Cliente cl ON c.chr_cliecodigo = cl.chr_cliecodigo "
          + "JOIN Moneda m ON c.chr_monecodigo = m.chr_monecodigo ";

    // ------------------------------------------------------------------ Login

    public boolean validarIngreso(String usuario, String clave) {
        if (vacio(usuario) || vacio(clave)) {
            return false;
        }
        String sql = "SELECT COUNT(*) AS total FROM Usuario "
                   + "WHERE LOWER(vch_emplusuario) = LOWER(?) AND vch_emplclave = ? AND vch_emplestado = 'ACTIVO'";
        try (Connection cn = AccesoDB.getConnection();
             PreparedStatement pstm = cn.prepareStatement(sql)) {
            pstm.setString(1, usuario.trim());
            pstm.setString(2, clave.trim());
            try (ResultSet rs = pstm.executeQuery()) {
                return rs.next() && rs.getInt("total") > 0;
            }
        } catch (SQLException e) {
            throw new RuntimeException(e.getMessage(), e);
        }
    }

    // ------------------------------------------------------------------ Consultas

    public List<CuentaDTO> listarCuentas() {
        List<CuentaDTO> lista = new ArrayList<>();
        try (Connection cn = AccesoDB.getConnection();
             PreparedStatement pstm = cn.prepareStatement(SQL_CUENTA_BASE + "ORDER BY c.chr_cuencodigo");
             ResultSet rs = pstm.executeQuery()) {
            while (rs.next()) {
                lista.add(mapCuenta(rs));
            }
        } catch (SQLException e) {
            throw new RuntimeException("Error al listar cuentas: " + e.getMessage(), e);
        }
        return lista;
    }

    public CuentaDTO obtenerCuenta(String cuenta) {
        if (vacio(cuenta)) {
            return null;
        }
        try (Connection cn = AccesoDB.getConnection();
             PreparedStatement pstm = cn.prepareStatement(SQL_CUENTA_BASE + "WHERE c.chr_cuencodigo = ?")) {
            pstm.setString(1, cuenta.trim());
            try (ResultSet rs = pstm.executeQuery()) {
                return rs.next() ? mapCuenta(rs) : null;
            }
        } catch (SQLException e) {
            throw new RuntimeException("Error al obtener cuenta: " + e.getMessage(), e);
        }
    }

    public List<Movimiento> leerMovimientos(String cuenta) {
        List<Movimiento> lista = new ArrayList<>();
        if (vacio(cuenta)) {
            return lista;
        }
        String sql = "SELECT m.chr_cuencodigo cuenta, m.int_movinumero nromov, m.dtt_movifecha fecha, "
                   + " t.chr_tipocodigo tipocod, t.vch_tipodescripcion tipo, t.vch_tipoaccion accion, "
                   + " m.dec_moviimporte importe, m.chr_cuenreferencia cuenref, "
                   + " TRIM(CONCAT(clref.vch_clienombre, ' ', clref.vch_cliepaterno, ' ', clref.vch_cliematerno)) AS nombreref "
                   + "FROM TipoMovimiento t INNER JOIN Movimiento m ON t.chr_tipocodigo = m.chr_tipocodigo "
                   + "LEFT JOIN Cuenta cref ON m.chr_cuenreferencia = cref.chr_cuencodigo "
                   + "LEFT JOIN Cliente clref ON cref.chr_cliecodigo = clref.chr_cliecodigo "
                   + "WHERE m.chr_cuencodigo = ? ORDER BY m.int_movinumero";
        try (Connection cn = AccesoDB.getConnection();
             PreparedStatement pstm = cn.prepareStatement(sql)) {
            pstm.setString(1, cuenta.trim());
            try (ResultSet rs = pstm.executeQuery()) {
                while (rs.next()) {
                    Movimiento rec = new Movimiento();
                    rec.setCuenta(rs.getString("cuenta"));
                    rec.setNromov(rs.getInt("nromov"));
                    Timestamp ts = rs.getTimestamp("fecha");
                    rec.setFecha(ts == null ? null : new java.util.Date(ts.getTime()));
                    String tipo = rs.getString("tipo");
                    String tipoCod = rs.getString("tipocod");
                    String accion = rs.getString("accion");
                    String cuenRef = rs.getString("cuenref");
                    String nombreRef = rs.getString("nombreref");
                    if (!vacio(cuenRef)) {
                        String prefijo = (TIPO_TRANSF_SALIDA.equals(tipoCod) || "SALIDA".equalsIgnoreCase(accion)) ? "Para: " : "De: ";
                        String detalle = !vacio(nombreRef)
                                ? prefijo + nombreRef.trim() + " (" + cuenRef.trim() + ")"
                                : prefijo + cuenRef.trim();
                        tipo = tipo + " | " + detalle;
                    }
                    rec.setTipo(tipo);
                    rec.setAccion(accion);
                    rec.setImporte(rs.getBigDecimal("importe").doubleValue());
                    lista.add(rec);
                }
            }
        } catch (SQLException e) {
            throw new RuntimeException("Error al leer movimientos: " + e.getMessage(), e);
        }
        return lista;
    }

    // ------------------------------------------------------------------ Operaciones

    public OperationResult registrarDeposito(String cuenta, double importe, String codEmp) {
        return movimientoSimple("DEPOSITO", TIPO_DEPOSITO, cuenta, importe, codEmp);
    }

    public OperationResult registrarRetiro(String cuenta, double importe, String codEmp) {
        return movimientoSimple("RETIRO", TIPO_RETIRO, cuenta, importe, codEmp);
    }

    private OperationResult movimientoSimple(String operacion, String tipoCodigo, String cuenta, double importe, String codEmp) {
        OperationResult result = nuevoResultado(operacion, cuenta, null, importe);
        String error = validar(cuenta, importe);
        if (error != null) {
            return fallo(result, error);
        }
        cuenta = cuenta.trim();
        BigDecimal monto = monto(importe);
        Connection cn = null;
        try {
            cn = AccesoDB.getConnection();
            cn.setAutoCommit(false);

            CuentaBloqueada c = bloquear(cn, cuenta);
            if (c == null) {
                throw new SQLException("La cuenta " + cuenta + " no existe o no está activa.");
            }
            BigDecimal nuevoSaldo;
            if (TIPO_RETIRO.equals(tipoCodigo)) {
                if (c.saldo.compareTo(monto) < 0) {
                    throw new SQLException("Saldo insuficiente. Saldo disponible: $" + formato(c.saldo));
                }
                nuevoSaldo = c.saldo.subtract(monto);
            } else {
                nuevoSaldo = c.saldo.add(monto);
            }
            int nromov = c.contMov + 1;

            actualizarCuenta(cn, cuenta, nuevoSaldo, nromov);
            insertarMovimiento(cn, cuenta, nromov, empleado(codEmp), tipoCodigo, monto, null);
            cn.commit();

            result.setSuccess(true);
            result.setMessage(TIPO_RETIRO.equals(tipoCodigo) ? "Retiro realizado exitosamente." : "Depósito realizado exitosamente.");
            result.setNromov(nromov);
            result.setNuevoSaldo(nuevoSaldo.doubleValue());
            result.setTitular(c.titular);
            return result;
        } catch (Exception e) {
            rollback(cn);
            return fallo(result, e.getMessage());
        } finally {
            cerrar(cn);
        }
    }

    public OperationResult registrarTransferencia(String cuentaOrigen, String cuentaDestino, double importe, String codEmp) {
        OperationResult result = nuevoResultado("TRANSFERENCIA", cuentaOrigen, cuentaDestino, importe);
        String error = validar(cuentaOrigen, importe);
        if (error == null && vacio(cuentaDestino)) {
            error = "Debe indicar la cuenta de destino.";
        }
        if (error == null && cuentaOrigen.trim().equals(cuentaDestino.trim())) {
            error = "La cuenta de origen y la de destino no pueden ser la misma.";
        }
        if (error != null) {
            return fallo(result, error);
        }
        String origen = cuentaOrigen.trim();
        String destino = cuentaDestino.trim();
        BigDecimal monto = monto(importe);
        Connection cn = null;
        try {
            cn = AccesoDB.getConnection();
            cn.setAutoCommit(false);

            // Se bloquean ambas cuentas siempre en el mismo orden (por código) para evitar interbloqueos.
            CuentaBloqueada o, d;
            if (origen.compareTo(destino) < 0) {
                o = bloquear(cn, origen);
                d = bloquear(cn, destino);
            } else {
                d = bloquear(cn, destino);
                o = bloquear(cn, origen);
            }
            if (o == null) {
                throw new SQLException("La cuenta de origen " + origen + " no existe o no está activa.");
            }
            if (d == null) {
                throw new SQLException("La cuenta de destino " + destino + " no existe o no está activa.");
            }
            if (o.saldo.compareTo(monto) < 0) {
                throw new SQLException("Saldo insuficiente en cuenta origen. Saldo disponible: $" + formato(o.saldo));
            }

            BigDecimal saldoOrigen = o.saldo.subtract(monto);
            BigDecimal saldoDestino = d.saldo.add(monto);
            int movOrigen = o.contMov + 1;
            int movDestino = d.contMov + 1;
            String emp = empleado(codEmp);

            actualizarCuenta(cn, origen, saldoOrigen, movOrigen);
            actualizarCuenta(cn, destino, saldoDestino, movDestino);
            insertarMovimiento(cn, origen, movOrigen, emp, TIPO_TRANSF_SALIDA, monto, destino);
            insertarMovimiento(cn, destino, movDestino, emp, TIPO_TRANSF_INGRESO, monto, origen);
            cn.commit();

            result.setSuccess(true);
            result.setMessage("Transferencia de $" + formato(monto) + " a " + d.titular + " (" + destino + ") realizada exitosamente.");
            result.setNromov(movOrigen);
            result.setNuevoSaldo(saldoOrigen.doubleValue());
            result.setTitular(o.titular);
            return result;
        } catch (Exception e) {
            rollback(cn);
            return fallo(result, e.getMessage());
        } finally {
            cerrar(cn);
        }
    }

    // ------------------------------------------------------------------ Auxiliares JDBC

    /** Datos de una cuenta leída con bloqueo de fila (SELECT ... FOR UPDATE). */
    private static final class CuentaBloqueada {
        BigDecimal saldo;
        int contMov;
        String titular;
    }

    private CuentaBloqueada bloquear(Connection cn, String cuenta) throws SQLException {
        String sql = "SELECT c.dec_cuensaldo, c.int_cuencontmov, "
                   + "TRIM(CONCAT(cl.vch_clienombre, ' ', cl.vch_cliepaterno)) AS titular "
                   + "FROM Cuenta c JOIN Cliente cl ON c.chr_cliecodigo = cl.chr_cliecodigo "
                   + "WHERE c.chr_cuencodigo = ? AND c.vch_cuenestado = 'ACTIVO' FOR UPDATE";
        try (PreparedStatement pstm = cn.prepareStatement(sql)) {
            pstm.setString(1, cuenta);
            try (ResultSet rs = pstm.executeQuery()) {
                if (!rs.next()) {
                    return null;
                }
                CuentaBloqueada c = new CuentaBloqueada();
                c.saldo = rs.getBigDecimal("dec_cuensaldo");
                c.contMov = rs.getInt("int_cuencontmov");
                c.titular = rs.getString("titular");
                return c;
            }
        }
    }

    private void actualizarCuenta(Connection cn, String cuenta, BigDecimal saldo, int contMov) throws SQLException {
        try (PreparedStatement pstm = cn.prepareStatement(
                "UPDATE Cuenta SET dec_cuensaldo = ?, int_cuencontmov = ? WHERE chr_cuencodigo = ?")) {
            pstm.setBigDecimal(1, saldo);
            pstm.setInt(2, contMov);
            pstm.setString(3, cuenta);
            pstm.executeUpdate();
        }
    }

    private void insertarMovimiento(Connection cn, String cuenta, int nromov, String codEmp, String tipo,
                                    BigDecimal importe, String cuentaReferencia) throws SQLException {
        String sql = "INSERT INTO Movimiento(chr_cuencodigo, int_movinumero, dtt_movifecha, chr_emplcodigo, "
                   + "chr_tipocodigo, dec_moviimporte, chr_cuenreferencia) VALUES (?, ?, SYSDATE(), ?, ?, ?, ?)";
        try (PreparedStatement pstm = cn.prepareStatement(sql)) {
            pstm.setString(1, cuenta);
            pstm.setInt(2, nromov);
            pstm.setString(3, codEmp);
            pstm.setString(4, tipo);
            pstm.setBigDecimal(5, importe);
            pstm.setString(6, cuentaReferencia);
            pstm.executeUpdate();
        }
    }

    private CuentaDTO mapCuenta(ResultSet rs) throws SQLException {
        CuentaDTO dto = new CuentaDTO();
        dto.setCuenta(rs.getString("chr_cuencodigo"));
        dto.setSaldo(rs.getBigDecimal("dec_cuensaldo").doubleValue());
        dto.setEstado(rs.getString("vch_cuenestado"));
        dto.setContMov(rs.getInt("int_cuencontmov"));
        dto.setCliente(rs.getString("titular"));
        dto.setMoneda(rs.getString("vch_monedescripcion"));
        return dto;
    }

    // ------------------------------------------------------------------ Validaciones y utilidades

    private static String validar(String cuenta, double importe) {
        if (vacio(cuenta)) {
            return "Debe indicar el número de cuenta.";
        }
        if (Double.isNaN(importe) || Double.isInfinite(importe) || importe <= 0) {
            return "El importe debe ser mayor que cero.";
        }
        return null;
    }

    private static OperationResult nuevoResultado(String tipo, String cuenta, String destino, double importe) {
        OperationResult r = new OperationResult();
        r.setTipoOperacion(tipo);
        r.setCuenta(cuenta);
        r.setCuentaDestino(destino);
        r.setImporte(importe);
        return r;
    }

    private static OperationResult fallo(OperationResult r, String mensaje) {
        r.setSuccess(false);
        r.setMessage(mensaje == null ? "Error inesperado al procesar la operación." : mensaje);
        return r;
    }

    private static BigDecimal monto(double importe) {
        return BigDecimal.valueOf(importe).setScale(2, RoundingMode.HALF_UP);
    }

    private static String formato(BigDecimal valor) {
        return String.format(Locale.US, "%.2f", valor);
    }

    private static String empleado(String codEmp) {
        return vacio(codEmp) ? EMPLEADO_DEFAULT : codEmp.trim();
    }

    private static boolean vacio(String s) {
        return s == null || s.trim().isEmpty();
    }

    private static void rollback(Connection cn) {
        try {
            if (cn != null) cn.rollback();
        } catch (SQLException ignored) {
        }
    }

    private static void cerrar(Connection cn) {
        try {
            if (cn != null) cn.close();
        } catch (SQLException ignored) {
        }
    }
}
