/* wwwroot/js/users.js
   - form[data-confirm] : confirm before submit
   - .us-counter        : live counter for the role-change reason
   - #roleForm          : locks the button after a valid submit */
(function () {
    'use strict';

    document.addEventListener('DOMContentLoaded', function () {
        document.querySelectorAll('form[data-confirm]').forEach(function (form) {
            form.addEventListener('submit', function (e) {
                if (!window.confirm(form.dataset.confirm)) {
                    e.preventDefault();
                    return;
                }

                var button = form.querySelector('[data-busy]');
                if (button) {
                    button.disabled = true;
                    var text = button.querySelector('.btn-text');
                    if (text) text.textContent = button.dataset.busy;
                }
            });
        });

        document.querySelectorAll('.us-counter').forEach(function (counter) {
            var input = document.getElementById(counter.dataset.for);
            if (!input) return;

            var max = parseInt(counter.dataset.max || '0', 10);
            var min = parseInt(counter.dataset.min || '0', 10);

            function update() {
                var length = (input.value || '').length;
                counter.textContent = length + ' / ' + max;
                counter.classList.toggle('warn', length > 0 && length < min);
                counter.classList.toggle('full', length >= max);
            }

            input.addEventListener('input', update);
            update();
        });
    });
})();