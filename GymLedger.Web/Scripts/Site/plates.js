/*
 * Plate calculator (Views/Shared/_PlateCalculator.cshtml).
 * Any element with data-open-plates opens it. data-plates-from="<selector>" pre-fills the total from the
 * last non-empty input matching the selector (e.g. the weight of the last set in a session form),
 * otherwise data-plates-weight="<number in the chosen unit>".
 * Works in the chosen unit (prefs.js). The bar and the plates you own are remembered in this browser.
 */
var GL_PLATES = {
    kg: {
        bars: [20, 15, 10, 0],
        plates: [25, 20, 15, 10, 5, 2.5, 1.25],
        // Competition colours, so the picture matches the plates in most gyms
        colours: { 25: 'red', 20: 'blue', 15: 'yellow', 10: 'green', 5: 'white', 2.5: 'black', 1.25: 'silver' }
    },
    lb: {
        bars: [45, 35, 15, 0],
        plates: [45, 35, 25, 10, 5, 2.5],
        colours: {}
    }
};

function glPlatesKey(name) {
    return 'gl.plates.' + glUnit() + '.' + name;
}

function glPlatesLoad(name, fallback) {
    try {
        var raw = localStorage.getItem(glPlatesKey(name));
        return raw == null ? fallback : JSON.parse(raw);
    } catch (e) { return fallback; }
}

function glPlatesSave(name, value) {
    try { localStorage.setItem(glPlatesKey(name), JSON.stringify(value)); } catch (e) { /* private mode */ }
}

/*
 * Plates for one side, heaviest first. Works in hundredths so 2.5 and 1.25 add up exactly.
 * Greedy is exact for these plate sets (each plate is a sum of lighter ones or close to it), and
 * whatever can't be loaded is returned as "left" so the result can say how close it got.
 */
function glPlatesPerSide(total, bar, plates) {
    var perSide = Math.round((total - bar) * 100 / 2);
    var sorted = plates.slice().sort(function (a, b) { return b - a; });
    var out = [];
    $.each(sorted, function (i, p) {
        var step = Math.round(p * 100);
        while (step > 0 && perSide >= step) {
            out.push(p);
            perSide -= step;
        }
    });
    return { plates: out, left: perSide * 2 / 100 };
}

function glPlatesRender() {
    var $modal = $('#plateCalculatorModal');
    if (!$modal.length) return;
    var unit = glUnit(), cfg = GL_PLATES[unit];
    var total = parseFloat($('#plateTarget').val());
    var bar = parseFloat($('#plateBar').val()) || 0;
    var owned = $('#plateChoices .plate-choice.active').map(function () { return parseFloat($(this).data('plate')); }).get();
    var $result = $('#plateResult');

    if (isNaN(total) || total <= 0) {
        $result.html('<div class="text-muted small">Enter the total weight, bar included.</div>');
        return;
    }
    if (total < bar) {
        $result.html('<div class="text-muted small">That\'s less than the bar (' + GL.escapeHtml(glUnitText(bar)) + ').</div>');
        return;
    }
    if (total === bar) {
        $result.html('<div class="fw-semibold">Just the bar.</div>');
        return;
    }
    if (!owned.length) {
        $result.html('<div class="text-muted small">Pick at least one plate size.</div>');
        return;
    }

    var r = glPlatesPerSide(total, bar, owned);
    var loaded = total - r.left;
    var biggest = Math.max.apply(null, cfg.plates);

    var picture = r.plates.map(function (p) {
        var colour = cfg.colours[p] || 'iron';
        // Height scales with plate size, like the real thing
        var h = Math.max(38, Math.round(Math.sqrt(p / biggest) * 100));
        return '<span class="plate plate-' + colour + '" style="height:' + h + '%" title="' + GL.escapeHtml(glUnitText(p)) + '">' + glNumber(p) + '</span>';
    }).join('');

    // "20 + 10 + 2 × 2.5": group repeats so the list stays short
    var groups = [];
    $.each(r.plates, function (i, p) {
        var last = groups[groups.length - 1];
        if (last && last.p === p) last.n++; else groups.push({ p: p, n: 1 });
    });
    var list = groups.map(function (g) { return (g.n > 1 ? g.n + ' × ' : '') + glNumber(g.p); }).join(' + ');

    var html =
        '<div class="plate-bar" aria-hidden="true"><span class="plate-sleeve"></span>' + picture + '<span class="plate-collar"></span><span class="plate-shaft"></span></div>' +
        '<div class="mt-3"><span class="text-muted small">Each side</span><div class="plate-list">' +
        (r.plates.length ? GL.escapeHtml(list) + ' <span class="text-muted fw-normal">' + unit + '</span>' : 'No plates') + '</div></div>';

    if (r.left > 0) {
        html += '<div class="plate-warning mt-2"><i class="fa-solid fa-triangle-exclamation me-1"></i>' +
            'Closest with these plates is ' + GL.escapeHtml(glUnitText(loaded)) + ', ' + GL.escapeHtml(glUnitText(r.left)) + ' short.</div>';
    }
    $result.html(html);
}

function glPlatesSetup() {
    var unit = glUnit(), cfg = GL_PLATES[unit];

    var savedBar = glPlatesLoad('bar', cfg.bars[0]);
    $('#plateBar').html(cfg.bars.map(function (b) {
        var label = b === 0 ? 'No bar' : glNumber(b) + ' ' + unit;
        return '<option value="' + b + '"' + (b === savedBar ? ' selected' : '') + '>' + label + '</option>';
    }).join(''));

    var owned = glPlatesLoad('owned', cfg.plates);
    $('#plateChoices').html(cfg.plates.map(function (p) {
        var on = $.inArray(p, owned) !== -1;
        return '<button type="button" class="btn btn-sm plate-choice' + (on ? ' active' : '') + '" data-plate="' + p + '" aria-pressed="' + on + '">' + glNumber(p) + '</button>';
    }).join(''));
}

$(document).on('click', '[data-open-plates]', function (e) {
    e.preventDefault();
    var $modal = $('#plateCalculatorModal');
    if (!$modal.length) return;

    var weight = $(this).data('plates-weight');
    var from = $(this).data('plates-from');
    if (from) {
        var $inputs = $(from).filter(function () { return this.value !== '' && parseFloat(this.value) > 0; });
        if ($inputs.length) weight = $inputs.last().val();
    }

    glPlatesSetup();
    if (weight != null && weight !== '') $('#plateTarget').val(weight);
    glPlatesRender();
    bootstrap.Modal.getOrCreateInstance($modal[0]).show();
});

$(document).on('input change', '#plateTarget, #plateBar', function () {
    if (this.id === 'plateBar') glPlatesSave('bar', parseFloat(this.value) || 0);
    glPlatesRender();
});

$(document).on('click', '#plateChoices .plate-choice', function () {
    $(this).toggleClass('active').attr('aria-pressed', $(this).hasClass('active'));
    glPlatesSave('owned', $('#plateChoices .plate-choice.active').map(function () { return parseFloat($(this).data('plate')); }).get());
    glPlatesRender();
});

$(document).on('shown.bs.modal', '#plateCalculatorModal', function () {
    $('#plateTarget').trigger('focus').trigger('select');
});
