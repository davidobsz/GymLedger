/*
 * Fasting: the fasting page, the start/edit fast forms and the fasting card on the dashboard.
 * The server stores start and end times in UTC; everything shown here (elapsed, time left,
 * the current phase) is worked out in the browser and updated every second.
 */

// What the body is roughly doing from each hour of a fast onwards. Approximate and general,
// it varies from person to person (see the note on the fasting page).
var GL_FAST_PHASES = [
    { hour: 0, icon: 'fa-utensils', title: 'Fed state',
      text: 'Your body is digesting your last meal. Blood sugar and insulin rise, and your energy comes from the food you just ate.' },
    { hour: 3, icon: 'fa-scale-balanced', title: 'Blood sugar settles',
      text: 'Digestion is winding down and insulin is falling back towards its normal level.' },
    { hour: 5, icon: 'fa-battery-three-quarters', title: 'Using stored energy',
      text: 'Your body starts drawing on glycogen, the carbohydrate stored in your liver and muscles, to keep blood sugar steady.' },
    { hour: 8, icon: 'fa-battery-half', title: 'Glycogen running down',
      text: 'Liver glycogen is being used up. Insulin stays low, which lets your body start releasing stored fat.' },
    { hour: 12, icon: 'fa-arrows-rotate', title: 'Metabolic switch',
      text: 'With glycogen running low, your body shifts towards burning fat and your liver begins making ketones.' },
    { hour: 16, icon: 'fa-fire', title: 'Fat burning',
      text: 'Fat is now a major fuel source and ketone levels keep rising. This is where a 16:8 fast ends.' },
    { hour: 18, icon: 'fa-bolt', title: 'Ketosis',
      text: 'Ketones are building up and become a meaningful fuel for your brain and muscles. Hunger tends to come in waves rather than constantly.' },
    { hour: 24, icon: 'fa-recycle', title: 'Deep fat burning',
      text: 'Liver glycogen is largely used up. Research suggests autophagy, your cells\' own clean-up process, increases around this point.' },
    { hour: 36, icon: 'fa-droplet', title: 'Deeper ketosis',
      text: 'Ketone levels are high. Drink plenty of water and keep an eye on electrolytes like sodium, potassium and magnesium.' },
    { hour: 48, icon: 'fa-shield-heart', title: 'Extended fast',
      text: 'Growth hormone has been shown to rise during longer fasts, which helps protect muscle. Many people find hunger eases by now.' },
    { hour: 72, icon: 'fa-user-doctor', title: 'Prolonged fast',
      text: 'Fasts this long put real stress on your body. Only go this far with advice from a doctor.' }
];

// Difference between the server clock and this device, so timers stay right on a device with a wrong clock
var glFastClockOffset = 0;

function glFastNow() {
    return Date.now() + glFastClockOffset;
}

function glFastSetClock(serverNowUtc) {
    var server = serverNowUtc ? Date.parse(serverNowUtc) : NaN;
    // Only correct big differences; a second or two either way is just network delay
    if (!isNaN(server) && Math.abs(server - Date.now()) > 60000) glFastClockOffset = server - Date.now();
}

function glFastPhaseIndex(hours) {
    var index = 0;
    for (var i = 0; i < GL_FAST_PHASES.length; i++) {
        if (hours >= GL_FAST_PHASES[i].hour) index = i;
    }
    return index;
}

function glPad(n) {
    return (n < 10 ? '0' : '') + n;
}

// 58,000,000 ms -> "16:06:40"
function glFastClock(ms) {
    var total = Math.max(0, Math.floor(ms / 1000));
    var h = Math.floor(total / 3600), m = Math.floor((total % 3600) / 60), s = total % 60;
    return h + ':' + glPad(m) + ':' + glPad(s);
}

// 58,000,000 ms -> "16h 06m", under an hour "6m"
function glFastDuration(ms) {
    var totalMinutes = Math.max(0, Math.floor(ms / 60000));
    var h = Math.floor(totalMinutes / 60), m = totalMinutes % 60;
    return h > 0 ? h + 'h ' + glPad(m) + 'm' : m + 'm';
}

// "Tue 9 Dec, 08:30" in the user's own time zone; drops the day when it's today
function glFastTime(ms) {
    var d = new Date(ms);
    var time = glPad(d.getHours()) + ':' + glPad(d.getMinutes());
    var today = new Date(glFastNow());
    if (d.toDateString() === today.toDateString()) return 'today ' + time;
    var tomorrow = new Date(today.getFullYear(), today.getMonth(), today.getDate() + 1);
    if (d.toDateString() === tomorrow.toDateString()) return 'tomorrow ' + time;
    var days = ['Sun', 'Mon', 'Tue', 'Wed', 'Thu', 'Fri', 'Sat'];
    return days[d.getDay()] + ' ' + glFormatDate(d) + ', ' + time;
}

