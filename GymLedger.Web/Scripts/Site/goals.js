/*
 * Goals: the goals page, the add-goal form and the goals card on the dashboard.
 * Progress, pace and achieved dates are worked out on the server (GoalProgress.cs).
 */

// "2026-12-08" -> local Date (no time zone shift)
function glIsoDate(iso) {
    var m = /^(\d{4})-(\d{2})-(\d{2})/.exec(iso || '');
    return m ? new Date(+m[1], +m[2] - 1, +m[3]) : null;
}

// A kg value in the chosen unit (kg or lb, prefs.js)
function glKg(value) {
    return value == null ? '' : glWeight(value);
}

// A copy of a goal with the server's "100 kg" texts in the chosen unit (cardio goals have no weights)
function glGoalForDisplay(g) {
    if (!g || g.IsCardio || !glIsLb()) return g;
    var copy = $.extend({}, g);
    copy.Title = glKgText(g.Title);
    copy.CurrentText = glKgText(g.CurrentText);
    copy.StartText = glKgText(g.StartText);
    if (g.Calories) copy.Calories = $.extend({}, g.Calories, { Summary: glKgText(g.Calories.Summary), Warning: glKgText(g.Calories.Warning) });
    return copy;
}

function glGoalDeadline(g) {
    if (g.IsHabit) return g.GoalType === 'Steps' || g.GoalType === 5 ? 'Every day, averaged over a week' : 'Every week';
    if (!g.TargetDateIso) return 'No target date';
    var text = 'By ' + glFormatDate(glIsoDate(g.TargetDateIso));
    if (g.DaysLeft == null || g.IsAchieved) return text;
    if (g.DaysLeft > 1) return text + ' \u00b7 ' + g.DaysLeft + ' days left';
    if (g.DaysLeft === 1) return text + ' \u00b7 1 day left';
    if (g.DaysLeft === 0) return text + ' \u00b7 today';
    return text;
}

function glGoalStatus(g) {
    return '<span class="goal-status goal-status-' + GL.escapeHtml(g.Status) + '">' + GL.escapeHtml(g.StatusText) + '</span>';
}

function glGoalProgressBar(g) {
    return '<div class="progress goal-progress" role="progressbar" aria-valuenow="' + g.Progress + '" aria-valuemin="0" aria-valuemax="100" aria-label="Goal progress">' +
        '<div class="progress-bar' + (g.IsAchieved ? ' bg-success' : '') + '" style="width:' + g.Progress + '%"></div></div>';
}

function glGoalCurrentText(g) {
    if (g.IsCardio) {
        var label = g.IsHabit ? '' : 'Best ';
        return label + '<strong>' + GL.escapeHtml(g.CurrentText || (g.IsHabit ? '0' : 'none yet')) + '</strong>';
    }
    if (g.IsBodyweight) {
        var weighed = g.CurrentValueDateIso ? ' <span class="text-muted">(' + glFormatDate(glIsoDate(g.CurrentValueDateIso)) + ')</span>' : '';
        return 'Now <strong>' + glKg(g.CurrentValue) + '</strong>' + weighed;
    }
    return g.CurrentValue == null
        ? 'Best <strong>none yet</strong>'
        : 'Best <strong>' + GL.escapeHtml(glGoalBest(g)) + '</strong>';
}

// Lift goals: the actual set (e.g. "100 kg x 6"), falling back to the kg value
function glGoalBest(g) {
    return g.CurrentText || glKg(g.CurrentValue);
}

function glGoalStart(g) {
    return g.StartText || glKg(g.StartValue);
}

