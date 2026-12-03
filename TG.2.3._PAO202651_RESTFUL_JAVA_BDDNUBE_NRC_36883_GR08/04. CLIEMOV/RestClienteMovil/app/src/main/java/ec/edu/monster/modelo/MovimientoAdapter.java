package ec.edu.monster.modelo;

import android.graphics.Color;
import android.view.LayoutInflater;
import android.view.View;
import android.view.ViewGroup;
import android.widget.TextView;
import androidx.annotation.NonNull;
import androidx.recyclerview.widget.RecyclerView;

import java.text.DecimalFormat;
import java.text.SimpleDateFormat;
import java.util.List;
import java.util.Locale;

import ec.edu.monster.wseurekaclient.R;

public class MovimientoAdapter extends RecyclerView.Adapter<MovimientoAdapter.MovimientoViewHolder> {

    private List<Movimiento> movimientos;
    private SimpleDateFormat dateFormat = new SimpleDateFormat("dd/MM/yyyy", Locale.getDefault());
    private DecimalFormat moneyFormat = new DecimalFormat("#,##0.00");

    public MovimientoAdapter(List<Movimiento> movimientos) {
        this.movimientos = movimientos;
    }

    @NonNull
    @Override
    public MovimientoViewHolder onCreateViewHolder(@NonNull ViewGroup parent, int viewType) {
        View itemView = LayoutInflater.from(parent.getContext()).inflate(R.layout.item_movimiento, parent, false);
        return new MovimientoViewHolder(itemView);
    }

    @Override
    public void onBindViewHolder(@NonNull MovimientoViewHolder holder, int position) {
        Movimiento movimiento = movimientos.get(position);
        holder.textViewCuenta.setText("Cta: " + (movimiento.getCuenta() != null ? movimiento.getCuenta() : "-"));
        holder.textViewFecha.setText(movimiento.getFecha() != null ? dateFormat.format(movimiento.getFecha()) : "-");

        String tipoRaw = movimiento.getTipo() != null ? movimiento.getTipo() : "";
        if (tipoRaw.contains("|")) {
            String[] partes = tipoRaw.split("\\|", 2);
            holder.textViewTipo.setText(partes[0].trim());
            holder.textViewDetalleTransferencia.setText(partes[1].trim());
            holder.textViewDetalleTransferencia.setVisibility(View.VISIBLE);
        } else {
            holder.textViewTipo.setText(tipoRaw);
            holder.textViewDetalleTransferencia.setVisibility(View.GONE);
        }

        String accion = movimiento.getAccion() != null ? movimiento.getAccion().trim().toUpperCase() : "";
        boolean esSalida = "SALIDA".equals(accion);
        int color = esSalida ? Color.parseColor("#DC2626") : Color.parseColor("#15803D");

        holder.textViewAccion.setText(accion);
        holder.textViewAccion.setTextColor(color);

        String signo = esSalida ? "-$ " : "+$ ";
        holder.textViewImporte.setText(signo + moneyFormat.format(Math.abs(movimiento.getImporte())));
        holder.textViewImporte.setTextColor(color);
    }

    @Override
    public int getItemCount() {
        return movimientos.size();
    }

    public static class MovimientoViewHolder extends RecyclerView.ViewHolder {
        public TextView textViewCuenta;
        public TextView textViewFecha;
        public TextView textViewTipo;
        public TextView textViewDetalleTransferencia;
        public TextView textViewAccion;
        public TextView textViewImporte;

        public MovimientoViewHolder(View itemView) {
            super(itemView);
            textViewCuenta = itemView.findViewById(R.id.textViewCuentaItem);
            textViewFecha = itemView.findViewById(R.id.textViewFechaItem);
            textViewTipo = itemView.findViewById(R.id.textViewTipoItem);
            textViewDetalleTransferencia = itemView.findViewById(R.id.textViewDetalleTransferencia);
            textViewAccion = itemView.findViewById(R.id.textViewAccionItem);
            textViewImporte = itemView.findViewById(R.id.textViewImporteItem);
        }
    }

    public void updateMovimientos(List<Movimiento> nuevosMovimientos) {
        this.movimientos.clear();
        this.movimientos.addAll(nuevosMovimientos);
        notifyDataSetChanged();
    }
}
