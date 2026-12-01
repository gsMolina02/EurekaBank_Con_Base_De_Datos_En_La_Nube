<%@ page contentType="text/html;charset=UTF-8" %>
<%
    if (session != null && session.getAttribute("clienteId") != null) {
        response.sendRedirect(request.getContextPath() + "/dashboard");
    } else {
        response.sendRedirect(request.getContextPath() + "/login");
    }
%>
