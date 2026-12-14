package ec.edu.monster.mashup;

import android.content.Intent;
import android.os.Bundle;
import android.text.InputType;
import android.widget.Button;
import android.widget.EditText;
import android.widget.LinearLayout;
import android.widget.Spinner;

import java.math.BigDecimal;
import java.util.ArrayList;
import java.util.List;
import java.util.Map;
import java.util.UUID;

import ec.edu.monster.ws.MashupApiClient;

/**
 * Identifica el comercio del token y procesa el pago (procesarPago). Una clave de idempotencia (UUID) por
 * intento de pago: si el envio falla y se reintenta desde esta pantalla, se reutiliza la misma clave y el
 * servidor no debita dos veces.
 */
public class ConfirmarPagoActivity extends MashupActivity {

    private String token;
    private String claveIdempotencia;
    private final List<Map<String, String>> cuentas = new ArrayList<>();
    private LinearLayout detalle;
    private Spinner selectorCuentas;
    private EditText importe;
    private Button pagar;

    @Override
    protected void onCreate(Bundle savedInstanceState) {
        super.onCreate(savedInstanceState);
        construir("Confirmar pago");
        token = getIntent().getStringExtra("token");
        claveIdempotencia = savedInstanceState != null && savedInstanceState.getString("clave") != null
                ? savedInstanceState.getString("clave") : UUID.randomUUID().toString();

        detalle = tarjeta(titulo("ESTABLECIMIENTO (DATOS DEL SERVIDOR)"));
        cuerpo.addView(detalle);
        selectorCuentas = selector(new ArrayList<>());
        importe = campo("Importe del pago (USD)", InputType.TYPE_CLASS_NUMBER | InputType.TYPE_NUMBER_FLAG_DECIMAL);
        pagar = boton("✅ Confirmar pago", VERDE, "#FFFFFF");
        pagar.setEnabled(false);
        pagar.setOnClickListener(v -> pagar());
        cuerpo.addView(tarjeta(titulo("CUENTA ORIGEN"), selectorCuentas, titulo("IMPORTE"), importe,
                texto("Moneda: USD. El pago debita su cuenta y acredita al establecimiento en una sola transacción.",
                        12, GRIS, false), pagar));

        enSegundoPlano(() -> {
            Map<String, String> comercio = MashupApiClient.identificarComercio(usuario(), token);
            List<Map<String, String>> lista = comercio == null ? new ArrayList<>() : MashupApiClient.cuentasCliente(usuario());
            return new Object[]{comercio, lista};
        }, r -> {
            @SuppressWarnings("unchecked") Map<String, String> comercio = (Map<String, String>) r[0];
            @SuppressWarnings("unchecked") List<Map<String, String>> lista = (List<Map<String, String>>) r[1];
            if (comercio == null) {
                detalle.addView(texto("⚠️ Código QR no disponible: no existe, está inactivo o expiró.", 15, ROJO, true));
                return;
            }
            detalle.addView(texto(v(comercio, "nombre"), 19, "#0F172A", true));
            detalle.addView(texto("RUC: " + v(comercio, "ruc"), 13, GRIS, false));
            if (!v(comercio, "direccion").isEmpty()) {
                detalle.addView(texto(v(comercio, "direccion"), 13, GRIS, false));
            }
            detalle.addView(texto("Token: " + token.substring(0, 8) + "…", 11, GRIS, false));
            cuentas.clear();
            List<String> nombres = new ArrayList<>();
            for (Map<String, String> c : lista) {
                cuentas.add(c);
                nombres.add(v(c, "cuenta") + " • saldo " + dinero(v(c, "saldo"), v(c, "moneda")));
            }
            selectorCuentas.setAdapter(selector(nombres).getAdapter());
            pagar.setEnabled(!cuentas.isEmpty());
            if (cuentas.isEmpty()) {
                detalle.addView(texto("No tiene cuentas activas para pagar.", 13, ROJO, true));
            }
        });
    }

    @Override
    protected void onSaveInstanceState(Bundle out) {
        super.onSaveInstanceState(out);
        out.putString("clave", claveIdempotencia);
    }

    private void pagar() {
        int i = selectorCuentas.getSelectedItemPosition();
        if (i < 0 || i >= cuentas.size()) {
            return;
        }
        String cuenta = v(cuentas.get(i), "cuenta");
        String monto = importe.getText().toString().trim().replace(',', '.');
        try {
            BigDecimal b = new BigDecimal(monto);
            if (b.signum() <= 0 || b.scale() > 2) {
                throw new NumberFormatException();
            }
        } catch (NumberFormatException e) {
            alerta("Importe", "Ingrese un importe mayor que cero con máximo dos decimales.");
            return;
        }
        confirmar("Confirmar pago", "¿Pagar " + dinero(monto, "USD") + " desde la cuenta " + cuenta + "?", "Pagar", () -> {
            pagar.setEnabled(false);
            enSegundoPlano(() -> MashupApiClient.procesarPago(usuario(), cuenta, token, monto, claveIdempotencia), r -> {
                pagar.setEnabled(true);
                String codigo = v(r, "codigo");
                if ("OK".equals(codigo)) {
                    Intent c = new Intent(this, ComprobanteActivity.class);
                    c.putExtra("referencia", v(r, "referencia"));
                    c.putExtra("aviso", v(r, "mensaje"));
                    startActivity(c);
                    finish();
                } else if ("DUPLICADO".equals(codigo)) {
                    alerta("Pago ya procesado", v(r, "mensaje") + "\nRevise su historial de pagos QR.");
                } else {
                    alerta("Pago no realizado", v(r, "mensaje").isEmpty() ? "No se pudo procesar el pago." : v(r, "mensaje"));
                }
            });
        });
    }
}
