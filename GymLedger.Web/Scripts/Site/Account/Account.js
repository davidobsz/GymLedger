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

    // Show / hide password
    $(document).on('click', '.toggle-password', function () {
        var $input = $($(this).data('target'));
        var show = $input.attr('type') === 'password';
        $input.attr('type', show ? 'text' : 'password');
        $(this).attr('aria-label', show ? 'Hide password' : 'Show password')
            .find('i').toggleClass('fa-eye', !show).toggleClass('fa-eye-slash', show);
    });

    // Live password rules on the register page (same rules the server checks)
    var rules = {
        length: function (v) { return v.length >= 8; },
        number: function (v) { return /\d/.test(v); },
        special: function (v) { return /[\W_]/.test(v); }
    };
    $('#registerForm #Password').on('input', function () {
        var value = this.value;
        $('#passwordRules li').each(function () {
            var ok = rules[$(this).data('rule')](value);
            $(this).toggleClass('ok', ok)
                .find('i').attr('class', ok ? 'fa-solid fa-circle-check' : 'fa-regular fa-circle');
        });
    });
});
