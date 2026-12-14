package ec.edu.monster.mashup;

import android.content.Intent;
import android.os.Bundle;
import android.widget.Button;
import android.widget.EditText;

import androidx.activity.result.ActivityResultLauncher;

import com.journeyapps.barcodescanner.ScanContract;
import com.journeyapps.barcodescanner.ScanOptions;

/** Lee el QR del establecimiento con la camara (ZXing) o con el token escrito/pegado como respaldo. */
public class PagarQRActivity extends MashupActivity {

    private EditText manual;

    private final ActivityResultLauncher<ScanOptions> escaner = registerForActivityResult(new ScanContract(), r -> {
        if (r.getContents() != null) {
            continuar(r.getContents());
        }
    });

    @Override
    protected void onCreate(Bundle savedInstanceState) {
        super.onCreate(savedInstanceState);
        construir("Pagar con QR");

        Button camara = boton("📷 Escanear con la cámara");
        camara.setOnClickListener(v -> {
            ScanOptions o = new ScanOptions();
            o.setDesiredBarcodeFormats(ScanOptions.QR_CODE);
            o.setPrompt("Apunte al código QR del establecimiento");
            o.setBeepEnabled(false);
            o.setOrientationLocked(false);
            escaner.launch(o);
        });
        cuerpo.addView(tarjeta(
                titulo("1. ESCANEE EL QR DEL ESTABLECIMIENTO"),
                texto("Luego verá los datos del comercio, elegirá la cuenta e ingresará el importe antes de confirmar.",
                        13, GRIS, false),
                camara));

        manual = campo("EUREKABANK|PAY|token o el token (UUID)");
        Button seguir = boton("Continuar con el token", "#FFFFFF", AZUL);
        seguir.setOnClickListener(v -> continuar(manual.getText().toString()));
        cuerpo.addView(tarjeta(titulo("RESPALDO: PEGAR O ESCRIBIR EL TOKEN"), manual, seguir));
    }

    private void continuar(String contenido) {
        String token = QrPago.extraerToken(contenido);
        if (token == null) {
            alerta("QR no válido", "El código no corresponde a un cobro de EurekaBank (se espera EUREKABANK|PAY|token).");
            return;
        }
        Intent i = new Intent(this, ConfirmarPagoActivity.class);
        i.putExtra("token", token);
        startActivity(i);
    }
}