function glGoalCardHtml(g) {
    g = glGoalForDisplay(g);
    var esc = GL.escapeHtml;
    var footLeft = g.IsCardio ? (g.StartText || '')
        : g.StartValue != null ? 'Started at ' + glGoalStart(g) : 'Target ' + glKg(g.TargetWeight);
    var footRight = g.IsCardio ? (g.NeededText || 'Target ' + g.TargetText)
        : g.NeededPerWeek != null && g.NeededPerWeek > 0
            ? 'Needs ~' + glKg(g.NeededPerWeek) + ' a week'
            : (g.StartValue != null ? 'Target ' + glKg(g.TargetWeight) : '');

    var actions = g.IsBodyweight
        ? '<button type="button" class="btn btn-sm btn-light mt-3 w-100" data-goal-open="' + esc(g.UniqueId) + '"><i class="fa-solid fa-weight-scale me-1 text-primary"></i>Log a weigh-in</button>'
        : '';

    return '<div class="col-12 col-md-6 col-xl-4">' +
        '<div class="card goal-card h-100" data-goal="' + esc(g.UniqueId) + '" tabindex="0" role="button" aria-label="Open goal ' + esc(g.Title) + '">' +
        '  <div class="card-body d-flex flex-column">' +
        '    <div class="d-flex align-items-start gap-3 mb-3">' +
        '      <span class="gl-list-icon"><i class="fa-solid ' + esc(g.Icon || (g.IsBodyweight ? 'fa-weight-scale' : 'fa-dumbbell')) + '"></i></span>' +
        '      <div class="min-w-0 flex-grow-1">' +
        '        <div class="fw-semibold goal-title">' + esc(g.Title) + '</div>' +
        '        <div class="small text-muted">' + esc(glGoalDeadline(g)) + '</div>' +
        '      </div>' +
        '    </div>' +
        '    <div class="mt-auto">' +
        '      <div class="d-flex justify-content-between align-items-end small mb-1">' +
        '        <span>' + glGoalCurrentText(g) + '</span><span class="fw-semibold">' + g.Progress + '%</span>' +
        '      </div>' +
        glGoalProgressBar(g) +
        '      <div class="d-flex justify-content-between align-items-center small text-muted mt-2 gap-2">' +
        '        <span>' + esc(footLeft) + '</span><span class="text-end">' + esc(footRight) + '</span>' +
        '      </div>' +
        '      <div class="mt-2">' + glGoalStatus(g) + '</div>' + glGoalCaloriesHtml(g) + actions +
        '    </div>' +
        '  </div>' +
        '</div>' +
        '</div>';
}

function glGoalAchievedHtml(g) {
    g = glGoalForDisplay(g);
    var esc = GL.escapeHtml;
    return '<a href="#" class="list-group-item list-group-item-action d-flex align-items-center gap-3" data-goal="' + esc(g.UniqueId) + '">' +
        '  <span class="gl-list-icon goal-achieved-icon"><i class="fa-solid fa-trophy"></i></span>' +
        '  <span class="flex-grow-1 min-w-0">' +
        '    <span class="d-block fw-semibold text-truncate">' + esc(g.Title) + '</span>' +
        '    <span class="d-block small text-muted">' + esc(g.StatusText) + '</span>' +
        '  </span>' +
        '  <span class="small text-muted text-end">' + (g.CurrentValue != null ? (g.IsBodyweight ? 'Now ' + esc(glKg(g.CurrentValue)) : 'Best ' + esc(g.IsCardio ? g.CurrentText : glGoalBest(g))) : '') + '</span>' +
        '</a>';
}

// Small version for the dashboard
function glGoalMiniHtml(g, detailsUrl) {
    g = glGoalForDisplay(g);
    var esc = GL.escapeHtml;
    return '<a class="list-group-item list-group-item-action" href="' + detailsUrl + '">' +
        '  <div class="d-flex justify-content-between align-items-center gap-2 mb-1">' +
        '    <span class="fw-semibold text-truncate">' + esc(g.Title) + '</span>' +
        '    <span class="small fw-semibold">' + g.Progress + '%</span>' +
        '  </div>' +
        glGoalProgressBar(g) +
        '  <div class="d-flex flex-wrap justify-content-between align-items-center small text-muted mt-1 gap-1">' +
        '    <span>' + esc(glGoalDeadline(g)) + '</span>' + glGoalStatus(g) +
        '  </div>' +
        '</a>';
}

function glOpenGoal(uniqueId) {
    glLoadModal($('#goalsPage').data('details-url'), { uniqueId: uniqueId }, 'goalDetailModal', 'Could not load this goal.');
}

