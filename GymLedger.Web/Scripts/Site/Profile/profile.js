/*
 * Profile page: opens the account details, change password and delete account dialogs.
 * Their forms are submitted by the shared handlers in site.js (with confirm + toasts).
 */
$(function () {
    var dialogs = {
        '#getAccountDetails': ['#AccountDetailsPartial', 'Could not load your account details.'],
        '#ChangeAccountPassword': ['#ChangePasswordPartial', 'Could not load the change password form.'],
        '#DeleteAccount': ['#DeleteAccountPartial', 'Could not load the delete account form.']
    };

    $.each(dialogs, function (trigger, config) {
        $(trigger).on('click', function (e) {
            e.preventDefault();
            glLoadModal($(config[0]).data('url'), null, 'modalModal', config[1]);
        });
    });
});
