/*
 * Cardio: the Cardio page (stats, charts, best times, VO2 max, activity list), the add / edit
 * forms, route maps and the dashboard card. The live GPS tracker is in cardio-track.js.
 * Uses helpers from site.js (glLoadModal, glFormatDate) and fasting.js (glPad, glFastTime, glFastWireTimes).
 */

var GL_CARDIO_TYPES = {
    Run: { label: 'Run', noun: 'run', icon: 'fa-person-running', pace: 'km' },
    Walk: { label: 'Walk', noun: 'walk', icon: 'fa-person-walking', pace: 'km' },
    Cycle: { label: 'Ride', noun: 'ride', icon: 'fa-person-biking', pace: 'speed' },
    Swim: { label: 'Swim', noun: 'swim', icon: 'fa-person-swimming', pace: '100m' },
    Row: { label: 'Row', noun: 'row', icon: 'fa-water', pace: '500m' },
    Hike: { label: 'Hike', noun: 'hike', icon: 'fa-person-hiking', pace: 'km' },
    Elliptical: { label: 'Elliptical', noun: 'elliptical session', icon: 'fa-stairs', pace: null },
    Other: { label: 'Other', noun: 'workout', icon: 'fa-heart-pulse', pace: 'km' }
};

// Types that have steps (CardioStats.HasSteps)
var GL_CARDIO_STEP_TYPES = ['Run', 'Walk', 'Hike'];

// 12345 -> "12,345"
function glCardioSteps(n) {
    return n == null ? '' : Math.round(n).toLocaleString();
}

function glCardioType(type) {
    return GL_CARDIO_TYPES[type] || GL_CARDIO_TYPES.Other;
}

// 3723 -> "1:02:03", 1694 -> "28:14"
function glCardioClock(seconds) {
    var total = Math.max(0, Math.round(seconds || 0));
    var h = Math.floor(total / 3600), m = Math.floor((total % 3600) / 60), s = total % 60;
    return h > 0 ? h + ':' + glPad(m) + ':' + glPad(s) : m + ':' + glPad(s);
}

// "5.23 km", "800 m"
function glCardioKm(km) {
    if (km == null) return '';
    if (km < 1) return Math.round(km * 1000) + ' m';
    return Number(km).toLocaleString(undefined, { minimumFractionDigits: km >= 100 ? 0 : 2, maximumFractionDigits: km >= 100 ? 0 : 2 }) + ' km';
}

// Pace (or speed for rides) as { value, unit }: { '5:26', '/km' }, { '24.3', 'km/h' }
function glCardioPaceParts(type, seconds, km) {
    var mode = glCardioType(type).pace;
    if (!mode || !km || km <= 0 || !seconds) return null;
    if (mode === 'speed') return { value: (km / (seconds / 3600)).toFixed(1), unit: 'km/h' };
    if (mode === '100m') return { value: glCardioClock(seconds / (km * 10)), unit: '/100 m' };
    if (mode === '500m') return { value: glCardioClock(seconds / (km * 2)), unit: '/500 m' };
    return { value: glCardioClock(seconds / km), unit: '/km' };
}

function glCardioPace(type, seconds, km) {
    var p = glCardioPaceParts(type, seconds, km);
    return p ? p.value + ' ' + p.unit : '';
}

// "Morning run", unless it has a name
function glCardioTitle(a) {
    if (a.Name) return a.Name;
    var h = new Date(Date.parse(a.StartUtc)).getHours();
    var part = h < 5 ? 'Night' : h < 12 ? 'Morning' : h < 14 ? 'Lunchtime' : h < 18 ? 'Afternoon' : h < 22 ? 'Evening' : 'Night';
    var noun = glCardioType(a.Type).noun;
    return part + ' ' + noun;
}

function glCardioIcon(type, extra) {
    return '<i class="fa-solid ' + glCardioType(type).icon + (extra ? ' ' + extra : '') + '"></i>';
}

// Monday 00:00 local time of the week containing ms
function glCardioWeekStart(ms) {
    var d = new Date(ms);
    var offset = (d.getDay() + 6) % 7;
    return new Date(d.getFullYear(), d.getMonth(), d.getDate() - offset).getTime();
}

function glCardioShortDate(ms) {
    var d = new Date(ms);
    return d.getDate() + ' ' + GL_MONTHS[d.getMonth()];
}

// ---------------------------------------------------------------------------
// Routes: [[[lat, lng, seconds], ...], ...] (a new segment after each pause)
// ---------------------------------------------------------------------------
function glCardioParseRoute(json) {
    try {
        var route = typeof json === 'string' ? JSON.parse(json) : json;
        return $.isArray(route) ? route.filter(function (s) { return $.isArray(s) && s.length; }) : [];
    } catch (e) {
        return [];
    }
}

function glCardioMeters(a, b) {
    var R = 6371008.8, rad = Math.PI / 180;
    var dLat = (b[0] - a[0]) * rad, dLng = (b[1] - a[1]) * rad;
    var h = Math.sin(dLat / 2) * Math.sin(dLat / 2) + Math.cos(a[0] * rad) * Math.cos(b[0] * rad) * Math.sin(dLng / 2) * Math.sin(dLng / 2);
    return 2 * R * Math.asin(Math.min(1, Math.sqrt(h)));
}