// Value for an <input type="datetime-local"> in local time: "2026-12-09T08:30"
function glFastLocalInput(ms) {
    var d = new Date(ms);
    return d.getFullYear() + '-' + glPad(d.getMonth() + 1) + '-' + glPad(d.getDate()) + 'T' + glPad(d.getHours()) + ':' + glPad(d.getMinutes());
}

function glFastTitle(f) {
    return f.Name || (f.TargetHours + ' hour fast');
}

// Everything about a fast at this moment
function glFastState(f) {
    var start = Date.parse(f.StartUtc);
    var end = f.EndUtc ? Date.parse(f.EndUtc) : glFastNow();
    var elapsed = Math.max(0, end - start);
    var target = f.TargetHours * 3600000;
    var hours = elapsed / 3600000;
    var index = glFastPhaseIndex(hours);
    var next = GL_FAST_PHASES[index + 1] || null;

    return {
        start: start,
        goalAt: start + target,
        elapsed: elapsed,
        remaining: target - elapsed,
        done: elapsed >= target,
        percent: Math.min(100, Math.floor(elapsed / target * 100)),
        hour: Math.floor(hours) + 1, // "hour 1" is the first hour
        phaseIndex: index,
        phase: GL_FAST_PHASES[index],
        next: next,
        untilNext: next ? start + next.hour * 3600000 - (start + elapsed) : null
    };
}

// Phase markers along the progress bar, for phases that fall inside the fast's target
function glFastMarkers(f) {
    return GL_FAST_PHASES.filter(function (p) { return p.hour > 0 && p.hour < f.TargetHours; }).map(function (p) {
        return '<span class="fast-marker" style="left:' + (p.hour / f.TargetHours * 100) + '%" title="' + GL.escapeHtml(p.hour + 'h: ' + p.title) + '"></span>';
    }).join('');
}

function glFastCardHtml(f) {
    var esc = GL.escapeHtml;
    return '<div class="col-12 col-md-6 col-xxl-4">' +
        '<div class="card fast-card h-100" data-fast="' + esc(f.UniqueId) + '" data-fast-live="' + esc(f.UniqueId) + '">' +
        '  <div class="card-body d-flex flex-column">' +
        '    <div class="d-flex align-items-start gap-3 mb-3">' +
        '      <span class="gl-list-icon"><i class="fa-solid fa-hourglass-half"></i></span>' +
        '      <div class="min-w-0 flex-grow-1">' +
        '        <div class="fw-semibold text-truncate">' + esc(glFastTitle(f)) + '</div>' +
        '        <div class="small text-muted" data-f="started"></div>' +
        '      </div>' +
        '      <button type="button" class="btn-icon" data-fast-open="' + esc(f.UniqueId) + '" title="Edit fast" aria-label="Edit fast"><i class="fa-solid fa-pen"></i></button>' +
        '    </div>' +
        '    <div class="fast-clock-row">' +
        '      <div><div class="fast-clock-label">Fasting for</div><div class="fast-clock" data-f="elapsed">0:00:00</div></div>' +
        '      <div class="text-end"><div class="fast-clock-label" data-f="remainingLabel">Time left</div><div class="fast-clock fast-clock-secondary" data-f="remaining">0:00:00</div></div>' +
        '    </div>' +
        '    <div class="fast-progress-wrap mt-3">' +
        '      <div class="progress goal-progress" role="progressbar" aria-valuemin="0" aria-valuemax="100" aria-label="Fast progress">' +
        '        <div class="progress-bar" data-f="bar" style="width:0%"></div>' +
        '      </div>' + glFastMarkers(f) +
        '    </div>' +
        '    <div class="d-flex justify-content-between small text-muted mt-1">' +
        '      <span data-f="percent"></span><span data-f="goalAt"></span>' +
        '    </div>' +
        '    <div class="fast-phase mt-3" data-f="phaseBox">' +
        '      <div class="fast-phase-icon"><i class="fa-solid" data-f="phaseIcon"></i></div>' +
        '      <div class="min-w-0">' +
        '        <div class="small text-muted" data-f="hour"></div>' +
        '        <div class="fw-semibold" data-f="phaseTitle"></div>' +
        '        <div class="small" data-f="phaseText"></div>' +
        '      </div>' +
        '    </div>' +
        '    <div class="small text-muted mt-2" data-f="next"></div>' +
        '    <div class="mt-auto pt-3">' +
        '      <button type="button" class="btn btn-sm btn-light w-100" data-fast-end="' + esc(f.UniqueId) + '"><i class="fa-solid fa-stop me-1 text-danger"></i> End fast</button>' +
        '    </div>' +
        '  </div>' +
        '</div>' +
        '</div>';
}