// ---------------------------------------------------------------------------
// Goals page
// ---------------------------------------------------------------------------
$(function () {
    var $page = $('#goalsPage');
    if (!$page.length) return;

    $.getJSON($page.data('url')).done(function (res) {
        $('#goalsLoading').addClass('d-none');

        if (!res || res.success === false) {
            $('#goalsLoading').removeClass('d-none').text((res && res.responseText) || 'Could not load your goals. Please refresh the page.');
            return;
        }

        var goals = res.rows || [];
        var active = goals.filter(function (g) { return !g.IsAchieved; });
        var achieved = goals.filter(function (g) { return g.IsAchieved; });

        $('#goalsEmpty').toggleClass('d-none', goals.length > 0);

        $('#activeGoalsSection').toggleClass('d-none', !active.length);
        $('#activeGoalsCount').text(active.length);
        $('#activeGoals').html(active.map(glGoalCardHtml).join(''));

        $('#achievedGoalsSection').toggleClass('d-none', !achieved.length);
        $('#achievedGoalsCount').text(achieved.length);
        $('#achievedGoals').html(achieved.map(glGoalAchievedHtml).join(''));
    }).fail(function () {
        $('#goalsLoading').text('Could not load your goals. Please refresh the page.');
    });

    $page.on('click', '[data-goal], [data-goal-open]', function (e) {
        e.preventDefault();
        e.stopPropagation();
        glOpenGoal($(this).data('goal') || $(this).data('goal-open'));
    });

    $page.on('keydown', '.goal-card', function (e) {
        if (e.key === 'Enter' || e.key === ' ') {
            e.preventDefault();
            glOpenGoal($(this).data('goal'));
        }
    });
});

$(document).on('click', '#addGoal', function (e) {
    e.preventDefault();
    var url = $('#goalsPage').data('add-url') || $(this).data('url');
    glLoadModal(url, null, 'addGoalModal', 'Could not load the goal form.', null, glSetupAddGoal);
});

// ---------------------------------------------------------------------------
// Add-goal form: switch between lift and bodyweight, and show what the goal will read as
// ---------------------------------------------------------------------------
function glSetupAddGoal($modal) {
    function type() {
        return $modal.find('input[name="GoalKind"]:checked').val();
    }

    function cardioKind() {
        return $modal.find('#goalCardioKind').val();
    }

    // Cardio: show the fields for the chosen kind of goal (disabled inputs aren't sent)
    function switchCardio() {
        var cardio = type() === 'Cardio';
        var kind = cardioKind();
        $modal.find('[data-cardio-goal]').each(function () {
            var on = cardio && (' ' + $(this).data('cardio-goal') + ' ').indexOf(' ' + kind + ' ') >= 0;
            $(this).toggleClass('d-none', !on).find('input, select').addBack('input, select').prop('disabled', !on);
        });

        // Time goals need a kind with best-time distances; distance goals can't be on the elliptical
        var $type = $modal.find('#goalCardioType');
        $type.find('[data-any]').prop('hidden', kind === 'CardioTime');
        $type.find('[data-no-distance]').prop('hidden', kind !== 'CardioSessions');
        $type.find('[data-no-distance-goal]').prop('hidden', kind === 'CardioTime');
        if ($type.find('option:selected').prop('hidden')) $type.val(kind === 'CardioTime' ? 'Run' : '');

        var t = $type.val() || 'Run';
        var $dist = $modal.find('#goalDistance');
        $dist.find('option').each(function () {
            $(this).prop('hidden', (' ' + $(this).data('for') + ' ').indexOf(' ' + t + ' ') < 0);
        });
        if ($dist.find('option:selected').prop('hidden')) $dist.val($dist.find('option:not([hidden])').first().val());

        // Habits repeat every week, so there's no target date
        var habit = cardio && kind !== 'CardioTime';
        $modal.find('#goalTargetDateField').toggleClass('d-none', habit).find('input').prop('disabled', habit);
    }

    function cardioPreview() {
        var kind = cardioKind();
        var $type = $modal.find('#goalCardioType');
        var label = $type.val() ? $type.find('option:selected').text() : '';
        if (kind === 'CardioSessions') {
            var n = parseInt($modal.find('#goalSessions').val(), 10);
            return n ? (label || 'Cardio') + ' ' + (n === 1 ? 'once' : n === 2 ? 'twice' : n + ' times') + ' a week' : '';
        }
        if (kind === 'CardioDistance') {
            var km = parseFloat($modal.find('#goalWeeklyKm').val());
            return km ? (label ? label + ' ' + glNumber(km) + ' km a week' : glNumber(km) + ' km of cardio a week') : '';
        }
        if (kind === 'Steps') {
            var steps = parseInt($modal.find('#goalSteps').val(), 10);
            return steps ? steps.toLocaleString() + ' steps a day' : '';
        }
        var secs = (parseInt($modal.find('#goalTimeHours').val(), 10) || 0) * 3600 +
            (parseInt($modal.find('#goalTimeMinutes').val(), 10) || 0) * 60 +
            (parseInt($modal.find('#goalTimeSeconds').val(), 10) || 0);
        var dist = $modal.find('#goalDistance option:selected').text();
        return secs ? (label && label !== 'Run' ? label + ' ' : '') + dist + ' in ' + glCardioClock(secs) : '';
    }

    function preview() {
        var text;
        if (type() === 'Cardio') {
            text = cardioPreview();
        } else if (type() === 'Bodyweight') {
            var from = parseFloat($modal.find('#goalStartWeight').val());
            var to = parseFloat($modal.find('#goalTargetBodyweight').val());
            // Typed values are already in the chosen unit
            text = to ? 'Reach ' + glUnitText(to) + ' bodyweight' + (from ? ' (' + (to < from ? 'lose ' : 'gain ') + glUnitText(Math.abs(to - from)) + ')' : '') : '';
        } else {
            var ex = $modal.find('#goalExercise').val();
            var sets = parseInt($modal.find('#goalSets').val(), 10) || 1;
            var reps = parseInt($modal.find('#goalReps').val(), 10) || 1;
            var w = parseFloat($modal.find('#goalWeight').val());
            if (ex && w) {
                text = sets <= 1 && reps <= 1 ? ex + ' ' + glUnitText(w)
                    : sets <= 1 ? ex + ' ' + glUnitText(w) + ' \u00d7 ' + reps
                    : ex + ' ' + sets + '\u00d7' + reps + ' at ' + glUnitText(w);
            }
        }
        var $date = $modal.find('#goalTargetDate');
        var date = $date.prop('disabled') ? null : glIsoDate($date.val());
        $modal.find('#goalPreview').html(text
            ? '<i class="fa-solid fa-bullseye me-2"></i><span>Goal: <strong>' + GL.escapeHtml(text) + '</strong>' +
              (date ? ' by ' + GL.escapeHtml(glFormatDate(date)) : '') + '</span>'
            : '');
    }

    function switchType() {
        var t = type();
        $modal.find('.goal-fields').each(function () {
            var on = $(this).data('goal-type') === t;
            // Disabled fieldsets are left out of validation and of the submitted form
            $(this).toggleClass('d-none', !on).prop('disabled', !on);
        });
        switchCardio();
        preview();
    }

    $modal.on('change', 'input[name="GoalKind"]', switchType);
    $modal.on('change', '#goalCardioKind, #goalCardioType', function () { switchCardio(); preview(); });
    $modal.on('input change', 'input, select', preview);
    switchType();
}