// Time at every whole km (5 km for rides): [{ km, seconds, split }]
function glCardioSplits(route, type) {
    var step = type === 'Cycle' ? 5000 : 1000;
    var splits = [];
    var dist = 0, next = step, lastSplitT = 0;
    $.each(route, function (si, seg) {
        for (var i = 1; i < seg.length; i++) {
            var d = glCardioMeters(seg[i - 1], seg[i]);
            if (d <= 0) continue;
            while (dist + d >= next) {
                var f = (next - dist) / d;
                var t = seg[i - 1][2] + (seg[i][2] - seg[i - 1][2]) * f;
                splits.push({ km: next / 1000, seconds: t, split: t - lastSplitT, meters: step });
                lastSplitT = t;
                next += step;
            }
            dist += d;
        }
    });
    // The bit left over at the end
    var last = route.length ? route[route.length - 1] : null;
    var endT = last && last.length ? last[last.length - 1][2] : 0;
    var rest = dist - (next - step);
    if (rest >= 50 && endT > lastSplitT) splits.push({ km: dist / 1000, seconds: endT, split: endT - lastSplitT, meters: rest, partial: true });
    return splits;
}

// Draws a route on a Leaflet map: one line per segment, green start and red finish
function glCardioDrawRoute(map, route) {
    var all = [];
    var layers = [];
    $.each(route, function (i, seg) {
        var latlngs = seg.map(function (p) { return [p[0], p[1]]; });
        all = all.concat(latlngs);
        layers.push(L.polyline(latlngs, { color: '#2563eb', weight: 4, opacity: 0.9 }).addTo(map));
    });
    if (!all.length) return null;
    layers.push(L.circleMarker(all[0], { radius: 7, color: '#fff', weight: 2, fillColor: '#16a34a', fillOpacity: 1 }).addTo(map).bindTooltip('Start'));
    layers.push(L.circleMarker(all[all.length - 1], { radius: 7, color: '#fff', weight: 2, fillColor: '#dc2626', fillOpacity: 1 }).addTo(map).bindTooltip('Finish'));
    var bounds = L.latLngBounds(all);
    map.fitBounds(bounds, { padding: [24, 24] });
    return bounds;
}

function glCardioTileLayer() {
    // OpenStreetMap's own tiles: free for light use, attribution required (tile.openstreetmap.org usage policy)
    return L.tileLayer('https://tile.openstreetmap.org/{z}/{x}/{y}.png', {
        maxZoom: 19,
        attribution: '&copy; <a href="https://www.openstreetmap.org/copyright">OpenStreetMap</a> contributors'
    });
}

// ---------------------------------------------------------------------------
// Add / edit forms
// ---------------------------------------------------------------------------
function glCardioSetupForm($form) {
    glFastWireTimes($form);

    // A new activity starts "now" (rounded to the minute) until you change it
    var $start = $form.find('input[data-default-now]');
    if ($start.length && !$start.val()) {
        var now = new Date(glFastNow());
        now.setSeconds(0, 0);
        $start.val(glFastLocalInput(now.getTime())).trigger('change');
    }

    function type() {
        return $form.find('input[name="Type"]:checked').val() || 'Run';
    }

    function seconds() {
        var h = parseInt($form.find('[name="DurationHours"]').val(), 10) || 0;
        var m = parseInt($form.find('[name="DurationMinutes"]').val(), 10) || 0;
        var s = parseInt($form.find('[name="DurationSeconds"]').val(), 10) || 0;
        return h * 3600 + m * 60 + s;
    }

    function update() {
        var t = type();
        var hasDistance = t !== 'Elliptical';
        $form.find('[data-cardio-distance]').toggleClass('d-none', !hasDistance);
        if (!hasDistance) $form.find('[name="DistanceKm"]').val('');
        // Steps only make sense on foot; disabled inputs aren't sent
        var onFoot = GL_CARDIO_STEP_TYPES.indexOf(t) >= 0;
        $form.find('[data-cardio-steps]').toggleClass('d-none', !onFoot).find('input').prop('disabled', !onFoot);

        var km = parseFloat($form.find('[name="DistanceKm"]').val());
        var secs = seconds();
        var $preview = $form.find('[data-cardio-preview]');
        if (!secs) {
            $preview.html('');
            return;
        }
        var parts = ['<strong>' + GL.escapeHtml(glCardioClock(secs)) + '</strong>'];
        if (hasDistance && km > 0) {
            parts.unshift('<strong>' + GL.escapeHtml(glCardioKm(km)) + '</strong> in');
            var pace = glCardioPace(t, secs, km);
            if (pace) parts.push('at <strong>' + GL.escapeHtml(pace) + '</strong>');
        }
        $preview.html(glCardioIcon(t, 'me-2') + '<span>' + parts.join(' ') + '</span>');
    }

    $form.on('input change', 'input', update);
    $form.closest('.modal').find('[data-bs-toggle="collapse"]').on('click', function () { $(this).addClass('d-none'); });
    update();
}