// Fills in a card (or a dashboard row) for this second. $el holds [data-f] elements.
function glFastRender($el, f) {
    var s = glFastState(f);
    var set = function (name, text) { $el.find('[data-f="' + name + '"]').text(text); };

    set('started', 'Started ' + glFastTime(s.start));
    set('elapsed', glFastClock(s.elapsed));
    set('remainingLabel', s.done ? 'Past your goal' : 'Time left');
    set('remaining', (s.done ? '+' : '') + glFastClock(Math.abs(s.remaining)));
    set('percent', s.done ? 'Goal reached' : s.percent + '% of ' + f.TargetHours + 'h');
    set('goalAt', (s.done ? 'Reached ' : 'Ends ') + glFastTime(s.goalAt));
    set('hour', 'Hour ' + s.hour + ' · since ' + s.phase.hour + 'h');
    set('phaseTitle', s.phase.title);
    set('phaseText', s.phase.text);
    set('next', s.next ? 'Next: ' + s.next.title + ' in ' + glFastDuration(s.untilNext) : 'You\'ve reached the last phase.');
    set('summary', glFastDuration(s.elapsed) + ' · ' + s.phase.title);

    $el.find('[data-f="bar"]').css('width', s.percent + '%').toggleClass('bg-success', s.done);
    $el.find('[data-f="phaseIcon"]').attr('class', 'fa-solid ' + s.phase.icon);
    $el.find('[data-f="phaseBox"]').attr('data-phase', s.phaseIndex);
    $el.toggleClass('fast-done', s.done);

    return s;
}

// Ticks every running timer on the page once a second, and says so when a fast moves into a new phase
var glFastLive = {};

function glFastStartTicking(fasts) {
    $.each(fasts, function (i, f) {
        glFastLive[f.UniqueId] = { fast: f, phase: glFastState(f).phaseIndex, done: glFastState(f).done };
    });

    function tick() {
        $.each(glFastLive, function (id, live) {
            var $el = $('[data-fast-live="' + id + '"]');
            if (!$el.length) return;
            var s = glFastRender($el, live.fast);

            if (s.phaseIndex !== live.phase) {
                GL.toast('info', glFastTitle(live.fast) + ': ' + s.phase.title + '. ' + s.phase.text);
                live.phase = s.phaseIndex;
            }
            if (s.done && !live.done) {
                GL.toast('success', glFastTitle(live.fast) + ': you reached your ' + live.fast.TargetHours + ' hour goal!');
                live.done = true;
            }
        });
    }

    tick();
    if (!glFastStartTicking.timer) glFastStartTicking.timer = setInterval(tick, 1000);
}

function glFastPastHtml(f) {
    var esc = GL.escapeHtml;
    var s = glFastState(f);
    return '<a href="#" class="list-group-item list-group-item-action d-flex align-items-center gap-3" data-fast="' + esc(f.UniqueId) + '">' +
        '  <span class="gl-list-icon ' + (s.done ? 'goal-achieved-icon' : '') + '"><i class="fa-solid ' + (s.done ? 'fa-trophy' : 'fa-hourglass-end') + '"></i></span>' +
        '  <span class="flex-grow-1 min-w-0">' +
        '    <span class="d-block fw-semibold text-truncate">' + esc(glFastTitle(f)) + '</span>' +
        '    <span class="d-block small text-muted">' + esc(glFastTime(s.start)) + ' · reached ' + esc(s.phase.title.toLowerCase()) + '</span>' +
        '  </span>' +
        '  <span class="text-end">' +
        '    <span class="d-block fw-semibold">' + esc(glFastDuration(s.elapsed)) + '</span>' +
        '    <span class="d-block small ' + (s.done ? 'text-success' : 'text-muted') + '">' + (s.done ? 'Goal reached' : s.percent + '% of ' + f.TargetHours + 'h') + '</span>' +
        '  </span>' +
        '</a>';
}

