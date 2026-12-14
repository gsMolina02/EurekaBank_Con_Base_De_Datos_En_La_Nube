package ec.edu.monster.mashup;

import android.content.Intent;
import android.os.Bundle;
import android.widget.Button;
import android.widget.LinearLayout;

import ec.edu.monster.ws.MashupApiClient;

/** Comprobante de un pago QR confirmado del propio cliente (consultado al servidor). */
public class ComprobanteActivity extends MashupActivity {

    @Override
    protected void onCreate(Bundle savedInstanceState) {
        super.onCreate(savedInstanceState);
        construir("Comprobante");
        String referencia = getIntent().getStringExtra("referencia");
        String aviso = getIntent().getStringExtra("aviso");
        LinearLayout datos = tarjeta(titulo("COMPROBANTE DE PAGO QR"));
        cuerpo.addView(datos);
        Button historial = boton("Ver historial de pagos", "#E2E8F0", "#334155");
        historial.setOnClickListener(v -> {
            startActivity(new Intent(this, HistorialPagosActivity.class));
            finish();
        });
        cuerpo.addView(historial);

        enSegundoPlano(() -> MashupApiClient.comprobante(usuario(), referencia), c -> {
            if (aviso != null && !aviso.isEmpty()) {
                datos.addView(texto("✅ " + aviso, 16, VERDE, true));
            }
            if (c == null) {
                datos.addView(texto("Comprobante no encontrado.", 15, ROJO, true));
                return;
            }
            datos.addView(texto(dinero(v(c, "importe"), v(c, "moneda")), 24, AZUL, true));
            datos.addView(texto("Estado: " + v(c, "estado"), 14, colorEstado(v(c, "estado")), true));
            datos.addView(texto("Fecha: " + v(c, "fechaPago"), 14, "#0F172A", false));
            datos.addView(texto("Establecimiento: " + v(c, "establecimiento"), 14, "#0F172A", false));
            datos.addView(texto("RUC: " + v(c, "rucEstablecimiento"), 14, "#0F172A", false));
            datos.addView(texto("Cliente: " + v(c, "cliente"), 14, "#0F172A", false));
            datos.addView(texto("Cuenta origen: " + v(c, "cuentaOrigen"), 14, "#0F172A", false));
            datos.addView(texto("Referencia: " + v(c, "referencia"), 12, GRIS, false));
        });
    }
}