function glOpenCardio(uniqueId) {
    var url = $('#cardioPage').data('details-url');
    if (!url) return;
    glLoadModal(url, { uniqueId: uniqueId }, 'cardioDetailModal', 'Could not load this activity.', null, function ($modal) {
        glCardioSetupForm($modal.find('#editCardioForm'));

        var type = $modal.data('type');
        $modal.find('#cardioDetailIcon').html(glCardioIcon(type));
        $modal.find('#cardioDetailModalLabel').text(glCardioTitle({ Name: $modal.data('name'), StartUtc: $modal.data('start-utc'), Type: type }));
        $modal.find('#cardioDetailSummary').text(glFastTime(Date.parse($modal.data('start-utc'))));

        var $map = $modal.find('#cardioDetailMap');
        if (!$map.length) return;
        var route = glCardioParseRoute($map.attr('data-route'));

        // Splits
        var splits = glCardioSplits(route, type);
        if (splits.length > 1 || (splits.length === 1 && !splits[0].partial)) {
            var fastest = Math.min.apply(null, splits.filter(function (s) { return !s.partial; }).map(function (s) { return s.split / s.meters; }));
            var rows = splits.map(function (s) {
                var perKm = s.split / (s.meters / 1000);
                var isFast = !s.partial && Math.abs(s.split / s.meters - fastest) < 1e-9;
                var pace = type === 'Cycle' ? ((s.meters / 1000) / (s.split / 3600)).toFixed(1) + ' km/h' : glCardioClock(perKm) + ' /km';
                return '<tr' + (isFast ? ' class="is-fastest"' : '') + '><td>' + (s.partial ? glCardioKm(s.km) : (s.km + ' km')) + '</td>' +
                    '<td class="text-end">' + glCardioClock(s.split) + '</td>' +
                    '<td class="text-end">' + pace + (isFast ? ' <i class="fa-solid fa-bolt text-warning" title="Fastest"></i>' : '') + '</td>' +
                    '<td class="text-end text-muted">' + glCardioClock(s.seconds) + '</td></tr>';
            }).join('');
            $modal.find('#cardioSplits').html('<thead><tr><th>Distance</th><th class="text-end">Split</th><th class="text-end">' + (type === 'Cycle' ? 'Speed' : 'Pace') + '</th><th class="text-end">Total</th></tr></thead><tbody>' + rows + '</tbody>');
            $modal.find('#cardioSplitsWrap').removeClass('d-none');
        }

        // Leaflet needs the modal to be visible to size the map
        $modal.one('shown.bs.modal', function () {
            if (!window.L) {
                $map.html('<div class="cardio-map-placeholder"><i class="fa-solid fa-map"></i><span>The map couldn\'t load. Check your connection.</span></div>');
                return;
            }
            var map = L.map($map[0], { scrollWheelZoom: false });
            glCardioTileLayer().addTo(map);
            if (!glCardioDrawRoute(map, route)) map.setView([0, 0], 2);
        });
    });
}

$(document).on('click', '#addCardio', function (e) {
    e.preventDefault();
    var url = $('#cardioPage').data('add-url') || $(this).data('url');
    glLoadModal(url, null, 'addCardioModal', 'Could not load the activity form.', null, function ($modal) {
        glCardioSetupForm($modal.find('#addCardioForm'));
    });
});

// ---------------------------------------------------------------------------
// Cardio page
// ---------------------------------------------------------------------------
var glCardio = {
    data: null,
    filter: 'All',
    mode: 'weekly',
    effort: 5000,
    shown: 10,
    chart: null
};

function glCardioFiltered() {
    var acts = (glCardio.data && glCardio.data.Activities) || [];
    return glCardio.filter === 'All' ? acts : acts.filter(function (a) { return a.Type === glCardio.filter; });
}

// The best efforts group for the current filter ("All" shows runs, or whatever there is)
function glCardioBestGroup() {
    var groups = (glCardio.data && glCardio.data.BestEfforts) || [];
    var type = glCardio.filter === 'All' ? 'Run' : glCardio.filter;
    var group = groups.filter(function (g) { return g.Type === type; })[0];
    if (!group && glCardio.filter === 'All') group = groups[0];
    return group || null;
}

function glCardioRenderFilter() {
    var acts = glCardio.data.Activities;
    var counts = {};
    $.each(acts, function (i, a) { counts[a.Type] = (counts[a.Type] || 0) + 1; });
    var types = Object.keys(GL_CARDIO_TYPES).filter(function (t) { return counts[t]; });

    var html = '<button type="button" class="btn btn-sm' + (glCardio.filter === 'All' ? ' active' : '') + '" data-cardio-filter="All">All <span class="gl-pill">' + acts.length + '</span></button>';
    if (types.length > 1 || (types.length === 1 && glCardio.filter !== 'All')) {
        html += types.map(function (t) {
            return '<button type="button" class="btn btn-sm' + (glCardio.filter === t ? ' active' : '') + '" data-cardio-filter="' + t + '">' +
                glCardioIcon(t, 'me-1') + GL.escapeHtml(glCardioType(t).label) + ' <span class="gl-pill">' + counts[t] + '</span></button>';
        }).join('');
    }
    $('#cardioTypeFilter').html(html).toggleClass('d-none', types.length <= 1 && glCardio.filter === 'All');
}

