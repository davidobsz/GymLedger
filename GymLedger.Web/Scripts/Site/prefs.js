/*
 * GymLedger display preferences, saved in this browser (localStorage):
 *  - Weight unit (kg or lb). Everything is still stored in kg on the server; this file converts
 *    for display, and GL.submitForm converts weight fields back to kg before they are sent.
 *  - Colour theme (auto, light or dark), using Bootstrap's data-bs-theme. An inline script in
 *    _Layout.cshtml applies the saved theme before the page paints, so there is no white flash.
 *
 * Markup hooks (run on page load and whenever a modal opens):
 *  - data-unit                  text becomes "kg" or "lb"
 *  - data-kg="82.5"             text becomes the weight in the chosen unit, e.g. "181.9 lb"
 *  - data-kg-text               "N kg" inside the server's text is rewritten, e.g. "Bench 100 kg × 5"
 *  - data-weight-input          an input holding kg: its value, min and max are shown in the chosen unit,
 *                               and it is converted back to kg on submit (data-weight-int rounds to whole kg)
 *
 * Must load before site.js, so its modal handler converts inputs before site.js reads them.
 */
var GL_LB_PER_KG = 2.20462262;
var GL_UNIT_KEY = 'gl.unit';
var GL_THEME_KEY = 'gl.theme';

function glUnit() {
    try { return localStorage.getItem(GL_UNIT_KEY) === 'lb' ? 'lb' : 'kg'; } catch (e) { return 'kg'; }
}

function glIsLb() {
    return glUnit() === 'lb';
}

// kg -> number in the chosen unit
function glToUnit(kg) {
    var n = Number(kg) || 0;
    return glIsLb() ? n * GL_LB_PER_KG : n;
}

// number in the chosen unit -> kg
function glFromUnit(value) {
    var n = Number(value) || 0;
    return glIsLb() ? n / GL_LB_PER_KG : n;
}

// A kg value, formatted in the chosen unit: "100 kg" or "220.5 lb"
function glWeight(kg) {
    return glNumber(glToUnit(kg)) + ' ' + glUnit();
}

// A value that is already in the chosen unit (e.g. typed into a form), with the unit
function glUnitText(value) {
    return glNumber(value) + ' ' + glUnit();
}

// Total volume in the chosen unit, shortened when large: "12.3 t" or "27.1k lb"
function glVolumeText(kg) {
    if (glIsLb()) {
        var lb = glToUnit(kg);
        return lb >= 10000 ? glNumber(lb / 1000) + 'k lb' : glNumber(lb) + ' lb';
    }
    return kg >= 10000 ? glNumber(kg / 1000) + ' t' : glNumber(kg) + ' kg';
}

// Rewrites "100 kg" (and "1,250.5 kg") inside text from the server. "ml/kg/min" has no number before it, so it stays.
function glKgText(text) {
    if (text == null || !glIsLb()) return text;
    return String(text).replace(/(\d[\d,]*(?:\.\d+)?)\s?kg\b/g, function (all, number) {
        return glWeight(parseFloat(number.replace(/,/g, '')));
    });
}

function glRoundUnit(n) {
    return Math.round(n * 10) / 10;
}

function glApplyUnits(root) {
    var $root = $(root || document);
    var unit = glUnit();

    $root.find('[data-unit]').text(unit);
    $root.find('[data-kg]').each(function () {
        var kg = parseFloat(this.getAttribute('data-kg'));
        if (!isNaN(kg)) $(this).text(glWeight(kg));
    });
    if (unit === 'kg') return;

    $root.find('[data-kg-text]').each(function () {
        if (this.getAttribute('data-unit-done')) return;
        this.setAttribute('data-unit-done', '1');
        $(this).text(glKgText($(this).text()));
    });

    $root.find('input[data-weight-input]').each(function () {
        if (this.getAttribute('data-unit-done')) return;
        this.setAttribute('data-unit-done', '1');
        if (this.value !== '' && !isNaN(parseFloat(this.value))) {
            // Remember the stored kg, so saving without changing the field sends it back exactly (no rounding drift)
            this.setAttribute('data-kg-original', this.value);
            this.value = glRoundUnit(glToUnit(parseFloat(this.value)));
            this.setAttribute('data-unit-shown', this.value);
        }
        if (this.placeholder && !isNaN(parseFloat(this.placeholder))) this.placeholder = Math.round(glToUnit(parseFloat(this.placeholder)));
        // Limits like 20 to 400 kg bodyweight become 44 to 882 lb; whole-number steps would block 135.5 lb
        if (parseFloat(this.min) > 1) this.min = Math.floor(glToUnit(parseFloat(this.min)));
        if (this.max) this.max = Math.ceil(glToUnit(parseFloat(this.max)));
        if (!this.hasAttribute('data-weight-int')) this.step = 'any';
        var label = this.getAttribute('aria-label');
        if (label) this.setAttribute('aria-label', label.replace(/\bkg\b/g, 'lb'));
    });
}

