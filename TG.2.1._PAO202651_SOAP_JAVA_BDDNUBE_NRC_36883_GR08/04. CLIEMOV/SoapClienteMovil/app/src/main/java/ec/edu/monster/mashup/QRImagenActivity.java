package ec.edu.monster.mashup;

import android.os.Bundle;
import android.widget.ImageView;
import android.widget.LinearLayout;

import ec.edu.monster.ws.MashupApiClient;

/** Imagen del QR activo de un establecimiento (contenido EUREKABANK|PAY|token del servidor). */
public class QRImagenActivity extends MashupActivity {

    @Override
    protected void onCreate(Bundle savedInstanceState) {
        super.onCreate(savedInstanceState);
        construir("QR de cobro");
        long idQR = getIntent().getLongExtra("idQR", 0);
        String nombre = getIntent().getStringExtra("nombre");
        LinearLayout t = tarjeta(texto(nombre == null ? "" : nombre, 18, "#0F172A", true));
        cuerpo.addView(t);
        enSegundoPlano(() -> MashupApiClient.contenidoCodigoQR(usuario(), idQR), contenido -> {
            if (contenido == null) {
                t.addView(texto("Código QR no disponible (inactivo o expirado).", 15, ROJO, true));
                return;
            }
            try {
                ImageView img = new ImageView(this);
                img.setContentDescription("ImagenQR");
                img.setImageBitmap(QrPago.imagen(contenido, 800));
                LinearLayout.LayoutParams lp = new LinearLayout.LayoutParams(dp(280), dp(280));
                lp.gravity = android.view.Gravity.CENTER_HORIZONTAL;
                t.addView(img, lp);
            } catch (Exception e) {
                t.addView(texto("No se pudo generar la imagen del QR: " + e.getMessage(), 14, ROJO, false));
            }
            t.addView(texto("El cliente escanea este código y escribe el importe en su app o en el portal web.", 13, GRIS, false));
            t.addView(texto(contenido, 11, GRIS, false));
        });
    }
}