function glCardioRenderStats() {
    var acts = glCardioFiltered();
    var now = glFastNow();
    var weekStart = glCardioWeekStart(now);
    var monthStart = now - 30 * 86400000;

    function sum(list) {
        var r = { km: 0, secs: 0, count: list.length, kmSecs: 0, kmOnly: 0 };
        $.each(list, function (i, a) {
            r.secs += a.DurationSeconds;
            if (a.DistanceKm) { r.km += a.DistanceKm; r.kmSecs += a.DurationSeconds; }
        });
        return r;
    }

    var week = sum(acts.filter(function (a) { return Date.parse(a.StartUtc) >= weekStart; }));
    var month = sum(acts.filter(function (a) { return Date.parse(a.StartUtc) >= monthStart; }));

    function headline(s) {
        if (s.km > 0) return glCardioKm(s.km);
        if (s.secs > 0) return glCardioClock(s.secs);
        return '0 km';
    }
    function sub(s) {
        var bits = [s.count === 1 ? '1 activity' : s.count + ' activities'];
        if (s.km > 0 && s.secs) bits.push(glCardioClock(s.secs));
        return bits.join(' · ');
    }

    $('#cardioStatWeek').text(headline(week));
    $('#cardioStatWeekSub').text(sub(week));
    $('#cardioStatMonth').text(headline(month));
    $('#cardioStatMonthSub').text(sub(month));

    // Average pace needs one type: speeds of rides and paces of runs don't mix
    var paceType = glCardio.filter !== 'All' ? glCardio.filter : (acts.filter(function (a) { return a.Type === 'Run'; }).length ? 'Run' : null);
    var paceActs = acts.filter(function (a) { return a.Type === paceType && a.DistanceKm && Date.parse(a.StartUtc) >= monthStart; });
    var p = paceType ? sum(paceActs) : null;
    var parts = p && p.km > 0 ? glCardioPaceParts(paceType, p.kmSecs, p.km) : null;
    $('#cardioStatPaceLabel').text(paceType && glCardioType(paceType).pace === 'speed' ? 'Average speed' : 'Average pace');
    $('#cardioStatPace').html(parts ? GL.escapeHtml(parts.value) + ' <span class="stat-unit">' + GL.escapeHtml(parts.unit) + '</span>' : '&ndash;');
    $('#cardioStatPaceSub').text(paceType ? glCardioType(paceType).label + 's, last 30 days' : 'Pick a type to see its pace');

    var vo2 = glCardio.data.Vo2Max || {};
    $('#cardioStatVo2').html(vo2.Estimate ? GL.escapeHtml(vo2.Estimate.toFixed(1)) + ' <span class="stat-unit">ml/kg/min</span>' : '&ndash;');
    $('#cardioStatVo2Sub').text(vo2.Estimate ? (vo2.Method === 'vdot' ? 'From your best recent run' : 'From your heart rate') : 'Log a run of 1.5 km or more');
}

function glCardioItemHtml(a) {
    var esc = GL.escapeHtml;
    var bits = [];
    if (a.DistanceKm) bits.push(glCardioKm(a.DistanceKm));
    bits.push(glCardioClock(a.DurationSeconds));
    var pace = glCardioPace(a.Type, a.DurationSeconds, a.DistanceKm);
    var badges = '';
    if (a.IsGpsTracked) badges += '<span class="gl-pill cardio-gps-pill" title="Tracked with GPS"><i class="fa-solid fa-location-dot me-1"></i>GPS</span>';
    $.each(a.NewBests || [], function (i, b) {
        badges += '<span class="badge text-bg-warning"><i class="fa-solid fa-medal me-1"></i>' + esc(b) + ' best</span>';
    });

    return '<a href="#" class="list-group-item list-group-item-action d-flex align-items-center gap-3" data-cardio="' + esc(a.UniqueId) + '">' +
        '<span class="gl-list-icon cardio-icon cardio-icon-' + esc(a.Type.toLowerCase()) + '">' + glCardioIcon(a.Type) + '</span>' +
        '<span class="flex-grow-1 min-w-0">' +
        '  <span class="d-flex flex-wrap align-items-center gap-2"><span class="fw-semibold text-truncate">' + esc(glCardioTitle(a)) + '</span>' + badges + '</span>' +
        '  <span class="d-block small text-muted">' + esc(glFastTime(Date.parse(a.StartUtc))) + (a.AvgHeartRate ? ' · <i class="fa-solid fa-heart text-danger"></i> ' + a.AvgHeartRate + ' bpm' : '') +
            (a.Steps ? ' · <span title="' + (a.StepsIsEstimate ? 'Estimated from distance and height' : 'Steps') + '"><i class="fa-solid fa-shoe-prints"></i> ' + (a.StepsIsEstimate ? '~' : '') + esc(glCardioSteps(a.Steps)) + ' steps</span>' : '') + '</span>' +
        '</span>' +
        '<span class="text-end text-nowrap">' +
        '  <span class="d-block fw-semibold">' + esc(bits.join(' · ')) + '</span>' +
        '  <span class="d-block small text-muted">' + esc(pace) + '</span>' +
        '</span>' +
        '</a>';
}

function glCardioRenderList() {
    var acts = glCardioFiltered();
    $('#cardioCount').text(acts.length === 1 ? '1 activity' : acts.length + ' activities');
    $('#cardioList').html(acts.length
        ? acts.slice(0, glCardio.shown).map(glCardioItemHtml).join('')
        : '<div class="list-group-item text-muted small py-4 text-center">Nothing of this type yet.</div>');
    $('#cardioMoreRow').toggleClass('d-none', acts.length <= glCardio.shown);
}

