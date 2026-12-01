// Funciones auxiliares del cliente para EurekaBankMashup
document.addEventListener('DOMContentLoaded', () => {
    const formsConfirm = document.querySelectorAll('form[data-confirm]');
    formsConfirm.forEach(form => {
        form.addEventListener('submit', (e) => {
            const msg = form.getAttribute('data-confirm');
            if (msg && !window.confirm(msg)) {
                e.preventDefault();
            }
        });
    });
});
