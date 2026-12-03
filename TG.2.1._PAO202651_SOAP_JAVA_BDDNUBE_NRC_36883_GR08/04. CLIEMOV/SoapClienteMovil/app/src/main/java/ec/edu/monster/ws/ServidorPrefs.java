package ec.edu.monster.ws;

import android.content.Context;
import android.content.SharedPreferences;

/** Guarda en el teléfono el servidor SOAP elegido en "Configurar Servidor". */
public final class ServidorPrefs {

    private static final String PREFS_NAME = "EurekaBankSoapPrefs";
    private static final String KEY_SERVER = "server_host";

    private ServidorPrefs() {
    }

    public static void init(Context context) {
        if (context == null) {
            return;
        }
        String guardado = context.getSharedPreferences(PREFS_NAME, Context.MODE_PRIVATE).getString(KEY_SERVER, null);
        if (guardado != null && !guardado.trim().isEmpty()) {
            SoapApiClient.setServerHost(guardado);
        }
    }

    public static void guardar(Context context, String host) {
        if (host == null || host.trim().isEmpty()) {
            return;
        }
        SoapApiClient.setServerHost(host);
        if (context != null) {
            SharedPreferences prefs = context.getSharedPreferences(PREFS_NAME, Context.MODE_PRIVATE);
            prefs.edit().putString(KEY_SERVER, host.trim()).apply();
        }
    }
}