function glCardioRenderBests() {
    var esc = GL.escapeHtml;
    var group = glCardioBestGroup();
    var $list = $('#cardioBests');

    if (!group) {
        $list.html('<div class="list-group-item small text-muted py-3">' +
            (glCardio.filter === 'Elliptical' || glCardio.filter === 'Other'
                ? 'Best times are kept for runs, walks, hikes, rides, swims and rows.'
                : 'Cover one of the standard distances (like 1K or 5K) and your best time shows up here.') + '</div>');
        $('#cardioBestsSubtitle').text('Your fastest time over each distance.');
        $('#cardioBestsFooter').text('');
        return;
    }

    var type = group.Type;
    $('#cardioBestsSubtitle').text('Your fastest ' + glCardioType(type).noun + ' time over each distance.');
    var anyPredicted = false;
    $list.html(group.Efforts.map(function (e) {
        var predicted = e.PredictedSeconds ? '<span class="d-block small text-muted" title="What your VO2 max estimate predicts">Predicted ' + glCardioClock(e.PredictedSeconds) + '</span>' : '';
        if (e.PredictedSeconds) anyPredicted = true;
        if (!e.BestSeconds) {
            return '<div class="list-group-item d-flex justify-content-between align-items-center gap-2 text-muted">' +
                '<span>' + esc(e.Label) + '</span><span class="text-end small">Not yet' + predicted + '</span></div>';
        }
        var pace = glCardioPace(type, e.BestSeconds, e.Meters / 1000);
        return '<a href="#" class="list-group-item list-group-item-action d-flex justify-content-between align-items-center gap-2' + (glCardio.mode === 'effort' && glCardio.effort === e.Meters ? ' active-soft' : '') + '" data-cardio-effort="' + e.Meters + '">' +
            '<span class="min-w-0"><span class="d-block fw-semibold">' + esc(e.Label) + '</span>' +
            '<span class="d-block small text-muted">' + esc(glFormatDate(new Date(Date.parse(e.BestStartUtc)))) + (e.BestIsEstimate ? ' · scaled' : '') + '</span></span>' +
            '<span class="text-end text-nowrap"><span class="d-block fw-semibold">' + glCardioClock(e.BestSeconds) + '</span>' +
            '<span class="d-block small text-muted">' + esc(pace) + '</span>' + predicted + '</span>' +
            '</a>';
    }).join(''));

    var notes = ['GPS tracks use your fastest stretch of the route.', 'Manual entries count when they\'re within a few percent of a distance ("scaled").'];
    if (anyPredicted) notes.push('Predicted times come from your VO2 max estimate.');
    $('#cardioBestsFooter').text(notes.join(' '));
}

function glCardioRenderVo2() {
    var esc = GL.escapeHtml;
    var v = glCardio.data.Vo2Max || {};
    var statsUrl = $('#cardioPage').data('stats-url');
    var html = '';

    if (v.Estimate) {
        html += '<div class="d-flex align-items-baseline gap-2 mb-1">' +
            '<span class="cardio-vo2-value">' + v.Estimate.toFixed(1) + '</span><span class="text-muted">ml/kg/min</span>' +
            '<span class="badge text-bg-light ms-auto">Estimate</span></div>';
    } else {
        html += '<div class="cardio-vo2-value text-muted mb-1">&ndash;</div>';
    }

    var rows = [];
    if (v.Vdot) {
        var when = v.VdotStartUtc ? glFormatDate(new Date(Date.parse(v.VdotStartUtc))) : '';
        rows.push('<li><i class="fa-solid fa-person-running text-primary"></i><div><div class="fw-semibold">' + v.Vdot.toFixed(1) + ' from running</div>' +
            '<div class="small text-muted">Daniels VDOT from your ' + esc(v.VdotFrom || 'best run') + (when ? ' on ' + esc(when) : '') + '.' +
            (v.VdotIsOld ? ' No runs in the last 12 weeks, so this may be out of date.' : ' The best run of the last 12 weeks counts, so easy runs don\'t pull it down.') + '</div></div></li>');
    } else {
        rows.push('<li class="text-muted"><i class="fa-solid fa-person-running"></i><div><div class="fw-semibold">From running</div>' +
            '<div class="small">Log a run of at least 1.5 km. A hard effort, like a timed 5K, gives the best estimate.</div></div></li>');
    }

    if (v.HeartRateEstimate) {
        rows.push('<li><i class="fa-solid fa-heart-pulse text-danger"></i><div><div class="fw-semibold">' + v.HeartRateEstimate.toFixed(1) + ' from heart rate</div>' +
            '<div class="small text-muted">15.3 &times; max ' + v.MaxHeartRate + ' bpm (from ' + esc(v.MaxHeartRateSource) + ') &divide; resting ' + v.RestingHeartRate + ' bpm.</div></div></li>');
    } else {
        rows.push('<li class="text-muted"><i class="fa-solid fa-heart-pulse"></i><div><div class="fw-semibold">From heart rate</div>' +
            '<div class="small">' + esc(v.HeartRateMissing || 'Add your resting heart rate in My Stats') + ' for a second estimate. <a href="' + statsUrl + '">Open My Stats</a></div></div></li>');
    }

    html += '<ul class="cardio-vo2-methods">' + rows.join('') + '</ul>';
    html += '<div class="small text-muted mt-2"><i class="fa-solid fa-circle-info me-1"></i>Only a lab test measures VO2 max; these are estimates and can be a few points out either way. ' +
        'As a rough guide, many adults sit somewhere between 30 and 45, and well trained endurance athletes often reach 60 or more.</div>';

    $('#cardioVo2').html(html);
}

// ---------------------------------------------------------------------------
// Chart
// ---------------------------------------------------------------------------
function glCardioChartEmpty(title, text) {
    if (glCardio.chart) { glCardio.chart.destroy(); glCardio.chart = null; }
    $('#cardioChart').addClass('d-none');
    $('#cardioChartEmpty').removeClass('d-none');
    $('#cardioChartEmptyTitle').text(title);
    $('#cardioChartEmptyText').text(text);
}

