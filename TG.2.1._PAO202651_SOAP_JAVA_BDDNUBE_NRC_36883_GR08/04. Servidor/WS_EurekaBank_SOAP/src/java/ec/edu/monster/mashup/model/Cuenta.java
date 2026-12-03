package ec.edu.monster.mashup.model;

import jakarta.persistence.*;
import java.math.BigDecimal;

/** Entidad JPA de la tabla Cuenta (solo los campos que usa el MASHUP). */
@Entity
@Table(name = "Cuenta")
public class Cuenta {

    @Id
    @Column(name = "chr_cuencodigo", length = 8)
    private String idCuenta;

    @ManyToOne(fetch = FetchType.LAZY)
    @JoinColumn(name = "chr_cliecodigo")
    private Cliente cliente;

    @Column(name = "chr_monecodigo", length = 2)
    private String moneda;

    @Column(name = "dec_cuensaldo", precision = 12, scale = 2)
    private BigDecimal saldo;

    @Column(name = "vch_cuenestado")
    private String estado;

    @Column(name = "int_cuencontmov")
    private int contadorMovimientos;

    public Cuenta() {
    }

    public String getIdCuenta() {
        return idCuenta;
    }

    public Cliente getCliente() {
        return cliente;
    }

    public String getMoneda() {
        return moneda;
    }

    /** Código ISO de la moneda: en eurekabank las monedas 01 y 02 son dólares. */
    public String getMonedaIso() {
        return "USD";
    }

    public BigDecimal getSaldo() {
        return saldo;
    }

    public void setSaldo(BigDecimal saldo) {
        this.saldo = saldo;
    }

    public String getEstado() {
        return estado;
    }

    public boolean isActiva() {
        return "ACTIVO".equalsIgnoreCase(estado);
    }

    public int getContadorMovimientos() {
        return contadorMovimientos;
    }

    /** Incrementa int_cuencontmov y devuelve el número del nuevo movimiento. */
    public int siguienteMovimiento() {
        contadorMovimientos++;
        return contadorMovimientos;
    }
}
