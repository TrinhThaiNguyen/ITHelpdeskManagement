/* wwwroot/js/departments.js
   - form[data-confirm]  : asks for confirmation before submit
   - .dp-counter         : live character counter (data-for, data-max)
   - #departmentForm     : locks the save button after a valid submit */
(function () {
    'use strict';

    document.addEventListener('DOMContentLoaded', function () {
        document.querySelectorAll('form[data-confirm]').forEach(function (form) {
            form.addEventListener('submit', function (e) {
                if (!window.confirm(form.dataset.confirm)) {
                    e.preventDefault();
                }
            });
        });

        document.querySelectorAll('.dp-counter').forEach(function (counter) {
            var input = document.getElementById(counter.dataset.for);
            if (!input) return;

            var max = parseInt(counter.dataset.max || '0', 10);

            function update() {
                var length = (input.value || '').length;
                counter.textContent = max ? length + ' / ' + max : length + ' chars';
                counter.classList.toggle('warn', max > 0 && length >= max * 0.9 && length < max);
                counter.classList.toggle('full', max > 0 && length >= max);
            }

            input.addEventListener('input', update);
            update();
        });

        var form = document.getElementById('departmentForm');
        var button = document.getElementById('saveButton');

        if (form && button) {
            form.addEventListener('submit', function () {
                if (window.jQuery && jQuery(form).valid && !jQuery(form).valid()) return;

                button.disabled = true;
                var text = button.querySelector('.btn-text');
                if (text) text.textContent = button.dataset.busy || 'Saving...';
            });
        }
    });
})();