function glCardioDrawChart(config) {
    $('#cardioChartEmpty').addClass('d-none');
    var $canvas = $('#cardioChart').removeClass('d-none');
    if (glCardio.chart) glCardio.chart.destroy();
    if (!window.Chart) return;
    config.options = $.extend(true, {
        responsive: true,
        maintainAspectRatio: false,
        interaction: { mode: 'index', intersect: false },
        plugins: { legend: { display: false } },
        scales: { x: { grid: { display: false } }, y: { grid: { color: 'rgba(16,24,40,.06)' } } }
    }, config.options || {});
    glCardio.chart = new Chart($canvas[0], config);
}

var GL_CARDIO_BLUE = '#2563eb';

function glCardioRenderChart() {
    $('#cardioChartModes [data-chart-mode]').each(function () {
        $(this).toggleClass('active', $(this).data('chart-mode') === glCardio.mode);
    });
    $('#cardioEffortPicker').toggleClass('d-none', glCardio.mode !== 'effort');

    var acts = glCardioFiltered().slice().reverse(); // oldest first
    var filterType = glCardio.filter === 'All' ? null : glCardio.filter;
    var typeLabel = filterType ? glCardioType(filterType).label.toLowerCase() + 's' : 'cardio';

    if (glCardio.mode === 'weekly') {
        $('#cardioChartTitle').text('Weekly ' + (filterType === 'Elliptical' ? 'time' : 'distance'));
        $('#cardioChartSubtitle').text('Last 12 weeks of ' + typeLabel + ', Monday to Sunday.');
        var useTime = filterType === 'Elliptical';
        var start = glCardioWeekStart(glFastNow()) - 11 * 7 * 86400000;
        var weeks = [];
        for (var i = 0; i < 12; i++) {
            // DST-safe: step by calendar days, not milliseconds
            var d = new Date(start);
            weeks.push(new Date(d.getFullYear(), d.getMonth(), d.getDate() + i * 7).getTime());
        }
        var values = weeks.map(function () { return 0; });
        $.each(acts, function (j, a) {
            var w = glCardioWeekStart(Date.parse(a.StartUtc));
            var k = weeks.indexOf(w);
            if (k >= 0) values[k] += useTime ? a.DurationSeconds / 60 : (a.DistanceKm || 0);
        });
        if (!values.some(function (v) { return v > 0; })) {
            glCardioChartEmpty('Nothing in the last 12 weeks', 'Log or track an activity and your weekly totals show up here.');
            return;
        }
        glCardioDrawChart({
            type: 'bar',
            data: {
                labels: weeks.map(glCardioShortDate),
                datasets: [{ data: values.map(function (v) { return Math.round(v * 100) / 100; }), backgroundColor: GL_CARDIO_BLUE, borderRadius: 6, maxBarThickness: 36 }]
            },
            options: {
                scales: { y: { beginAtZero: true, ticks: { callback: function (v) { return useTime ? v + ' min' : v + ' km'; } } } },
                plugins: { tooltip: { callbacks: {
                    title: function (items) { return 'Week of ' + items[0].label; },
                    label: function (item) { return useTime ? Math.round(item.raw) + ' min' : glCardioKm(item.raw); }
                } } }
            }
        });
        return;
    }

    if (glCardio.mode === 'pace') {
        var paceType = filterType || 'Run';
        var mode = glCardioType(paceType).pace;
        var isSpeed = mode === 'speed';
        var list = acts.filter(function (a) { return a.Type === paceType && a.DistanceKm > 0; });
        $('#cardioChartTitle').text(isSpeed ? 'Speed' : 'Pace');
        $('#cardioChartSubtitle').text('Every ' + glCardioType(paceType).noun + ' with a distance' + (isSpeed ? '. Higher is faster.' : '. Higher on the chart is faster.'));
        if (!mode) {
            glCardioChartEmpty('No pace for this type', 'Elliptical sessions don\'t have a distance, so there\'s no pace to chart. Try the weekly chart.');
            return;
        }
        if (list.length < 2) {
            glCardioChartEmpty('Not enough ' + glCardioType(paceType).noun + 's yet', 'Two or more ' + glCardioType(paceType).noun + 's with a distance unlock the pace chart.');
            return;
        }
        var unitSecs = mode === '100m' ? 0.1 : mode === '500m' ? 0.5 : 1; // km per pace unit
        var points = list.map(function (a) {
            return isSpeed ? a.DistanceKm / (a.DurationSeconds / 3600) : a.DurationSeconds / (a.DistanceKm / unitSecs);
        });
        // A rolling average of the last 5 shows the trend through day-to-day noise
        var trend = points.map(function (p, i) {
            var from = Math.max(0, i - 4), slice = points.slice(from, i + 1);
            return slice.reduce(function (s, x) { return s + x; }, 0) / slice.length;
        });
        var unit = isSpeed ? ' km/h' : (mode === '100m' ? ' /100 m' : mode === '500m' ? ' /500 m' : ' /km');
        var fmt = function (v) { return isSpeed ? v.toFixed(1) + unit : glCardioClock(v) + unit; };
        glCardioDrawChart({
            type: 'line',
            data: {
                labels: list.map(function (a) { return glCardioShortDate(Date.parse(a.StartUtc)); }),
                datasets: [
                    { label: isSpeed ? 'Speed' : 'Pace', data: points, borderColor: 'rgba(37,99,235,.35)', backgroundColor: GL_CARDIO_BLUE, pointRadius: 4, showLine: false },
                    { label: 'Trend (last 5)', data: trend, borderColor: GL_CARDIO_BLUE, borderWidth: 2.5, pointRadius: 0, tension: 0.3 }
                ]
            },
            options: {
                plugins: { legend: { display: true, labels: { boxWidth: 12 } }, tooltip: { callbacks: {
                    title: function (items) { return glCardioTitle(list[items[0].dataIndex]) + ', ' + items[0].label; },
                    label: function (item) { return item.dataset.label + ': ' + fmt(item.raw); }
                } } },
                scales: { y: { reverse: !isSpeed, ticks: { callback: function (v) { return isSpeed ? v + ' km/h' : glCardioClock(v); } } } }
            }
        });
        return;
    }

    if (glCardio.mode === 'effort') {
        var group = glCardioBestGroup();
        if (!group) {
            $('#cardioChartTitle').text('Best times');
            $('#cardioChartSubtitle').text('');
            $('#cardioEffortPicker').html('');
            glCardioChartEmpty('No best times yet', 'Cover a standard distance, like 1K or 5K, to start charting your times.');
            return;
        }
        var withData = group.Efforts.filter(function (e) { return e.History.length; });
        if (!withData.filter(function (e) { return e.Meters === glCardio.effort; }).length && withData.length) {
            // Default to 5K when there is one, else the most-run distance
            var five = withData.filter(function (e) { return e.Meters === 5000; })[0];
            glCardio.effort = (five || withData.slice().sort(function (a, b) { return b.History.length - a.History.length; })[0]).Meters;
        }
        $('#cardioEffortPicker').html(group.Efforts.map(function (e) {
            return '<button type="button" class="btn btn-sm' + (e.Meters === glCardio.effort ? ' active' : '') + '"' + (e.History.length ? '' : ' disabled') + ' data-cardio-effort="' + e.Meters + '">' + GL.escapeHtml(e.Label) + '</button>';
        }).join(''));

        var effort = group.Efforts.filter(function (e) { return e.Meters === glCardio.effort; })[0];
        $('#cardioChartTitle').text((effort ? effort.Label : 'Best') + ' times');
        $('#cardioChartSubtitle').text('Every ' + glCardioType(group.Type).noun + ' that covered this distance. Higher on the chart is faster.');
        if (!effort || !effort.History.length) {
            glCardioChartEmpty('Not covered yet', 'None of your ' + glCardioType(group.Type).noun + 's have covered this distance yet.');
            return;
        }
        var hist = effort.History;
        var bestSoFar = [];
        $.each(hist, function (i, h) { bestSoFar.push(i ? Math.min(bestSoFar[i - 1], h.Seconds) : h.Seconds); });
        glCardioDrawChart({
            type: 'line',
            data: {
                labels: hist.map(function (h) { return glCardioShortDate(Date.parse(h.StartUtc)); }),
                datasets: [
                    { label: 'Time', data: hist.map(function (h) { return h.Seconds; }), borderColor: 'rgba(37,99,235,.35)', backgroundColor: GL_CARDIO_BLUE, pointRadius: 4, showLine: hist.length < 3 },
                    { label: 'Best so far', data: bestSoFar, borderColor: '#d97706', borderWidth: 2, pointRadius: 0, stepped: true }
                ]
            },
            options: {
                plugins: { legend: { display: true, labels: { boxWidth: 12 } }, tooltip: { callbacks: {
                    label: function (item) {
                        var h = hist[item.dataIndex];
                        return item.dataset.label + ': ' + glCardioClock(item.raw) + (item.datasetIndex === 0 && h.IsEstimate ? ' (scaled)' : '');
                    }
                } } },
                scales: { y: { reverse: true, ticks: { callback: function (v) { return glCardioClock(v); } } } }
            }
        });
        return;
    }

    // VO2 max
    var vo2 = (glCardio.data.Vo2History || []);
    $('#cardioChartTitle').text('Estimated VO2 max');
    $('#cardioChartSubtitle').text('Daniels VDOT after each run: your best run of the 12 weeks before it.');
    if (vo2.length < 2) {
        glCardioChartEmpty('Not enough runs yet', 'Two or more runs of 1.5 km or longer unlock the VO2 max trend.');
        return;
    }
    glCardioDrawChart({
        type: 'line',
        data: {
            labels: vo2.map(function (p) { return glCardioShortDate(Date.parse(p.StartUtc)); }),
            datasets: [{ label: 'VO2 max', data: vo2.map(function (p) { return p.Value; }), borderColor: '#dc2626', backgroundColor: 'rgba(220,38,38,.08)', fill: true, borderWidth: 2.5, pointRadius: 3, tension: 0.25, stepped: false }]
        },
        options: {
            plugins: { tooltip: { callbacks: { label: function (item) { return 'Estimate: ' + item.raw.toFixed(1) + ' ml/kg/min'; } } } },
            scales: { y: { suggestedMin: Math.max(0, Math.floor(Math.min.apply(null, vo2.map(function (p) { return p.Value; })) - 3)) } }
        }
    });
}

