package ec.edu.monster.mashup.model;

import java.io.Serializable;
import java.util.Objects;

/** Clave primaria compuesta de Movimiento (cuenta + número de movimiento). */
public class MovimientoId implements Serializable {

    private static final long serialVersionUID = 1L;

    private String cuenta;
    private int numero;

    public MovimientoId() {
    }

    public MovimientoId(String cuenta, int numero) {
        this.cuenta = cuenta;
        this.numero = numero;
    }

    @Override
    public boolean equals(Object o) {
        if (this == o) {
            return true;
        }
        if (!(o instanceof MovimientoId)) {
            return false;
        }
        MovimientoId otro = (MovimientoId) o;
        return numero == otro.numero && Objects.equals(cuenta, otro.cuenta);
    }

    @Override
    public int hashCode() {
        return Objects.hash(cuenta, numero);
    }
}
