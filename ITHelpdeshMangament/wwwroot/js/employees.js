/* wwwroot/js/employees.js
   - form[data-confirm]  : asks for confirmation before submit
   - #employeeForm       : locks the save button after a valid submit */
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

        var employeeForm = document.getElementById('employeeForm');
        var saveButton = document.getElementById('saveButton');

        if (employeeForm && saveButton) {
            employeeForm.addEventListener('submit', function () {
                if (window.jQuery && jQuery(employeeForm).valid && !jQuery(employeeForm).valid()) return;

                saveButton.disabled = true;
                var text = saveButton.querySelector('.btn-text');
                if (text) text.textContent = saveButton.dataset.busy || 'Saving...';
            });
        }
    });
})();