function glCardioRenderAll() {
    glCardioRenderFilter();
    glCardioRenderStats();
    glCardioRenderList();
    glCardioRenderBests();
    glCardioRenderVo2();
    glCardioRenderChart();
}

$(function () {
    var $page = $('#cardioPage');
    if (!$page.length) return;

    $.getJSON($page.data('url')).done(function (res) {
        $('#cardioLoading').addClass('d-none');
        if (!res || !res.success || !res.data) {
            $('#cardioLoading').removeClass('d-none').text((res && res.responseText) || 'Could not load your cardio. Please refresh the page.');
            return;
        }
        glFastSetClock(res.serverNowUtc);
        glCardio.data = res.data;

        if (!res.data.Activities.length) {
            $('#cardioEmpty').removeClass('d-none');
            return;
        }
        $('#cardioContent').removeClass('d-none');

        // Start on the type you do most, if it's most of what you do
        var counts = {};
        $.each(res.data.Activities, function (i, a) { counts[a.Type] = (counts[a.Type] || 0) + 1; });
        var top = Object.keys(counts).sort(function (a, b) { return counts[b] - counts[a]; })[0];
        if (Object.keys(counts).length > 1 && counts[top] / res.data.Activities.length >= 0.6) glCardio.filter = top;

        glCardioRenderAll();

        // Opened from a link like ?open=<id> (e.g. right after saving a GPS track)
        var open = /[?&]open=([0-9a-f]{32})/.exec(location.search);
        if (open) {
            glOpenCardio(open[1]);
            if (window.history && history.replaceState) history.replaceState(null, '', location.pathname);
        }
    }).fail(function () {
        $('#cardioLoading').text('Could not load your cardio. Please refresh the page.');
    });

    $page.on('click', '[data-cardio]', function (e) {
        e.preventDefault();
        glOpenCardio($(this).attr('data-cardio'));
    });

    $page.on('click', '[data-cardio-filter]', function () {
        glCardio.filter = $(this).attr('data-cardio-filter');
        glCardio.shown = 10;
        glCardioRenderAll();
    });

    $page.on('click', '[data-chart-mode]', function () {
        glCardio.mode = $(this).data('chart-mode');
        glCardioRenderChart();
        glCardioRenderBests();
    });

    $page.on('click', '[data-cardio-effort]', function (e) {
        e.preventDefault();
        glCardio.effort = +$(this).attr('data-cardio-effort');
        glCardio.mode = 'effort';
        glCardioRenderChart();
        glCardioRenderBests();
        if (this.closest('#cardioBests') && window.innerWidth < 1200) {
            document.getElementById('cardioChart').scrollIntoView({ behavior: 'smooth', block: 'center' });
        }
    });

    $('#cardioMore').on('click', function () {
        glCardio.shown += 20;
        glCardioRenderList();
    });
});