function glFastPhasesHtml() {
    var esc = GL.escapeHtml;
    return GL_FAST_PHASES.map(function (p, i) {
        var next = GL_FAST_PHASES[i + 1];
        var range = next ? p.hour + ' to ' + next.hour + 'h' : p.hour + 'h+';
        return '<div class="list-group-item d-flex gap-3 align-items-start">' +
            '  <span class="fast-phase-icon"><i class="fa-solid ' + p.icon + '"></i></span>' +
            '  <div class="min-w-0">' +
            '    <div class="d-flex flex-wrap align-items-baseline gap-2"><span class="fw-semibold">' + esc(p.title) + '</span><span class="gl-pill">' + esc(range) + '</span></div>' +
            '    <div class="small text-muted">' + esc(p.text) + '</div>' +
            '  </div>' +
            '</div>';
    }).join('');
}

// Small version for the dashboard
function glFastMiniHtml(f, pageUrl) {
    var esc = GL.escapeHtml;
    return '<a class="list-group-item list-group-item-action" href="' + pageUrl + '" data-fast-live="' + esc(f.UniqueId) + '">' +
        '  <div class="d-flex justify-content-between align-items-center gap-2 mb-1">' +
        '    <span class="fw-semibold text-truncate">' + esc(glFastTitle(f)) + '</span>' +
        '    <span class="small fw-semibold font-monospace" data-f="elapsed"></span>' +
        '  </div>' +
        '  <div class="progress goal-progress" aria-hidden="true"><div class="progress-bar" data-f="bar" style="width:0%"></div></div>' +
        '  <div class="d-flex flex-wrap justify-content-between align-items-center small text-muted mt-1 gap-1">' +
        '    <span><i class="fa-solid me-1" data-f="phaseIcon"></i><span data-f="phaseTitle"></span></span>' +
        '    <span><span data-f="remainingLabel"></span> <span data-f="remaining"></span></span>' +
        '  </div>' +
        '</a>';
}

function glOpenFast(uniqueId) {
    glLoadModal($('#fastingPage').data('details-url'), { uniqueId: uniqueId }, 'fastDetailModal', 'Could not load this fast.', null, glSetupFastDetail);
}

// ---------------------------------------------------------------------------
// Fasting page
// ---------------------------------------------------------------------------
$(function () {
    var $page = $('#fastingPage');
    if (!$page.length) return;

    $('#fastPhases').html(glFastPhasesHtml());

    $.getJSON($page.data('url')).done(function (res) {
        $('#fastsLoading').addClass('d-none');

        if (!res || res.success === false) {
            $('#fastsLoading').removeClass('d-none').text((res && res.responseText) || 'Could not load your fasts. Please refresh the page.');
            return;
        }

        glFastSetClock(res.serverNowUtc);

        var fasts = res.rows || [];
        var active = fasts.filter(function (f) { return f.IsActive; });
        var past = fasts.filter(function (f) { return !f.IsActive; });

        $('#fastsEmpty').toggleClass('d-none', active.length > 0);

        $('#activeFastsSection').toggleClass('d-none', !active.length);
        $('#activeFastsCount').text(active.length);
        $('#activeFasts').html(active.map(glFastCardHtml).join(''));

        $('#pastFastsSection').toggleClass('d-none', !past.length);
        $('#pastFasts').html(past.map(glFastPastHtml).join(''));

        glFastStartTicking(active);
    }).fail(function () {
        $('#fastsLoading').text('Could not load your fasts. Please refresh the page.');
    });

    $page.on('click', '[data-fast-open], #pastFasts [data-fast]', function (e) {
        e.preventDefault();
        glOpenFast($(this).data('fast-open') || $(this).data('fast'));
    });

    // End straight from the card, with the same confirm as the edit modal
    $page.on('click', '[data-fast-end]', function (e) {
        e.preventDefault();
        var $form = $('<form method="post" class="d-none"></form>')
            .attr('action', $page.data('end-url'))
            .append($('<input type="hidden" name="uniqueId" />').val($(this).data('fast-end')))
            .appendTo('body');
        GL.submitForm($form, {
            confirm: { title: 'End this fast?', message: 'The timer stops now and the fast moves to your recent fasts.', confirmText: 'End fast' }
        });
    });
});

$(document).on('click', '#addFast', function (e) {
    e.preventDefault();
    var url = $('#fastingPage').data('add-url') || $(this).data('url');
    glLoadModal(url, null, 'addFastModal', 'Could not load the fast form.', null, glSetupAddFast);
});

