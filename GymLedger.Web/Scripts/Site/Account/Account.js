/*
 * Login and registration forms.
 */
$(function () {
    $('#registerForm').on('submit', function (e) {
        e.preventDefault();
        GL.submitForm($(this), {
            onSuccess: function () {
                // Registered: send them to the login page with a success message
                GL.flash('success', 'Account created. You can now log in.');
                window.location.href = $('#registerForm').data('login-url') || '/Account/Login';
            }
        });
    });

    $('#loginForm').on('submit', function (e) {
        e.preventDefault();
        // On success the server returns redirectUrl; GL navigates straight there
        GL.submitForm($(this), { successMessage: 'Welcome back!' });
    });
});