// ---------------------------------------------------------------------------
// Dashboard card
// ---------------------------------------------------------------------------
$(function () {
    var $card = $('#dashboardCardio');
    if (!$card.length) return;

    function fail() {
        $card.html('<div class="list-group-item text-muted small">Could not load your cardio.</div>');
    }

    $.getJSON($card.data('url')).done(function (res) {
        if (!res || !res.success || !res.data) { fail(); return; }
        glFastSetClock(res.serverNowUtc);
        var acts = res.data.Activities || [];
        var esc = GL.escapeHtml;
        var pageUrl = $card.data('page-url');

        if (!acts.length) {
            $card.html(
                '<div class="list-group-item border-0"><div class="empty-state py-4">' +
                '<div class="empty-state-icon"><i class="fa-solid fa-person-running"></i></div>' +
                '<h6>No cardio yet</h6><div class="small mb-2">Log a run or ride, or track one live with GPS.</div>' +
                '<a class="btn btn-primary btn-sm" href="' + pageUrl + '"><i class="fa-solid fa-plus me-1"></i>Add cardio</a>' +
                '</div></div>');
            return;
        }

        var weekStart = glCardioWeekStart(glFastNow());
        var week = acts.filter(function (a) { return Date.parse(a.StartUtc) >= weekStart; });
        var km = 0, secs = 0;
        $.each(week, function (i, a) { km += a.DistanceKm || 0; secs += a.DurationSeconds; });
        var vo2 = res.data.Vo2Max || {};

        var summary = '<div class="list-group-item"><div class="d-flex justify-content-between gap-3">' +
            '<div><div class="small text-muted">This week</div><div class="fw-semibold">' + esc(km > 0 ? glCardioKm(km) : glCardioClock(secs)) +
            ' <span class="small text-muted fw-normal">' + esc(week.length === 1 ? '1 activity' : week.length + ' activities') + '</span></div></div>' +
            (vo2.Estimate ? '<div class="text-end"><div class="small text-muted">VO2 max <span class="gl-pill">est.</span></div><div class="fw-semibold">' + vo2.Estimate.toFixed(1) + '</div></div>' : '') +
            '</div></div>';

        var recent = acts.slice(0, 3).map(function (a) {
            var bits = [];
            if (a.DistanceKm) bits.push(glCardioKm(a.DistanceKm));
            bits.push(glCardioClock(a.DurationSeconds));
            return '<a class="list-group-item list-group-item-action d-flex align-items-center gap-3" href="' + pageUrl + '?open=' + encodeURIComponent(a.UniqueId) + '">' +
                '<span class="gl-list-icon cardio-icon cardio-icon-' + esc(a.Type.toLowerCase()) + '">' + glCardioIcon(a.Type) + '</span>' +
                '<span class="flex-grow-1 min-w-0"><span class="d-block fw-semibold text-truncate">' + esc(glCardioTitle(a)) + '</span>' +
                '<span class="d-block small text-muted">' + esc(glFastTime(Date.parse(a.StartUtc))) + '</span></span>' +
                '<span class="small fw-semibold text-nowrap">' + esc(bits.join(' · ')) + '</span></a>';
        }).join('');

        $card.html(summary + recent);
    }).fail(fail);
});
