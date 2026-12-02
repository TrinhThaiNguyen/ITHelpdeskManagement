/* wwwroot/js/knowledge-form.js
   Knowledge article Create / Edit: live counters + submit lock. */
(function () {
    'use strict';

    document.addEventListener('DOMContentLoaded', function () {
        var form = document.getElementById('articleForm');
        if (!form) return;

        // Live counters: <span class="kf-counter" data-for="Title" data-max="200">
        form.querySelectorAll('.kf-counter').forEach(function (counter) {
            var input = document.getElementById(counter.dataset.for);
            if (!input) return;

            var max = parseInt(counter.dataset.max || '0', 10);
            var words = counter.dataset.mode === 'words';

            function update() {
                var value = input.value || '';

                if (words) {
                    var count = value.trim() ? value.trim().split(/\s+/).length : 0;
                    counter.textContent = count + (count === 1 ? ' word' : ' words');
                    return;
                }

                counter.textContent = value.length + ' / ' + max;
                counter.classList.toggle('warn', max && value.length >= max * 0.9 && value.length < max);
                counter.classList.toggle('full', max && value.length >= max);
            }

            input.addEventListener('input', update);
            update();
        });

        // Prevent double submit once the form is valid
        var button = document.getElementById('saveButton');
        form.addEventListener('submit', function () {
            if (!button) return;
            if (window.jQuery && jQuery(form).valid && !jQuery(form).valid()) return;

            button.disabled = true;
            var text = button.querySelector('.btn-text');
            if (text) text.textContent = button.dataset.busy || 'Saving...';
        });
    });
})();