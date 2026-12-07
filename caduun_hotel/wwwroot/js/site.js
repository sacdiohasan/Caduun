document.addEventListener('DOMContentLoaded', () => {
    const sidebar = document.getElementById('chSidebar');
    const backdrop = document.getElementById('chBackdrop');
    const toggleBtn = document.getElementById('chSidebarToggle');

    function closeSidebar() {
        sidebar?.classList.remove('show');
        backdrop?.classList.remove('show');
    }

    toggleBtn?.addEventListener('click', () => {
        sidebar?.classList.toggle('show');
        backdrop?.classList.toggle('show');
    });

    backdrop?.addEventListener('click', closeSidebar);

    // Auto-dismiss alert banners after 6 seconds
    document.querySelectorAll('.alert-dismissible.ch-auto-hide').forEach(el => {
        setTimeout(() => {
            const bsAlert = bootstrap.Alert.getOrCreateInstance(el);
            bsAlert.close();
        }, 6000);
    });
});
