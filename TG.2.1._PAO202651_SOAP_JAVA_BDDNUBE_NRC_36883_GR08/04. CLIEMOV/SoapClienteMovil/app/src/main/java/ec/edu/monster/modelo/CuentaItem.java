package ec.edu.monster.modelo;

public class CuentaItem {
    private String cuenta;
    private String titular;
    private double saldo;
    private String moneda;

    public CuentaItem() {
    }

    public CuentaItem(String cuenta, String titular, double saldo, String moneda) {
        this.cuenta = cuenta;
        this.titular = titular;
        this.saldo = saldo;
        this.moneda = moneda;
    }

    public String getCuenta() {
        return cuenta;
    }

    public void setCuenta(String cuenta) {
        this.cuenta = cuenta;
    }

    public String getTitular() {
        return titular;
    }

    public void setTitular(String titular) {
        this.titular = titular;
    }

    public double getSaldo() {
        return saldo;
    }

    public void setSaldo(double saldo) {
        this.saldo = saldo;
    }

    public String getMoneda() {
        return moneda;
    }

    public void setMoneda(String moneda) {
        this.moneda = moneda;
    }

    public boolean esDolares() {
        return moneda == null || moneda.isEmpty() || moneda.toLowerCase().contains("dolar") || moneda.toLowerCase().contains("usd");
    }

    public String getSimboloMoneda() {
        return "$";
    }

    public String getNombreMoneda() {
        return (moneda != null && !moneda.isEmpty()) ? moneda + " ($)" : "USD ($)";
    }

    public String getBadgeMoneda() {
        return (moneda != null && !moneda.isEmpty()) ? "[$ " + moneda.toUpperCase() + "]" : "[$ USD]";
    }

    @Override
    public String toString() {
        if (cuenta == null || cuenta.isEmpty()) {
            return titular != null ? titular : "-- Seleccione Cuenta --";
        }
        return getBadgeMoneda() + " " + cuenta + " - " + titular;
    }
}