// Show yyyy-MM-dd dates as "8 Dec 2026", in modals and on pages (e.g. My stats)
function glFormatIsoDates($root) {
    $root.find('[data-iso-date]').each(function () {
        var d = glIsoDate(String($(this).data('iso-date')));
        if (d) $(this).text(glFormatDate(d));
    });
}
$(document).on('show.bs.modal', '.modal', function () { glFormatIsoDates($(this)); });
$(function () { glFormatIsoDates($('main')); });

// Calorie estimate on a bodyweight goal (your own goals only; friends never get it)
function glGoalCaloriesHtml(g) {
    var c = g.Calories;
    if (!c) return '';
    var esc = GL.escapeHtml;
    if (!c.Available) {
        return '<div class="goal-calories mt-2"><i class="fa-solid fa-utensils me-1"></i>' + esc(c.MissingText || '') + '</div>';
    }
    var head = c.TargetKcal != null
        ? '<span class="goal-calories-value">~' + glNumber(c.TargetKcal) + ' kcal</span> a day'
        : '<span class="goal-calories-value">~' + glNumber(c.MaintenanceKcal) + ' kcal</span> a day to maintain';
    return '<div class="goal-calories mt-2" title="' + esc(c.Summary || '') + '">' +
        '<i class="fa-solid fa-utensils me-1"></i>' + head +
        ' <span class="text-muted">(estimate)</span>' +
        (c.Warning ? '<div class="goal-calories-warning"><i class="fa-solid fa-triangle-exclamation me-1"></i>' + esc(c.Warning) + '</div>' : '') +
        '</div>';
}
