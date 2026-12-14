package ec.edu.monster.mashup;

import android.app.AlertDialog;
import android.graphics.Color;
import android.graphics.Typeface;
import android.graphics.drawable.GradientDrawable;
import android.os.Bundle;
import android.text.InputType;
import android.view.Gravity;
import android.view.MenuItem;
import android.view.View;
import android.view.ViewGroup;
import android.widget.ArrayAdapter;
import android.widget.Button;
import android.widget.EditText;
import android.widget.LinearLayout;
import android.widget.ProgressBar;
import android.widget.ScrollView;
import android.widget.Spinner;
import android.widget.TextView;

import androidx.appcompat.app.AppCompatActivity;

import java.util.List;
import java.util.Locale;
import java.util.concurrent.ExecutorService;
import java.util.concurrent.Executors;

/**
 * Base de las pantallas del MASHUP: barra de titulo con "atras", cuerpo desplazable, indicador de carga,
 * llamadas al servidor fuera del hilo principal y controles con el estilo de la app (azul #1E3C72).
 *
 * Grupo 08 (Gustavo Molina / Daniela Tituaña) - NRC 36883
 */
public abstract class MashupActivity extends AppCompatActivity {

    public static final String AZUL = "#1E3C72";
    public static final String VERDE = "#2E7D32";
    public static final String ROJO = "#C62828";
    public static final String NARANJA = "#E65100";
    public static final String GRIS = "#64748B";

    protected final ExecutorService ejecutor = Executors.newSingleThreadExecutor();
    protected LinearLayout cuerpo;
    private ProgressBar cargando;

    /** Tarea que llama al servidor (se ejecuta en segundo plano). */
    public interface Tarea<T> {
        T ejecutar() throws Exception;
    }

    /** Continuacion en el hilo principal con el resultado. */
    public interface Listo<T> {
        void con(T resultado);
    }

    protected void construir(String titulo) {
        setTitle(titulo);
        if (getSupportActionBar() != null) {
            getSupportActionBar().setDisplayHomeAsUpEnabled(true);
        }
        LinearLayout raiz = new LinearLayout(this);
        raiz.setOrientation(LinearLayout.VERTICAL);
        raiz.setBackgroundColor(Color.parseColor("#F1F5F9"));
        cargando = new ProgressBar(this, null, android.R.attr.progressBarStyleHorizontal);
        cargando.setIndeterminate(true);
        cargando.setVisibility(View.INVISIBLE);
        raiz.addView(cargando, new LinearLayout.LayoutParams(ViewGroup.LayoutParams.MATCH_PARENT, dp(6)));
        cuerpo = new LinearLayout(this);
        cuerpo.setOrientation(LinearLayout.VERTICAL);
        cuerpo.setPadding(dp(16), dp(8), dp(16), dp(24));
        ScrollView scroll = new ScrollView(this);
        scroll.addView(cuerpo);
        raiz.addView(scroll, new LinearLayout.LayoutParams(ViewGroup.LayoutParams.MATCH_PARENT, 0, 1));
        setContentView(raiz);
    }

    @Override
    public boolean onOptionsItemSelected(MenuItem item) {
        if (item.getItemId() == android.R.id.home) {
            finish();
            return true;
        }
        return super.onOptionsItemSelected(item);
    }

    @Override
    protected void onDestroy() {
        super.onDestroy();
        ejecutor.shutdownNow();
    }

    protected String usuario() {
        return MashupSesion.usuario;
    }

    /** Ejecuta la tarea en segundo plano; los errores se muestran en un dialogo con el mensaje del servidor. */
    protected <T> void enSegundoPlano(Tarea<T> tarea, Listo<T> listo) {
        cargando.setVisibility(View.VISIBLE);
        ejecutor.execute(() -> {
            try {
                T r = tarea.ejecutar();
                runOnUiThread(() -> {
                    cargando.setVisibility(View.INVISIBLE);
                    if (!isFinishing()) {
                        listo.con(r);
                    }
                });
            } catch (MashupException e) {
                runOnUiThread(() -> {
                    cargando.setVisibility(View.INVISIBLE);
                    alerta(e.getStatus() == 503 ? "Servidor no disponible" : "Operación no válida", e.getMessage());
                });
            } catch (Exception e) {
                runOnUiThread(() -> {
                    cargando.setVisibility(View.INVISIBLE);
                    alerta("Error", e.getMessage() == null ? e.toString() : e.getMessage());
                });
            }
        });
    }

    protected void alerta(String titulo, String mensaje) {
        if (isFinishing()) {
            return;
        }
        new AlertDialog.Builder(this).setTitle(titulo).setMessage(mensaje).setPositiveButton("Aceptar", null).show();
    }