// Inputs copied from a template (new set rows) start out in the chosen unit already
function glMarkUnitsDone(root) {
    $(root).find('input[data-weight-input]').attr('data-unit-done', '1');
}

// The form's fields as a query string, with weight fields converted back to kg
function glSerializeWithUnits($form) {
    if (!glIsLb() || !$form.find('[data-weight-input]').length) return $form.serialize();

    var weightFields = {};
    $form.find('[data-weight-input]').each(function () {
        if (this.name) weightFields[this.name] = this;
    });
    var fields = $form.serializeArray();
    $.each(fields, function (i, field) {
        var input = weightFields[field.name];
        if (!input || field.value === '' || isNaN(parseFloat(field.value))) return;
        if (input.hasAttribute('data-kg-original') && field.value === input.getAttribute('data-unit-shown')) {
            field.value = input.getAttribute('data-kg-original');
            return;
        }
        var kg = glFromUnit(parseFloat(field.value));
        field.value = input.hasAttribute('data-weight-int') ? String(Math.round(kg)) : String(Math.round(kg * 100) / 100);
    });
    return $.param(fields);
}

function glSetUnit(unit) {
    try { localStorage.setItem(GL_UNIT_KEY, unit === 'lb' ? 'lb' : 'kg'); } catch (e) { /* private mode */ }
}

// ---------------------------------------------------------------------------
// Theme
// ---------------------------------------------------------------------------
function glThemeSetting() {
    try {
        var t = localStorage.getItem(GL_THEME_KEY);
        return t === 'light' || t === 'dark' ? t : 'auto';
    } catch (e) { return 'auto'; }
}

function glEffectiveTheme() {
    var t = glThemeSetting();
    if (t !== 'auto') return t;
    return window.matchMedia && window.matchMedia('(prefers-color-scheme: dark)').matches ? 'dark' : 'light';
}

function glApplyTheme() {
    var theme = glEffectiveTheme();
    document.documentElement.setAttribute('data-bs-theme', theme);
    $('meta[name="theme-color"]').attr('content', theme === 'dark' ? '#0f1520' : '#2563eb');
    glChartTheme(theme);
    $(document).trigger('gl:themechange', [theme]);
}

// Chart.js text and grid colours for the theme (charts drawn after this pick them up)
function glChartTheme(theme) {
    if (!window.Chart || !Chart.defaults) return;
    var dark = theme === 'dark';
    Chart.defaults.color = dark ? '#98a2b3' : '#667085';
    Chart.defaults.borderColor = dark ? '#2a3445' : '#eaecf0';
}

function glSetTheme(theme) {
    try {
        if (theme === 'light' || theme === 'dark') localStorage.setItem(GL_THEME_KEY, theme);
        else localStorage.removeItem(GL_THEME_KEY);
    } catch (e) { /* private mode */ }
    glApplyTheme();
    // Charts keep the colours they were drawn with, so redraw them by reloading
    if (window.Chart && $('canvas').length) window.location.reload();
}

function glSyncPrefButtons() {
    var theme = glThemeSetting(), unit = glUnit();
    $('[data-set-theme]').each(function () {
        var on = $(this).data('set-theme') === theme;
        $(this).toggleClass('active', on).attr('aria-pressed', on ? 'true' : 'false');
    });
    $('[data-set-unit]').each(function () {
        var on = $(this).data('set-unit') === unit;
        $(this).toggleClass('active', on).attr('aria-pressed', on ? 'true' : 'false');
    });
}

$(document).on('click', '[data-set-theme]', function (e) {
    e.preventDefault();
    e.stopPropagation(); // keep the menu open
    glSetTheme($(this).data('set-theme'));
    glSyncPrefButtons();
});

$(document).on('click', '[data-set-unit]', function (e) {
    e.preventDefault();
    var unit = $(this).data('set-unit');
    if (unit === glUnit()) return;
    glSetUnit(unit);
    // Every weight on the page was drawn in the old unit; a reload redraws them all
    window.location.reload();
});

// Follow the system setting live when the theme is on auto
if (window.matchMedia) {
    var glDarkQuery = window.matchMedia('(prefers-color-scheme: dark)');
    var glOnSchemeChange = function () { if (glThemeSetting() === 'auto') glApplyTheme(); };
    if (glDarkQuery.addEventListener) glDarkQuery.addEventListener('change', glOnSchemeChange);
    else if (glDarkQuery.addListener) glDarkQuery.addListener(glOnSchemeChange);
}

// Modals loaded from the server: convert before site.js reads the inputs (this handler is registered first)
$(document).on('show.bs.modal', '.modal', function () { glApplyUnits(this); });

$(function () {
    glChartTheme(glEffectiveTheme());
    glSyncPrefButtons();
    glApplyUnits(document);
});

// Logged-out pages have one button that flips between light and dark
$(document).on('click', '[data-toggle-theme]', function () {
    glSetTheme(glEffectiveTheme() === 'dark' ? 'light' : 'dark');
});
