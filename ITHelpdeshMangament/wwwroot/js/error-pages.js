/* wwwroot/js/error-pages.js
   - [data-action="back"]  -> history.back() (falls back to the link href)
   - [data-copy]           -> copies the reference ID */
(function () {
    'use strict';

    document.addEventListener('DOMContentLoaded', function () {
        document.querySelectorAll('[data-action="back"]').forEach(function (el) {
            el.addEventListener('click', function (e) {
                if (window.history.length > 1) {
                    e.preventDefault();
                    window.history.back();
                }
            });
        });

        document.querySelectorAll('[data-copy]').forEach(function (button) {
            button.addEventListener('click', async function () {
                var value = button.dataset.copy;
                var original = button.textContent;

                try {
                    await navigator.clipboard.writeText(value);
                    button.textContent = 'Copied';
                } catch (error) {
                    button.textContent = 'Press Ctrl+C';
                }

                setTimeout(function () { button.textContent = original; }, 1800);
            });
        });
    });
})();