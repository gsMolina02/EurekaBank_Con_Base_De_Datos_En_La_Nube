package ec.edu.monster.mashup;

import android.graphics.Bitmap;

import com.google.zxing.BarcodeFormat;
import com.journeyapps.barcodescanner.BarcodeEncoder;

import java.util.regex.Pattern;

/** Contenido del QR de cobro de EurekaBank: EUREKABANK|PAY|token (token UUID), igual que el portal web. */
public final class QrPago {

    private static final Pattern UUID = Pattern.compile(
            "^[0-9a-fA-F]{8}-[0-9a-fA-F]{4}-[0-9a-fA-F]{4}-[0-9a-fA-F]{4}-[0-9a-fA-F]{12}$");

    private QrPago() {
    }

    /**
     * Token del QR leido o escrito: "EUREKABANK|PAY|token" o el token solo; null si no es un cobro de EurekaBank.
     * Solo es una ayuda de usabilidad: el servidor siempre verifica el token, su estado y su vigencia.
     */
    public static String extraerToken(String contenido) {
        if (contenido == null) {
            return null;
        }
        String v = contenido.trim();
        String[] partes = v.split("\\|");
        if (partes.length == 3) {
            if (!"EUREKABANK".equals(partes[0]) || !"PAY".equals(partes[1])) {
                return null;
            }
            v = partes[2].trim();
        }
        return UUID.matcher(v).matches() ? v.toLowerCase() : null;
    }

    /** Imagen del QR (ZXing) para mostrarla en la caja del establecimiento. */
    public static Bitmap imagen(String contenido, int lado) throws Exception {
        return new BarcodeEncoder().encodeBitmap(contenido, BarcodeFormat.QR_CODE, lado, lado);
    }
}