// ---------------------------------------------------------------------------
// Local date-time inputs that send UTC: <input type="datetime-local" data-utc="..." data-utc-target="#hidden">
// ---------------------------------------------------------------------------
function glFastWireTimes($scope) {
    $scope.find('input[data-utc-target]').each(function () {
        var $input = $(this);
        var utc = $input.data('utc');
        if (utc) $input.val(glFastLocalInput(Date.parse(utc)));
        $input.attr('max', glFastLocalInput(glFastNow()));
    });

    $scope.on('input change', 'input[data-utc-target]', function () {
        var ms = this.value ? new Date(this.value).getTime() : NaN; // "yyyy-MM-ddTHH:mm" is read as local time
        $($(this).data('utc-target')).val(isNaN(ms) ? '' : new Date(ms).toISOString());
    });
}

function glSetupAddFast($modal) {
    var $hours = $modal.find('#fastTargetHours');
    var $local = $modal.find('#fastStartLocal');
    var $utc = $modal.find('#fastStartUtc');

    glFastWireTimes($modal);

    function earlier() {
        return $modal.find('input[name="fastStartMode"]:checked').val() === 'earlier';
    }

    function preview() {
        var hours = parseInt($hours.val(), 10);
        var start = earlier() && $local.val() ? new Date($local.val()).getTime() : glFastNow();
        $modal.find('.fast-preset').each(function () {
            $(this).toggleClass('active', +$(this).data('hours') === hours);
        });
        if (!hours || hours < 1 || isNaN(start)) {
            $modal.find('#fastPreview').html('');
            return;
        }
        var goal = start + hours * 3600000;
        var pastGoal = goal <= glFastNow();
        $modal.find('#fastPreview').html(
            '<i class="fa-solid fa-hourglass-half me-2"></i><span>' +
            (pastGoal
                ? 'That fast would already be finished. Pick a later start or a longer fast.'
                : 'A <strong>' + hours + ' hour</strong> fast, ending <strong>' + GL.escapeHtml(glFastTime(goal)) + '</strong>.') +
            '</span>');
    }

    $modal.on('click', '.fast-preset', function () {
        $hours.val($(this).data('hours'));
        preview();
    });

    $modal.on('change', 'input[name="fastStartMode"]', function () {
        var on = earlier();
        $modal.find('#fastStartEarlierFields').toggleClass('d-none', !on);
        $local.prop('required', on);
        if (on && !$local.val()) {
            $local.val(glFastLocalInput(glFastNow() - 3600000)).trigger('change');
        }
        if (!on) $utc.val(''); // empty = start now, on the server's clock
        preview();
    });

    $modal.on('input change', 'input', preview);
    preview();
}

function glSetupFastDetail($modal) {
    glFastWireTimes($modal);

    var f = {
        UniqueId: '',
        StartUtc: $modal.data('start-utc'),
        EndUtc: $modal.data('end-utc') || null,
        TargetHours: +$modal.data('target-hours')
    };
    if (f.StartUtc) {
        var s = glFastState(f);
        $modal.find('#fastDetailSummary').text(
            (f.EndUtc ? 'Finished after ' : 'Running for ') + glFastDuration(s.elapsed) + ' · ' + s.phase.title);
    }
}

// ---------------------------------------------------------------------------
// Dashboard card
// ---------------------------------------------------------------------------
$(function () {
    var $card = $('#dashboardFasts');
    if (!$card.length) return;

    $.getJSON($card.data('url')).done(function (res) {
        if (!res || res.success === false) {
            $card.html('<div class="list-group-item text-muted small">Could not load your fasts.</div>');
            return;
        }
        glFastSetClock(res.serverNowUtc);

        var active = (res.rows || []).filter(function (f) { return f.IsActive; }).slice(0, 3);
        if (!active.length) {
            $card.html(
                '<div class="list-group-item border-0"><div class="empty-state py-4">' +
                '<div class="empty-state-icon"><i class="fa-solid fa-hourglass-half"></i></div>' +
                '<h6>No fast running</h6><div class="small mb-2">Start a timer and see which phase you\'re in, hour by hour.</div>' +
                '<a class="btn btn-primary btn-sm" href="' + $card.data('page-url') + '"><i class="fa-solid fa-play me-1"></i>Start a fast</a>' +
                '</div></div>');
            return;
        }

        $card.html(active.map(function (f) { return glFastMiniHtml(f, $card.data('page-url')); }).join(''));
        glFastStartTicking(active);
    }).fail(function () {
        $card.html('<div class="list-group-item text-muted small">Could not load your fasts.</div>');
    });
});
