package ec.edu.monster.mashup;

import android.Manifest;
import android.annotation.SuppressLint;
import android.content.pm.PackageManager;
import android.location.Location;
import android.location.LocationManager;
import android.os.Bundle;
import android.view.ViewGroup;
import android.webkit.WebView;
import android.webkit.WebViewClient;
import android.widget.Button;
import android.widget.LinearLayout;

import androidx.core.app.ActivityCompat;
import androidx.core.content.ContextCompat;

import org.json.JSONArray;
import org.json.JSONObject;

import java.util.Locale;
import java.util.Map;

import ec.edu.monster.ws.MashupApiClient;

/**
 * Encuentra tu agencia: Leaflet + OSRM Table/Route en un WebView (assets/agencias_movil.html, adaptado del
 * mapa del portal web). La app aporta la ubicacion del GPS del telefono y las agencias del servidor.
 */
public class AgenciasActivity extends MashupActivity {

    private static final double LAT_PRUEBA = -0.3125, LON_PRUEBA = -78.4453; // ESPE Sangolqui
    // Origen https ficticio: las teselas de OpenStreetMap exigen Referer y el WebView no lo envia desde file://.
    private static final String ORIGEN = "https://appassets.androidplatform.net/";
    private static final int PERMISO_GPS = 41;

    private WebView web;
    private boolean listo, hayUbicacion;
    /** Scripts pedidos antes de que termine de cargar la pagina del mapa; se ejecutan en onPageFinished. */
    private final java.util.List<String> pendientes = new java.util.ArrayList<>();

    @SuppressLint("SetJavaScriptEnabled")
    @Override
    protected void onCreate(Bundle savedInstanceState) {
        super.onCreate(savedInstanceState);
        construir("Agencias");

        LinearLayout botones = new LinearLayout(this);
        Button gps = boton("📍 GPS");
        Button espe = boton("🏫 ESPE", "#E2E8F0", "#334155");
        Button buscar = boton("🔎 Buscar", VERDE, "#FFFFFF");
        for (Button b : new Button[]{gps, espe, buscar}) {
            LinearLayout.LayoutParams lp = new LinearLayout.LayoutParams(0, dp(48), 1);
            lp.setMargins(dp(3), 0, dp(3), 0);
            botones.addView(b, lp);
        }
        gps.setOnClickListener(v -> ubicacionGps());
        espe.setOnClickListener(v -> fijar(LAT_PRUEBA, LON_PRUEBA, "de prueba (ESPE)"));
        buscar.setOnClickListener(v -> buscar());

        web = new WebView(this);
        web.getSettings().setJavaScriptEnabled(true);
        web.getSettings().setDomStorageEnabled(true);
        web.setWebViewClient(new WebViewClient() {
            @Override
            public void onPageFinished(WebView view, String url) {
                listo = true;
                for (String js : pendientes) {
                    web.evaluateJavascript(js, null);
                }
                pendientes.clear();
            }
        });
        // El WebView ocupa la pantalla (fuera del ScrollView de la base).
        ViewGroup raiz = (ViewGroup) cuerpo.getParent().getParent();
        raiz.removeView((android.view.View) cuerpo.getParent());
        raiz.addView(botones);
        raiz.addView(web, new LinearLayout.LayoutParams(ViewGroup.LayoutParams.MATCH_PARENT, 0, 1));
        try {
            web.loadDataWithBaseURL(ORIGEN, TipoCambio.leer(getAssets().open("agencias_movil.html")),
                    "text/html", "UTF-8", null);
        } catch (Exception e) {
            alerta("Agencias", "No se pudo cargar el mapa: " + e.getMessage());
        }
    }

    private void ubicacionGps() {
        if (ContextCompat.checkSelfPermission(this, Manifest.permission.ACCESS_FINE_LOCATION)
                != PackageManager.PERMISSION_GRANTED) {
            ActivityCompat.requestPermissions(this, new String[]{
                    Manifest.permission.ACCESS_FINE_LOCATION, Manifest.permission.ACCESS_COARSE_LOCATION}, PERMISO_GPS);
            return;
        }
        LocationManager lm = (LocationManager) getSystemService(LOCATION_SERVICE);
        String proveedor = lm.isProviderEnabled(LocationManager.GPS_PROVIDER) ? LocationManager.GPS_PROVIDER
                : LocationManager.NETWORK_PROVIDER;
        try {
            lm.getCurrentLocation(proveedor, null, getMainExecutor(), loc -> {
                Location l = loc != null ? loc : lm.getLastKnownLocation(proveedor);
                if (l == null) {
                    alerta("Ubicación", "No fue posible obtener su ubicación (¿GPS apagado?). Use la ubicación de prueba (ESPE).");
                } else {
                    fijar(l.getLatitude(), l.getLongitude(), "del GPS");
                }
            });
        } catch (SecurityException | IllegalArgumentException e) {
            alerta("Ubicación", "No fue posible obtener su ubicación. Use la ubicación de prueba (ESPE).");
        }
    }

    @Override
    public void onRequestPermissionsResult(int code, String[] permisos, int[] resultados) {
        super.onRequestPermissionsResult(code, permisos, resultados);
        if (code == PERMISO_GPS) {
            if (resultados.length > 0 && resultados[0] == PackageManager.PERMISSION_GRANTED) {
                ubicacionGps();
            } else {
                alerta("Ubicación", "Sin permiso de ubicación. Puede usar la ubicación de prueba (ESPE).");
            }
        }
    }

    private void fijar(double lat, double lon, String origen) {
        ejecutarJs(String.format(Locale.US, "fijarUbicacion(%f, %f, %s)", lat, lon, JSONObject.quote(origen)));
        hayUbicacion = true;
    }

    private void buscar() {
        if (!hayUbicacion) {
            alerta("Agencias", "Primero obtenga su ubicación (GPS o ubicación de prueba).");
            return;
        }
        enSegundoPlano(MashupApiClient::listarAgencias, agencias -> {
            JSONArray arr = new JSONArray();
            try {
                for (Map<String, String> a : agencias) {
                    JSONObject j = new JSONObject();
                    j.put("idAgencia", v(a, "idAgencia"));
                    j.put("nombre", v(a, "nombre"));
                    j.put("direccion", v(a, "direccion"));
                    j.put("ciudad", v(a, "ciudad"));
                    j.put("horario", v(a, "horario"));
                    j.put("latitud", Double.parseDouble(v(a, "latitud")));
                    j.put("longitud", Double.parseDouble(v(a, "longitud")));
                    arr.put(j);
                }
            } catch (Exception e) {
                alerta("Agencias", "Datos de agencias no válidos: " + e.getMessage());
                return;
            }
            ejecutarJs("mostrarAgencias(" + arr + ")");
        });
    }

    private void ejecutarJs(String js) {
        if (listo) {
            web.evaluateJavascript(js, null);
        } else {
            pendientes.add(js);
        }
    }
}
