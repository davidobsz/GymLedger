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

    // Sign out of every browser and app, this one too
    $('#signOutEverywhereForm').on('submit', function (e) {
        e.preventDefault();
        GL.submitForm($(this), {
            confirm: {
                title: 'Sign out of all devices?',
                message: 'Every browser and app signed in to your account will be signed out, including this one. You\'ll need your password to log back in.',
                confirmText: 'Sign out everywhere',
                danger: true
            }
        });
    });
});
