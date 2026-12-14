/*
 * GymLedger UI helpers (window.GL)
 *  - GL.toast(type, message)        Bootstrap toast, top-right. type: success | error | info | warning | pr (trophy, new personal record)
 *  - GL.flash(type, message)        Toast shown after the next page load (used before reloads)
 *  - GL.confirm(options)            Bootstrap confirm dialog, returns a Promise<boolean>
 *  - GL.submitForm($form, options)  AJAX-submit a form with confirm, button spinner, toasts and reload
 *  - GL.reindexSets($container)     Renumber Sets[n] input names so MVC binds every set
 */
window.GL = (function ($) {
    'use strict';

    var FLASH_KEY = 'gl.flash';

    var icons = {
        success: 'fa-circle-check',
        error: 'fa-circle-exclamation',
        warning: 'fa-triangle-exclamation',
        info: 'fa-circle-info',
        pr: 'fa-trophy'
    };

    function escapeHtml(text) {
        return $('<div>').text(text == null ? '' : String(text)).html();
    }

    function toastContainer() {
        var $c = $('#glToastContainer');
        if (!$c.length) {
            $c = $('<div id="glToastContainer" class="toast-container position-fixed bottom-0 end-0 p-3" aria-live="polite" aria-atomic="true"></div>');
            $('body').append($c);
        }
        return $c;
    }

    function toast(type, message) {
        type = icons[type] ? type : 'info';
        var $t = $(
            '<div class="toast gl-toast gl-toast-' + type + ' align-items-center border-0" role="' + (type === 'error' ? 'alert' : 'status') + '">' +
            '  <div class="d-flex">' +
            '    <div class="toast-body d-flex align-items-center gap-2">' +
            '      <i class="fa-solid ' + icons[type] + ' fa-lg"></i><span>' + escapeHtml(window.glKgText ? glKgText(message) : message) + '</span>' +
            '    </div>' +
            '    <button type="button" class="btn-close me-2 m-auto" data-bs-dismiss="toast" aria-label="Close"></button>' +
            '  </div>' +
            '</div>');
        toastContainer().append($t);
        // Errors and personal records stay up longer: one needs reading, the other deserves a moment
        var instance = new bootstrap.Toast($t[0], { delay: type === 'error' ? 6000 : type === 'pr' ? 8000 : 3500 });
        $t.on('hidden.bs.toast', function () { $t.remove(); });
        instance.show();
    }

    function flash(type, message) {
        try { sessionStorage.setItem(FLASH_KEY, JSON.stringify({ type: type, message: message })); } catch (e) { /* private mode */ }
    }

    function showPendingFlash() {
        try {
            var raw = sessionStorage.getItem(FLASH_KEY);
            if (raw) {
                sessionStorage.removeItem(FLASH_KEY);
                var f = JSON.parse(raw);
                toast(f.type, f.message);
            }
        } catch (e) { /* ignore */ }
    }

    function confirmDialog(options) {
        var o = $.extend({
            title: 'Are you sure?',
            message: '',
            confirmText: 'Confirm',
            cancelText: 'Cancel',
            danger: false
        }, options);

        return new Promise(function (resolve) {
            $('#glConfirmModal').remove();
            var $m = $(
                '<div class="modal fade" id="glConfirmModal" tabindex="-1" aria-hidden="true">' +
                '  <div class="modal-dialog modal-dialog-centered">' +
                '    <div class="modal-content border-0 shadow">' +
                '      <div class="modal-body p-4 text-center">' +
                '        <div class="gl-confirm-icon mb-3 ' + (o.danger ? 'text-danger' : 'text-primary') + '">' +
                '          <i class="fa-solid ' + (o.danger ? 'fa-trash-can' : 'fa-circle-question') + ' fa-2x"></i>' +
                '        </div>' +
                '        <h5 class="fw-bold mb-2">' + escapeHtml(o.title) + '</h5>' +
                '        <p class="text-muted mb-0">' + escapeHtml(o.message) + '</p>' +
                '      </div>' +
                '      <div class="modal-footer border-0 justify-content-center pt-0 pb-4">' +
                '        <button type="button" class="btn btn-light px-4" data-bs-dismiss="modal">' + escapeHtml(o.cancelText) + '</button>' +
                '        <button type="button" class="btn ' + (o.danger ? 'btn-danger' : 'btn-primary') + ' px-4 gl-confirm-ok">' + escapeHtml(o.confirmText) + '</button>' +
                '      </div>' +
                '    </div>' +
                '  </div>' +
                '</div>');

            var confirmed = false;
            $('body').append($m);
            var modal = new bootstrap.Modal($m[0]);
            $m.find('.gl-confirm-ok').on('click', function () { confirmed = true; modal.hide(); });
            $m.on('hidden.bs.modal', function () { $m.remove(); resolve(confirmed); });
            $m.on('shown.bs.modal', function () { $m.find('.gl-confirm-ok').trigger('focus'); });
            modal.show();
        });
    }

    function setBusy($button, busy) {
        $button.each(function () {
            var $b = $(this);
            if (busy) {
                $b.data('gl-html', $b.html());
                $b.prop('disabled', true)
                    .html('<span class="spinner-border spinner-border-sm me-2" role="status" aria-hidden="true"></span>' + escapeHtml($.trim($b.text()) || 'Saving'));
            } else {
                $b.prop('disabled', false);
                if ($b.data('gl-html')) $b.html($b.data('gl-html'));
            }
        });
    }

    function reindexSets($container) {
        $container.find('.set-entry').each(function (index) {
            $(this).find('[name]').each(function () {
                this.name = this.name.replace(/Sets\[\d+\]/, 'Sets[' + index + ']');
            });
        });
    }

    /*
     * options:
     *   confirm:   { title, message, confirmText, danger }  (or read from data-confirm-* attributes on the form)
     *   onSuccess: function(response, $form)  - replaces the default reload
     *   successMessage: override for the toast text
     */
    function submitForm($form, options) {
        options = options || {};

        var confirmOptions = options.confirm;
        if (!confirmOptions && $form.data('confirm')) {
            confirmOptions = {
                title: $form.data('confirm-title') || 'Are you sure?',
                message: $form.data('confirm'),
                confirmText: $form.data('confirm-button') || 'Confirm',
                danger: $form.data('confirm-danger') !== false
            };
        }

        // Browser-side validation for required/min fields before anything else
        if ($form[0].checkValidity && !$form[0].checkValidity()) {
            $form.addClass('was-validated');
            toast('warning', 'Please fill in the highlighted fields.');
            return;
        }

        var go = confirmOptions ? confirmDialog(confirmOptions) : Promise.resolve(true);

        go.then(function (ok) {
            if (!ok) return;

            $form.find('.sets-container, #sets-container').each(function () { reindexSets($(this)); });

            // The form's own submit buttons: ones inside it that don't belong to another form,
            // plus ones elsewhere (e.g. a modal footer) linked to it with form="id"
            var formId = $form.attr('id');
            var $button = $form.find('button[type="submit"]').filter(function () {
                var owner = this.getAttribute('form');
                return !owner || owner === formId;
            });
            if (formId) {
                $button = $button.add($('button[type="submit"][form="' + formId + '"]'));
            }
            setBusy($button, true);

            $.ajax({
                url: $form.attr('action'),
                type: 'POST',
                // Weights typed in lb go to the server in kg (prefs.js)
                data: window.glSerializeWithUnits ? glSerializeWithUnits($form) : $form.serialize(),
                // Never leave the button spinning forever if the server doesn't answer
                timeout: 30000
            }).done(function (response) {
                if (response && response.success) {
                    var message = options.successMessage || response.responseText || 'Saved';
                    // The server can ask for another toast style, e.g. 'pr' for a new personal record
                    var type = response.toastType && icons[response.toastType] ? response.toastType : 'success';
                    if (options.onSuccess) {
                        setBusy($button, false);
                        options.onSuccess(response, $form);
                        toast(type, message);
                    } else if (response.redirectUrl) {
                        flash(type, message);
                        window.location.href = response.redirectUrl;
                    } else {
                        flash(type, message);
                        window.location.reload();
                    }
                } else {
                    setBusy($button, false);
                    toast('error', (response && response.responseText) || 'Something went wrong. Please try again.');
                }
            }).fail(function (xhr, status) {
                setBusy($button, false);
                toast('error', status === 'timeout'
                    ? 'The server took too long to respond. Please try again.'
                    : 'Something went wrong. Please check your connection and try again.');
            });
        });
    }

    $(showPendingFlash);

    // "Go back" links (data-gl-history-back). The page's CSP blocks javascript: URLs, so this replaces
    // href="javascript:history.back()". Without history the link's own href (the dashboard) is used.
    $(document).on('click', '[data-gl-history-back]', function (e) {
        if (window.history.length > 1) {
            e.preventDefault();
            window.history.back();
        }
    });

    return {
        toast: toast,
        flash: flash,
        confirm: confirmDialog,
        submitForm: submitForm,
        reindexSets: reindexSets,
        escapeHtml: escapeHtml
    };
})(jQuery);
