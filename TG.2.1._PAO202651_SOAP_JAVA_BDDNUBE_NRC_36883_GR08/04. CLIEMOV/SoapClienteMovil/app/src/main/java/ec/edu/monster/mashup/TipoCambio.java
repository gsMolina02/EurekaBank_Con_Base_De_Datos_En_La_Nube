package ec.edu.monster.mashup;

import org.json.JSONObject;

import java.io.ByteArrayOutputStream;
import java.io.InputStream;
import java.net.HttpURLConnection;
import java.net.URL;
import java.nio.charset.StandardCharsets;

/** Tipos de cambio con Frankfurter API v2, consultada directamente desde la app (taller, Parte V). */
public final class TipoCambio {

    public static final String[] MONEDAS = {"USD", "EUR", "GBP", "JPY", "CAD", "CHF", "COP", "PEN", "MXN", "BRL"};

    private TipoCambio() {
    }

    /** @return {tasa, fecha}. Se ejecuta fuera del hilo principal. */
    public static String[] tasa(String origen, String destino) throws Exception {
        if (origen.equals(destino)) {
            return new String[]{"1", ""};
        }
        HttpURLConnection c = (HttpURLConnection) new URL(
                "https://api.frankfurter.dev/v2/rate/" + origen + "/" + destino).openConnection();
        c.setConnectTimeout(15000);
        c.setReadTimeout(15000);
        try {
            if (c.getResponseCode() != 200) {
                throw new Exception("HTTP " + c.getResponseCode());
            }
            JSONObject j = new JSONObject(leer(c.getInputStream()));
            double tasa = j.getDouble("rate");
            if (tasa <= 0) {
                throw new Exception("Cotización no válida");
            }
            return new String[]{j.getString("rate"), j.optString("date", "")};
        } finally {
            c.disconnect();
        }
    }

    static String leer(InputStream in) throws Exception {
        ByteArrayOutputStream out = new ByteArrayOutputStream();
        byte[] b = new byte[4096];
        int n;
        while ((n = in.read(b)) > 0) {
            out.write(b, 0, n);
        }
        return out.toString(StandardCharsets.UTF_8.name());
    }
}
