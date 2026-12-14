package ec.edu.monster.vista;

import ec.edu.monster.ws.ServidorUsuario;
import java.awt.Color;
import java.awt.Component;
import java.awt.Cursor;
import java.awt.GridLayout;
import java.awt.event.KeyEvent;
import javax.swing.BorderFactory;
import javax.swing.JFrame;
import javax.swing.JLabel;
import javax.swing.JMenu;
import javax.swing.JMenuBar;
import javax.swing.JMenuItem;
import javax.swing.JOptionPane;
import javax.swing.JPanel;
import javax.swing.JTextField;

/**
 * Opción "Cambiar servidor" del cliente de escritorio: muestra el servidor actual, pide la IP del equipo
 * servidor, la valida, prueba la conexión y la guarda para la próxima vez (por usuario, fuera del repositorio).
 *
 * @author Grupo 08 (Gustavo Molina / Daniela Tituaña) - NRC 36883
 */
public final class ServidorDialogo {

    private static final String TITULO = "Cambiar servidor";

    private ServidorDialogo() {
    }

    /** Agrega a la ventana el menú "Servidor > Cambiar servidor..." y muestra el servidor en el título. */
    public static void instalar(final JFrame ventana, final String tituloBase) {
        JMenuBar barra = new JMenuBar();
        JMenu menu = new JMenu("Servidor");
        menu.setMnemonic(KeyEvent.VK_S);
        JMenuItem cambiar = new JMenuItem("Cambiar servidor...");
        cambiar.addActionListener(e -> {
            mostrar(ventana);
            actualizarTitulo(ventana, tituloBase);
        });
        menu.add(cambiar);
        barra.add(menu);
        ventana.setJMenuBar(barra);
        actualizarTitulo(ventana, tituloBase);
        ventana.pack();
    }

    private static void actualizarTitulo(JFrame ventana, String tituloBase) {
        ventana.setTitle(tituloBase + " - Servidor: " + ServidorUsuario.servidorActual());
    }

    /** Muestra el diálogo. Devuelve true si se guardó o se borró la IP. */
    public static boolean mostrar(Component padre) {
        String guardado = ServidorUsuario.leerGuardado();
        JTextField campo = new JTextField(guardado != null ? guardado : "", 30);

        while (true) {
            JPanel panel = new JPanel(new GridLayout(0, 1, 0, 4));
            panel.add(new JLabel("Servidor actual: " + ServidorUsuario.servidorActual()));
            panel.add(new JLabel("Origen: " + ServidorUsuario.describirOrigen()));
            if (ServidorUsuario.variable() != null) {
                JLabel aviso = new JLabel("La variable " + ServidorUsuario.VARIABLE
                        + " está definida y tiene prioridad sobre la IP guardada.");
                aviso.setForeground(new Color(180, 60, 0));
                panel.add(aviso);
            }
            JLabel ayuda = new JLabel("<html>IP del equipo servidor (ej. " + ServidorUsuario.EJEMPLO
                    + "), IP:puerto o la URL completa.<br>En el servidor, la IP aparece con el comando ipconfig.</html>");
            ayuda.setBorder(BorderFactory.createEmptyBorder(8, 0, 0, 0));
            panel.add(ayuda);
            panel.add(campo);

            Object[] opciones = {"Probar y guardar", "Borrar IP guardada", "Cancelar"};
            int r = JOptionPane.showOptionDialog(padre, panel, TITULO, JOptionPane.DEFAULT_OPTION,
                    JOptionPane.PLAIN_MESSAGE, null, opciones, opciones[0]);

            if (r == 1) {
                try {
                    ServidorUsuario.borrarGuardado();
                    JOptionPane.showMessageDialog(padre, "Se borró la IP guardada.\nServidor: "
                            + ServidorUsuario.servidorActual(), TITULO, JOptionPane.INFORMATION_MESSAGE);
                    return true;
                } catch (IllegalArgumentException e) {
                    JOptionPane.showMessageDialog(padre, e.getMessage(), TITULO, JOptionPane.ERROR_MESSAGE);
                    continue;
                }
            }
            if (r != 0) {
                return false;
            }

            String url;
            try {
                url = ServidorUsuario.completar(campo.getText());
            } catch (IllegalArgumentException e) {
                JOptionPane.showMessageDialog(padre, e.getMessage(), TITULO, JOptionPane.ERROR_MESSAGE);
                continue;
            }

            ServidorUsuario.Resultado prueba;
            Cursor anterior = padre != null ? padre.getCursor() : null;
            if (padre != null) {
                padre.setCursor(Cursor.getPredefinedCursor(Cursor.WAIT_CURSOR));
            }
            try {
                prueba = ServidorUsuario.probar(url);
            } finally {
                if (padre != null) {
                    padre.setCursor(anterior);
                }
            }

            if (!prueba.isExitoso()) {
                int guardar = JOptionPane.showConfirmDialog(padre, prueba.getMensaje()
                        + "\n\n¿Desea guardar la dirección " + url + " de todas formas?", TITULO,
                        JOptionPane.YES_NO_OPTION, JOptionPane.WARNING_MESSAGE);
                if (guardar != JOptionPane.YES_OPTION) {
                    campo.setText(url);
                    continue;
                }
            }
            try {
                ServidorUsuario.guardar(url);
            } catch (IllegalArgumentException e) {
                JOptionPane.showMessageDialog(padre, e.getMessage(), TITULO, JOptionPane.ERROR_MESSAGE);
                continue;
            }
            String mensaje = (prueba.isExitoso() ? prueba.getMensaje() + "\n\n" : "")
                    + "Servidor guardado para la próxima vez: " + url;
            if (ServidorUsuario.variable() != null) {
                mensaje += "\n\nAviso: la variable " + ServidorUsuario.VARIABLE + " tiene prioridad sobre esta IP.";
            }
            JOptionPane.showMessageDialog(padre, mensaje, TITULO, JOptionPane.INFORMATION_MESSAGE);
            return true;
        }
    }
}