    protected void confirmar(String titulo, String mensaje, String si, Runnable accion) {
        new AlertDialog.Builder(this).setTitle(titulo).setMessage(mensaje)
                .setPositiveButton(si, (d, w) -> accion.run())
                .setNegativeButton("Cancelar", null).show();
    }

    // ------------------------------------------------------------ Controles

    protected int dp(int v) {
        return Math.round(v * getResources().getDisplayMetrics().density);
    }

    protected TextView titulo(String texto) {
        TextView t = texto(texto, 12, AZUL, true);
        t.setPadding(0, dp(10), 0, dp(4));
        return t;
    }

    protected TextView texto(String texto, int sp, String color, boolean negrita) {
        TextView t = new TextView(this);
        t.setText(texto);
        t.setTextSize(sp);
        t.setTextColor(Color.parseColor(color));
        if (negrita) {
            t.setTypeface(Typeface.DEFAULT_BOLD);
        }
        t.setPadding(0, dp(2), 0, dp(2));
        return t;
    }

    protected Button boton(String texto, String fondo, String colorTexto) {
        Button b = new Button(this);
        b.setText(texto);
        b.setAllCaps(false);
        b.setTextColor(Color.parseColor(colorTexto));
        b.setTypeface(Typeface.DEFAULT_BOLD);
        GradientDrawable g = new GradientDrawable();
        g.setColor(Color.parseColor(fondo));
        g.setCornerRadius(dp(10));
        b.setBackground(g);
        LinearLayout.LayoutParams lp = new LinearLayout.LayoutParams(ViewGroup.LayoutParams.MATCH_PARENT, dp(48));
        lp.setMargins(0, dp(6), 0, dp(6));
        b.setLayoutParams(lp);
        return b;
    }

    protected Button boton(String texto) {
        return boton(texto, AZUL, "#FFFFFF");
    }

    protected EditText campo(String hint, int inputType) {
        EditText e = new EditText(this);
        e.setHint(hint);
        e.setInputType(inputType);
        e.setSingleLine(true);
        e.setTextSize(15);
        return e;
    }

    protected EditText campo(String hint) {
        return campo(hint, InputType.TYPE_CLASS_TEXT);
    }

    protected Spinner selector(List<String> opciones) {
        Spinner s = new Spinner(this);
        ArrayAdapter<String> a = new ArrayAdapter<>(this, android.R.layout.simple_spinner_item, opciones);
        a.setDropDownViewResource(android.R.layout.simple_spinner_dropdown_item);
        s.setAdapter(a);
        return s;
    }

    protected LinearLayout tarjeta(View... hijos) {
        LinearLayout t = new LinearLayout(this);
        t.setOrientation(LinearLayout.VERTICAL);
        t.setPadding(dp(14), dp(12), dp(14), dp(12));
        GradientDrawable g = new GradientDrawable();
        g.setColor(Color.WHITE);
        g.setCornerRadius(dp(12));
        g.setStroke(dp(1), Color.parseColor("#CBD5E1"));
        t.setBackground(g);
        LinearLayout.LayoutParams lp = new LinearLayout.LayoutParams(ViewGroup.LayoutParams.MATCH_PARENT,
                ViewGroup.LayoutParams.WRAP_CONTENT);
        lp.setMargins(0, dp(6), 0, dp(6));
        t.setLayoutParams(lp);
        for (View h : hijos) {
            if (h != null) {
                t.addView(h);
            }
        }
        return t;
    }

    protected TextView vacio(String texto) {
        TextView t = texto(texto, 14, GRIS, false);
        t.setGravity(Gravity.CENTER);
        t.setPadding(0, dp(16), 0, dp(16));
        return t;
    }

    // ------------------------------------------------------------ Formato

    protected static String v(java.util.Map<String, String> m, String campo) {
        String s = m == null ? null : m.get(campo);
        return s == null ? "" : s;
    }

    protected static String dinero(String valor, String moneda) {
        try {
            return String.format(Locale.US, "%,.2f %s", Double.parseDouble(valor),
                    moneda == null || moneda.isEmpty() ? "USD" : moneda);
        } catch (Exception e) {
            return valor + " " + (moneda == null ? "" : moneda);
        }
    }

    protected static String colorEstado(String estado) {
        String e = estado == null ? "" : estado.toUpperCase(Locale.ROOT);
        if (e.equals("CONFIRMADO") || e.equals("ACTIVO") || e.equals("ACTIVA")) {
            return VERDE;
        }
        if (e.equals("PENDIENTE")) {
            return NARANJA;
        }
        return ROJO;
    }
}
