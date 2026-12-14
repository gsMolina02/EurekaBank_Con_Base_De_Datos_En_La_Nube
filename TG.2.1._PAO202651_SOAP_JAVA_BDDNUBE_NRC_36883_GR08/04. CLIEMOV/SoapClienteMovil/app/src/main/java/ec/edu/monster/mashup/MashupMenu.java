package ec.edu.monster.mashup;

import android.app.Activity;
import android.content.Intent;
import android.graphics.Color;
import android.graphics.Typeface;
import android.view.View;
import android.view.ViewGroup;
import android.widget.Button;
import android.widget.LinearLayout;
import android.widget.TextView;

import java.util.Map;
import java.util.concurrent.Executors;

import ec.edu.monster.ws.MashupApiClient;

/**
 * Agrega al menu principal las opciones del MASHUP segun el rol que devuelve el servidor (operacion perfil).
 * Si el servidor no responde, el menu queda como estaba.
 */
public final class MashupMenu {

    private MashupMenu() {
    }

    /**
     * @param contenedor LinearLayout del menu
     * @param antesDe    vista antes de la cual se insertan los botones (p. ej. "Cerrar sesion"); null = al final
     * @param fondo      drawable de los botones del menu (para mantener el estilo); 0 = color azul
     */
    public static void agregar(Activity a, String usuario, LinearLayout contenedor, View antesDe, int fondo) {
        MashupSesion.usuario = usuario == null ? "" : usuario;
        MashupSesion.perfil = null;
        Executors.newSingleThreadExecutor().execute(() -> {
            Map<String, String> perfil;
            try {
                perfil = MashupApiClient.perfil(MashupSesion.usuario);
            } catch (Exception e) {
                return;
            }
            if (perfil == null) {
                return;
            }
            a.runOnUiThread(() -> {
                MashupSesion.perfil = perfil;
                int pos = antesDe == null ? contenedor.getChildCount() : contenedor.indexOfChild(antesDe);
                if (pos < 0) {
                    pos = contenedor.getChildCount();
                }
                boolean admin = MashupSesion.esAdministrador(), cliente = MashupSesion.esCliente();
                TextView seccion = new TextView(a);
                seccion.setText("MASHUP" + (admin ? " • ESTABLECIMIENTO" : cliente ? " • CLIENTE" : ""));
                seccion.setTextColor(Color.parseColor("#1E3C72"));
                seccion.setTypeface(Typeface.DEFAULT_BOLD);
                seccion.setPadding(0, dp(a, 6), 0, dp(a, 8));
                contenedor.addView(seccion, pos++);
                if (cliente) {
                    pos = boton(a, contenedor, pos, fondo, "📷 Pagar con QR", PagarQRActivity.class);
                    pos = boton(a, contenedor, pos, fondo, "🧾 Historial de pagos QR", HistorialPagosActivity.class);
                }
                if (admin) {
                    pos = boton(a, contenedor, pos, fondo, "🏪 Establecimientos y QR", AdminEstablecimientosActivity.class);
                    pos = boton(a, contenedor, pos, fondo, "📋 Pagos QR (anular)", AdminPagosActivity.class);
                }
                pos = boton(a, contenedor, pos, fondo, "💱 Conversión de divisas", DivisasActivity.class);
                boton(a, contenedor, pos, fondo, "📍 Agencias (mapa y rutas)", AgenciasActivity.class);
            });
        });
    }

    private static int boton(Activity a, LinearLayout contenedor, int pos, int fondo, String texto, Class<?> destino) {
        Button b = new Button(a);
        b.setText(texto);
        b.setAllCaps(true); // igual que los botones originales del menu
        b.setTextColor(Color.WHITE);
        b.setTextSize(16);
        b.setTypeface(Typeface.DEFAULT_BOLD);
        if (fondo != 0) {
            b.setBackgroundResource(fondo);
        } else {
            b.setBackgroundColor(Color.parseColor("#1E3C72"));
        }
        b.setOnClickListener(v -> a.startActivity(new Intent(a, destino)));
        LinearLayout.LayoutParams lp = new LinearLayout.LayoutParams(ViewGroup.LayoutParams.MATCH_PARENT, dp(a, 56));
        lp.setMargins(0, 0, 0, dp(a, 14));
        contenedor.addView(b, pos, lp);
        return pos + 1;
    }

    private static int dp(Activity a, int v) {
        return Math.round(v * a.getResources().getDisplayMetrics().density);
    }
}
