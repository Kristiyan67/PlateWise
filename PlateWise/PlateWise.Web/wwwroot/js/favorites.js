(function () {
    'use strict';

    function render(button, isFavorite) {
        button.classList.toggle('btn-danger', isFavorite);
        button.classList.toggle('btn-outline-danger', !isFavorite);
        button.setAttribute('aria-pressed', String(isFavorite));
        button.querySelector('i').className = 'bi ' + (isFavorite ? 'bi-heart-fill' : 'bi-heart');
        button.querySelector('.favorite-label').textContent = isFavorite ? 'Saved' : 'Save to favorites';
    }

    document.addEventListener('submit', async function (event) {
        const form = event.target;

        if (!(form instanceof HTMLFormElement) || !form.classList.contains('favorite-form')) {
            return;
        }

        event.preventDefault();

        const button = form.querySelector('button');
        button.disabled = true;

        try {
            const response = await fetch(form.action, {
                method: 'POST',
                body: new FormData(form),
                headers: { 'X-Requested-With': 'XMLHttpRequest' },
                credentials: 'same-origin'
            });

            if (!response.ok) {
                throw new Error('Request failed with status ' + response.status);
            }

            const data = await response.json();
            render(button, data.isFavorite);
        } catch (error) {
            window.location.reload();
        } finally {
            button.disabled = false;
        }
    });
})();