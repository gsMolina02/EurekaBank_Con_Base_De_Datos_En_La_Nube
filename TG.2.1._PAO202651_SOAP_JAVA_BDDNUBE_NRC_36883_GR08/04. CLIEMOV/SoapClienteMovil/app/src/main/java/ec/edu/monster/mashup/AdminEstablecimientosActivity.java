package ec.edu.monster.mashup;

import android.content.Intent;
import android.os.Bundle;
import android.text.InputType;
import android.widget.Button;
import android.widget.EditText;
import android.widget.LinearLayout;

import java.util.Map;

import ec.edu.monster.ws.MashupApiClient;

/** Administrador: registrar establecimientos (el servidor genera su QR) y generar / ver su codigo QR. */
public class AdminEstablecimientosActivity extends MashupActivity {

    private EditText nombre, ruc, direccion, telefono, correo, cuentaReceptora;
    private LinearLayout lista;

    @Override
    protected void onCreate(Bundle savedInstanceState) {
        super.onCreate(savedInstanceState);
        construir("Establecimientos y QR");
        nombre = campo("Nombre comercial");
        ruc = campo("RUC (13 dígitos)", InputType.TYPE_CLASS_NUMBER);
        direccion = campo("Dirección");
        telefono = campo("Teléfono", InputType.TYPE_CLASS_PHONE);
        correo = campo("Correo", InputType.TYPE_TEXT_VARIATION_EMAIL_ADDRESS | InputType.TYPE_CLASS_TEXT);
        cuentaReceptora = campo("Cuenta receptora (8 dígitos)", InputType.TYPE_CLASS_NUMBER);
        Button registrar = boton("➕ Registrar establecimiento");
        registrar.setOnClickListener(v -> registrar());
        cuerpo.addView(tarjeta(titulo("NUEVO ESTABLECIMIENTO"), nombre, ruc, direccion, telefono, correo,
                cuentaReceptora, registrar));
        cuerpo.addView(titulo("ESTABLECIMIENTOS REGISTRADOS"));
        lista = new LinearLayout(this);
        lista.setOrientation(LinearLayout.VERTICAL);
        cuerpo.addView(lista);
        cargar();
    }

    private void registrar() {
        String n = nombre.getText().toString().trim(), r = ruc.getText().toString().trim();
        String c = cuentaReceptora.getText().toString().trim();
        // Validaciones de usabilidad; las reglas definitivas las aplica el servidor.
        if (n.isEmpty() || !r.matches("\\d{13}") || !c.matches("\\d{8}")) {
            alerta("Datos incompletos", "Ingrese el nombre, un RUC de 13 dígitos y una cuenta de 8 dígitos.");
            return;
        }
        enSegundoPlano(() -> MashupApiClient.registrarEstablecimiento(usuario(), n, r,
                direccion.getText().toString().trim(), telefono.getText().toString().trim(),
                correo.getText().toString().trim(), c), res -> {
            if ("true".equalsIgnoreCase(v(res, "exito"))) {
                for (EditText e : new EditText[]{nombre, ruc, direccion, telefono, correo, cuentaReceptora}) {
                    e.setText("");
                }
                alerta("Establecimiento", v(res, "mensaje"));
                cargar();
            } else {
                alerta("No se registró", v(res, "mensaje"));
            }
        });
    }

    private void cargar() {
        enSegundoPlano(() -> MashupApiClient.listarEstablecimientos(usuario()), establecimientos -> {
            lista.removeAllViews();
            if (establecimientos.isEmpty()) {
                lista.addView(vacio("No hay establecimientos registrados."));
            }
            for (Map<String, String> e : establecimientos) {
                String idQR = v(e, "idQR");
                long id = Long.parseLong(v(e, "idEstablecimiento"));
                Button verQR = boton("🔳 Ver QR");
                verQR.setEnabled(!idQR.isEmpty());
                verQR.setAlpha(idQR.isEmpty() ? 0.5f : 1f);
                verQR.setOnClickListener(x -> {
                    Intent i = new Intent(this, QRImagenActivity.class);
                    i.putExtra("idQR", Long.parseLong(idQR));
                    i.putExtra("nombre", v(e, "nombre"));
                    startActivity(i);
                });
                Button generar = boton("Generar nuevo QR", "#E2E8F0", "#334155");
                generar.setOnClickListener(x -> confirmar("Código QR",
                        "¿Generar un nuevo código QR para \"" + v(e, "nombre") + "\"?", "Generar",
                        () -> enSegundoPlano(() -> MashupApiClient.generarCodigoQR(usuario(), id), r -> {
                            alerta("Código QR", v(r, "mensaje"));
                            cargar();
                        })));
                lista.addView(tarjeta(
                        texto(v(e, "idEstablecimiento") + " - " + v(e, "nombre"), 16, "#0F172A", true),
                        texto("RUC " + v(e, "ruc") + " • cuenta " + v(e, "cuentaReceptora"), 13, GRIS, false),
                        texto("Estado: " + v(e, "estado") + " • QR: "
                                + (idQR.isEmpty() ? "sin QR activo" : v(e, "estadoQR")), 13, colorEstado(v(e, "estado")), true),
                        verQR, generar));
            }
        });
    }
}
