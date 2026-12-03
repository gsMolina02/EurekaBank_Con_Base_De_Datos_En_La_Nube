package ec.edu.monster.mashup.model;

import jakarta.persistence.*;
import java.math.BigDecimal;
import java.time.LocalDate;

/** Entidad JPA de la tabla Movimiento (débitos y créditos del pago QR). */
@Entity
@Table(name = "Movimiento")
@IdClass(MovimientoId.class)
public class Movimiento {

    @Id
    @Column(name = "chr_cuencodigo", length = 8)
    private String cuenta;

    @Id
    @Column(name = "int_movinumero")
    private int numero;

    @Column(name = "dtt_movifecha")
    private LocalDate fecha;

    @Column(name = "chr_emplcodigo", length = 4)
    private String empleado;

    @Column(name = "chr_tipocodigo", length = 3)
    private String tipo;

    @Column(name = "dec_moviimporte", precision = 12, scale = 2)
    private BigDecimal importe;

    @Column(name = "chr_cuenreferencia", length = 8)
    private String cuentaReferencia;

    public Movimiento() {
    }

    public Movimiento(Cuenta cuenta, String tipo, BigDecimal importe, String empleado, String cuentaReferencia) {
        this.cuenta = cuenta.getIdCuenta();
        this.numero = cuenta.siguienteMovimiento();
        this.fecha = LocalDate.now();
        this.tipo = tipo;
        this.importe = importe;
        this.empleado = empleado;
        this.cuentaReferencia = cuentaReferencia;
    }

    public String getCuenta() {
        return cuenta;
    }

    public int getNumero() {
        return numero;
    }

    public String getTipo() {
        return tipo;
    }

    public BigDecimal getImporte() {
        return importe;
    }
}
