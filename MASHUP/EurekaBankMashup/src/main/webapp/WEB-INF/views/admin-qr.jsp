<%@ page contentType="text/html;charset=UTF-8" %>
<%@ page import="java.util.List" %>
<%@ page import="com.eurekabank.model.Establecimiento" %>
<%@ page import="com.eurekabank.model.CodigoQR" %>
<%@ page import="com.eurekabank.config.HtmlUtil" %>
<%
    List<Establecimiento> establecimientos = (List<Establecimiento>) request.getAttribute("establecimientos");
    List<CodigoQR> codigos = (List<CodigoQR>) request.getAttribute("codigos");
    String csrfToken = (String) request.getAttribute("csrfToken");
    String ok = request.getParameter("ok");
    String error = request.getParameter("error");
%>
<!DOCTYPE html>
<html lang="es">
<head>
    <meta charset="UTF-8">
    <meta name="viewport" content="width=device-width, initial-scale=1.0">
    <title>Administración QR - EurekaBank</title>
    <link rel="stylesheet" href="${pageContext.request.contextPath}/css/estilos.css">
</head>
<body>
<main>
    <header>
        <div>
            <h1>Administración de Comercios y Códigos QR</h1>
            <p>Registro de establecimientos comerciales y generación de imágenes QR mediante ZXing</p>
        </div>
    </header>

    <nav>
        <a href="${pageContext.request.contextPath}/dashboard">Inicio</a>
        <a href="${pageContext.request.contextPath}/cuentas">Mis cuentas</a>
        <a href="${pageContext.request.contextPath}/pago-qr">Pagar mediante QR</a>
        <a href="${pageContext.request.contextPath}/agencias.jsp">Agencias y rutas</a>
        <a class="active" href="${pageContext.request.contextPath}/admin/qr">Admin QR</a>
        <a class="logout-link" href="${pageContext.request.contextPath}/logout">Cerrar sesión</a>
    </nav>

    <% if ("qr".equals(ok)) { %>
        <div class="alert alert-success">Nuevo código QR generado correctamente.</div>
    <% } else if ("establecimiento".equals(ok)) { %>
        <div class="alert alert-success">Establecimiento comercial, cuenta receptora y código QR creados correctamente.</div>
    <% } else if (error != null) { %>
        <div class="alert alert-error">Error al procesar la solicitud (verifique que el RUC o correo no estén duplicados).</div>
    <% } %>

    <div class="grid-2">
        <section class="card">
            <h2>Registrar nuevo establecimiento</h2>
            <form method="POST" action="${pageContext.request.contextPath}/admin/qr">
                <input type="hidden" name="csrfToken" value="<%= HtmlUtil.escape(csrfToken) %>">
                <input type="hidden" name="accion" value="crearEstablecimiento">

                <label for="nombre">Nombre comercial:</label>
                <input id="nombre" type="text" name="nombre" placeholder="Ej. Farmacia Salud Total" required>

                <label for="ruc">RUC:</label>
                <input id="ruc" type="text" name="ruc" placeholder="Ej. 1799999999003" required>

                <label for="direccion">Dirección:</label>
                <input id="direccion" type="text" name="direccion" placeholder="Av. Shyris y Portugal, Quito">

                <label for="telefono">Teléfono:</label>
                <input id="telefono" type="text" name="telefono" placeholder="022555123">

                <label for="correo">Correo:</label>
                <input id="correo" type="email" name="correo" placeholder="pagos@comercio.com" required>

                <button type="submit">Registrar comercio y generar QR</button>
            </form>
        </section>

        <section class="card">
            <h2>Generar nuevo token QR para comercio existente</h2>
            <form method="POST" action="${pageContext.request.contextPath}/admin/qr">
                <input type="hidden" name="csrfToken" value="<%= HtmlUtil.escape(csrfToken) %>">
                <input type="hidden" name="accion" value="generar">

                <label for="idEstablecimiento">Establecimiento:</label>
                <select id="idEstablecimiento" name="idEstablecimiento" required>
                    <% if (establecimientos != null) {
                           for (Establecimiento e : establecimientos) { %>
                        <option value="<%= e.getIdEstablecimiento() %>">
                            <%= HtmlUtil.escape(e.getNombre()) %> (RUC: <%= HtmlUtil.escape(e.getRuc()) %> - Saldo: USD <%= e.getCuentaReceptora().getSaldo() %>)
                        </option>
                    <%     }
                       } %>
                </select>
                <button type="submit">Generar nuevo código QR</button>
            </form>

            <h3 style="margin-top:24px;">Establecimientos registrados</h3>
            <table>
                <thead>
                    <tr>
                        <th>Nombre</th>
                        <th>Cuenta Receptora</th>
                        <th>Saldo</th>
                    </tr>
                </thead>
                <tbody>
                <% if (establecimientos != null) {
                       for (Establecimiento e : establecimientos) { %>
                    <tr>
                        <td><%= HtmlUtil.escape(e.getNombre()) %></td>
                        <td><%= HtmlUtil.escape(e.getCuentaReceptora().getNumeroCuenta()) %></td>
                        <td><strong>USD <%= e.getCuentaReceptora().getSaldo() %></strong></td>
                    </tr>
                <%     }
                   } %>
                </tbody>
            </table>
        </section>
    </div>

    <section class="card">
        <h2>Códigos QR Activos (Generados con ZXing)</h2>
        <div class="grid-3">
            <% if (codigos != null) {
                   for (CodigoQR qr : codigos) { %>
                <div class="qr-card">
                    <h3 style="margin-top:0;"><%= HtmlUtil.escape(qr.getEstablecimiento().getNombre()) %></h3>
                    <img src="${pageContext.request.contextPath}/qr/imagen?id=<%= qr.getIdQR() %>"
                         alt="QR <%= HtmlUtil.escape(qr.getEstablecimiento().getNombre()) %>">
                    <div class="token-box">EUREKABANK|PAY|<%= HtmlUtil.escape(qr.getToken()) %></div>
                    <a class="btn btn-sm" target="_blank"
                       href="${pageContext.request.contextPath}/qr/imagen?id=<%= qr.getIdQR() %>">
                        Abrir PNG
                    </a>
                </div>
            <%     }
               } %>
        </div>
    </section>
</main>
</body>
</html>
