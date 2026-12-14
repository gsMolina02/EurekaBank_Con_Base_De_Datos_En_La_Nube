package ec.edu.monster.mashup;

import android.os.Bundle;
import android.text.InputType;
import android.view.View;
import android.widget.AdapterView;
import android.widget.Button;
import android.widget.EditText;
import android.widget.LinearLayout;
import android.widget.Spinner;

import java.util.ArrayList;
import java.util.Arrays;
import java.util.List;
import java.util.Locale;
import java.util.Map;

import ec.edu.monster.ws.MashupApiClient;

/** Conversion informativa con Frankfurter (no modifica saldos ni registra movimientos). */
public class DivisasActivity extends MashupActivity {

    private final List<Map<String, String>> cuentas = new ArrayList<>();
    private Spinner cuenta, origen, destino;
    private EditText cantidad;
    private LinearLayout resultado;

    @Override
    protected void onCreate(Bundle savedInstanceState) {
        super.onCreate(savedInstanceState);
        construir("Conversión de divisas");
        cuenta = selector(new ArrayList<>(List.of("Cantidad manual")));
        cantidad = campo("Cantidad a convertir", InputType.TYPE_CLASS_NUMBER | InputType.TYPE_NUMBER_FLAG_DECIMAL);
        origen = selector(Arrays.asList(TipoCambio.MONEDAS));
        destino = selector(Arrays.asList(TipoCambio.MONEDAS));
        destino.setSelection(1);
        Button convertir = boton("💱 Convertir");
        convertir.setOnClickListener(v -> convertir());
        cuerpo.addView(tarjeta(titulo("SALDO DE UNA CUENTA PROPIA O CANTIDAD"), cuenta, cantidad,
                titulo("DE"), origen, titulo("A"), destino, convertir));
        resultado = tarjeta(titulo("RESULTADO (FRANKFURTER API)"));
        cuerpo.addView(resultado);

        cuenta.setOnItemSelectedListener(new AdapterView.OnItemSelectedListener() {
            @Override
            public void onItemSelected(AdapterView<?> p, View view, int pos, long id) {
                boolean porCuenta = pos > 0;
                cantidad.setEnabled(!porCuenta);
                origen.setEnabled(!porCuenta);
                if (porCuenta) {
                    cantidad.setText(v(cuentas.get(pos - 1), "saldo"));
                    origen.setSelection(0); // las cuentas de EurekaBank estan en USD
                }
            }

            @Override
            public void onNothingSelected(AdapterView<?> p) {
            }
        });

        if (MashupSesion.esCliente()) {
            enSegundoPlano(() -> MashupApiClient.cuentasCliente(usuario()), lista -> {
                List<String> items = new ArrayList<>(List.of("Cantidad manual"));
                for (Map<String, String> c : lista) {
                    cuentas.add(c);
                    items.add(v(c, "cuenta") + " • saldo " + dinero(v(c, "saldo"), v(c, "moneda")));
                }
                cuenta.setAdapter(selector(items).getAdapter());
            });
        }
    }

    private void convertir() {
        resultado.removeViews(1, resultado.getChildCount() - 1);
        double monto;
        int pos = cuenta.getSelectedItemPosition();
        try {
            // Con cuenta, el saldo es el del servidor (solo cuentas del cliente autenticado).
            monto = Double.parseDouble(pos > 0 ? v(cuentas.get(pos - 1), "saldo")
                    : cantidad.getText().toString().trim().replace(',', '.'));
        } catch (NumberFormatException e) {
            monto = 0;
        }
        if (monto <= 0) {
            resultado.addView(texto("Ingrese una cantidad mayor que cero o seleccione una cuenta.", 14, ROJO, true));
            return;
        }
        final double cant = monto;
        String de = TipoCambio.MONEDAS[origen.getSelectedItemPosition()];
        String a = TipoCambio.MONEDAS[destino.getSelectedItemPosition()];
        enSegundoPlano(() -> {
            try {
                return TipoCambio.tasa(de, a);
            } catch (Exception e) {
                throw new MashupException(503, "No fue posible consultar el servicio de tipos de cambio (Frankfurter). Intente más tarde.");
            }
        }, r -> {
            double tasa = Double.parseDouble(r[0]);
            resultado.addView(texto(String.format(Locale.US, "%,.2f %s = %,.2f %s", cant, de, cant * tasa, a), 20, AZUL, true));
            resultado.addView(texto("Tasa: 1 " + de + " = " + r[0] + " " + a, 14, "#0F172A", false));
            resultado.addView(texto("Fecha de la tasa: " + r[1], 12, GRIS, false));
            resultado.addView(texto("Conversión informativa: no modifica saldos.", 11, GRIS, false));
        });
    }
}
