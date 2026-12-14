package ec.edu.monster.mashup;

import android.content.Intent;
import android.os.Bundle;
import android.widget.LinearLayout;

import java.util.Map;

import ec.edu.monster.ws.MashupApiClient;

/** Historial de pagos QR del cliente autenticado. */
public class HistorialPagosActivity extends MashupActivity {

    @Override
    protected void onCreate(Bundle savedInstanceState) {
        super.onCreate(savedInstanceState);
        construir("Historial de pagos QR");
        enSegundoPlano(() -> MashupApiClient.historialPagos(usuario()), pagos -> {
            if (pagos.isEmpty()) {
                cuerpo.addView(vacio("No hay pagos QR registrados."));
            }
            for (Map<String, String> p : pagos) {
                boolean confirmado = "CONFIRMADO".equalsIgnoreCase(v(p, "estado"));
                LinearLayout t = tarjeta(
                        texto(v(p, "establecimiento"), 16, "#0F172A", true),
                        texto("- " + dinero(v(p, "importe"), v(p, "moneda")), 17, ROJO, true),
                        texto(v(p, "fechaPago") + " • cta. " + v(p, "cuentaOrigen"), 12, GRIS, false),
                        texto(v(p, "estado"), 12, colorEstado(v(p, "estado")), true),
                        confirmado ? texto("Toque para ver el comprobante", 11, AZUL, false) : null);
                if (confirmado) {
                    String referencia = v(p, "referencia");
                    t.setOnClickListener(x -> {
                        Intent i = new Intent(this, ComprobanteActivity.class);
                        i.putExtra("referencia", referencia);
                        startActivity(i);
                    });
                }
                cuerpo.addView(t);
            }
        });
    }
}
