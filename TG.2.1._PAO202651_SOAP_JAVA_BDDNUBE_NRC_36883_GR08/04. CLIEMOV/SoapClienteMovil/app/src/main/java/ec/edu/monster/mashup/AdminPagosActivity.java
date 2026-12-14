package ec.edu.monster.mashup;

import android.os.Bundle;
import android.widget.Button;
import android.widget.LinearLayout;

import java.util.Map;

import ec.edu.monster.ws.MashupApiClient;

/** Administrador: pagos QR de todos los clientes y anulacion (autorizada y auditada por el servidor). */
public class AdminPagosActivity extends MashupActivity {

    private LinearLayout lista;

    @Override
    protected void onCreate(Bundle savedInstanceState) {
        super.onCreate(savedInstanceState);
        construir("Pagos QR");
        lista = new LinearLayout(this);
        lista.setOrientation(LinearLayout.VERTICAL);
        cuerpo.addView(lista);
        cargar();
    }

    private void cargar() {
        enSegundoPlano(() -> MashupApiClient.listarPagos(usuario()), pagos -> {
            lista.removeAllViews();
            if (pagos.isEmpty()) {
                lista.addView(vacio("No hay pagos QR registrados."));
            }
            for (Map<String, String> p : pagos) {
                LinearLayout t = tarjeta(
                        texto(v(p, "establecimiento") + " • " + dinero(v(p, "importe"), v(p, "moneda")), 15, "#0F172A", true),
                        texto(v(p, "cliente") + " • cta. " + v(p, "cuentaOrigen"), 13, GRIS, false),
                        texto(v(p, "fechaPago"), 12, GRIS, false),
                        texto(v(p, "estado"), 12, colorEstado(v(p, "estado")), true));
                if ("CONFIRMADO".equalsIgnoreCase(v(p, "estado"))) {
                    String referencia = v(p, "referencia");
                    Button anular = boton("Anular pago", "#FEE2E2", ROJO);
                    anular.setOnClickListener(x -> confirmar("Anular pago",
                            "¿Anular el pago de " + dinero(v(p, "importe"), v(p, "moneda")) + "? Se revierte el débito.",
                            "Sí, anular", () -> enSegundoPlano(() -> MashupApiClient.anularPago(usuario(), referencia), r -> {
                                alerta("Anulación", v(r, "mensaje"));
                                cargar();
                            })));
                    t.addView(anular);
                }
                lista.addView(t);
            }
        });
    }
}
