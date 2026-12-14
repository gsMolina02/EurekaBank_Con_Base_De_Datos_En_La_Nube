package ec.edu.monster.mashup;

/** Error del servicio MASHUP (mensaje del servidor) o servidor no disponible (status 503). */
public class MashupException extends Exception {

    private final int status;

    public MashupException(int status, String mensaje) {
        super(mensaje);
        this.status = status;
    }

    public int getStatus() {
        return status;
    }
}
