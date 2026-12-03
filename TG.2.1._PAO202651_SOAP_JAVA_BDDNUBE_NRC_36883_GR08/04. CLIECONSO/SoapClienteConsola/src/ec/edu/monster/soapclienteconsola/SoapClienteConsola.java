package ec.edu.monster.soapclienteconsola;

import ec.edu.monster.vista.ConsolaView;

/**
 * Cliente de consola SOAP (JAX-WS) de EurekaBank bajo el patrón MVC.
 *
 * @author Grupo 08 (Gustavo Molina / Daniela Tituaña) - NRC 36883
 */
public class SoapClienteConsola {

    public static void main(String[] args) {
        new ConsolaView().iniciar();
    }
}
