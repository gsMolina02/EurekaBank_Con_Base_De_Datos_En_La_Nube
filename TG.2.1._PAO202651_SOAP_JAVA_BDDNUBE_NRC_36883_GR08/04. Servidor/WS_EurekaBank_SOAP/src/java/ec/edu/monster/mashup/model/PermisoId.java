package ec.edu.monster.mashup.model;

import java.io.Serializable;
import java.util.Objects;

/** Clave primaria compuesta de Permiso (empleado + módulo). */
public class PermisoId implements Serializable {

    private static final long serialVersionUID = 1L;

    private String empleado;
    private int modulo;

    public PermisoId() {
    }

    @Override
    public boolean equals(Object o) {
        if (this == o) {
            return true;
        }
        if (!(o instanceof PermisoId)) {
            return false;
        }
        PermisoId otro = (PermisoId) o;
        return modulo == otro.modulo && Objects.equals(empleado, otro.empleado);
    }

    @Override
    public int hashCode() {
        return Objects.hash(empleado, modulo);
    }
}
