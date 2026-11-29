(function () {
    'use strict';

    const container = document.getElementById('ingredient-rows');
    const template = document.getElementById('ingredient-row-template');
    const addButton = document.getElementById('add-ingredient');

    if (!container || !template || !addButton) {
        return;
    }

    const form = container.closest('form');
    let nextIndex = container.querySelectorAll('.ingredient-row').length;

    function refreshValidation() {
        if (!window.jQuery || !jQuery.validator || !jQuery.validator.unobtrusive) {
            return;
        }

        const $form = jQuery(form);
        $form.removeData('validator');
        $form.removeData('unobtrusiveValidation');
        jQuery.validator.unobtrusive.parse($form);
    }

    addButton.addEventListener('click', function () {
        const html = template.innerHTML.replaceAll('__index__', String(nextIndex++));
        container.insertAdjacentHTML('beforeend', html);
        refreshValidation();
    });

    container.addEventListener('click', function (event) {
        const button = event.target.closest('.remove-ingredient');
        if (!button) {
            return;
        }

        if (container.querySelectorAll('.ingredient-row').length > 1) {
            button.closest('.ingredient-row').remove();
        }
    });

    container.addEventListener('change', function (event) {
        const select = event.target.closest('.ingredient-select');
        if (!select) {
            return;
        }

        const unit = select.selectedOptions[0]?.dataset.unit;
        if (unit) {
            select.closest('.ingredient-row').querySelector('.unit-select').value = unit;
        }
    });
})();