(function () {
    'use strict';

    const container = document.getElementById('notification-toasts');

    if (!container || !window.signalR || !window.bootstrap) {
        return;
    }

    function show(notification) {
        const recipeId = Number(notification && notification.recipeId);

        if (!notification || typeof notification.message !== 'string' || !Number.isInteger(recipeId)) {
            return;
        }

        const toast = document.createElement('div');
        toast.className = 'toast align-items-center';
        toast.setAttribute('role', 'alert');
        toast.setAttribute('aria-live', 'assertive');
        toast.setAttribute('aria-atomic', 'true');

        const wrapper = document.createElement('div');
        wrapper.className = 'd-flex';

        const body = document.createElement('div');
        body.className = 'toast-body';

        const icon = document.createElement('i');
        icon.className = 'bi bi-bell-fill text-warning me-2';
        icon.setAttribute('aria-hidden', 'true');

        const link = document.createElement('a');
        link.href = '/Recipes/Details/' + recipeId;
        link.textContent = notification.message;

        body.append(icon, link);

        const close = document.createElement('button');
        close.type = 'button';
        close.className = 'btn-close me-2 m-auto';
        close.setAttribute('data-bs-dismiss', 'toast');
        close.setAttribute('aria-label', 'Close');

        wrapper.append(body, close);
        toast.append(wrapper);
        container.append(toast);

        toast.addEventListener('hidden.bs.toast', function () {
            toast.remove();
        });

        new bootstrap.Toast(toast, { delay: 8000 }).show();
    }

    const connection = new signalR.HubConnectionBuilder()
        .withUrl('/hubs/notifications')
        .withAutomaticReconnect()
        .build();

    connection.on('ReceiveNotification', show);

    connection.start().catch(function (error) {
        console.warn('Notifications are unavailable:', error);
    });
})();