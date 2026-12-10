/*
 * Goals: the goals page, the add-goal form and the goals card on the dashboard.
 * Progress, pace and achieved dates are worked out on the server (GoalProgress.cs).
 */

// "2026-12-08" -> local Date (no time zone shift)
function glIsoDate(iso) {
    var m = /^(\d{4})-(\d{2})-(\d{2})/.exec(iso || '');
    return m ? new Date(+m[1], +m[2] - 1, +m[3]) : null;
}

function glKg(value) {
    return value == null ? '' : glNumber(value) + ' kg';
}

function glGoalDeadline(g) {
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
    var esc = GL.escapeHtml;
    var footLeft = g.StartValue != null ? 'Started at ' + glGoalStart(g) : 'Target ' + glKg(g.TargetWeight);
    var footRight = g.NeededPerWeek != null && g.NeededPerWeek > 0
        ? 'Needs ~' + glNumber(g.NeededPerWeek) + ' kg a week'
        : (g.StartValue != null ? 'Target ' + glKg(g.TargetWeight) : '');

    var actions = g.IsBodyweight
        ? '<button type="button" class="btn btn-sm btn-light mt-3 w-100" data-goal-open="' + esc(g.UniqueId) + '"><i class="fa-solid fa-weight-scale me-1 text-primary"></i>Log a weigh-in</button>'
        : '';

    return '<div class="col-12 col-md-6 col-xl-4">' +
        '<div class="card goal-card h-100" data-goal="' + esc(g.UniqueId) + '" tabindex="0" role="button" aria-label="Open goal ' + esc(g.Title) + '">' +
        '  <div class="card-body d-flex flex-column">' +
        '    <div class="d-flex align-items-start gap-3 mb-3">' +
        '      <span class="gl-list-icon"><i class="fa-solid ' + (g.IsBodyweight ? 'fa-weight-scale' : 'fa-dumbbell') + '"></i></span>' +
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
    var esc = GL.escapeHtml;
    return '<a href="#" class="list-group-item list-group-item-action d-flex align-items-center gap-3" data-goal="' + esc(g.UniqueId) + '">' +
        '  <span class="gl-list-icon goal-achieved-icon"><i class="fa-solid fa-trophy"></i></span>' +
        '  <span class="flex-grow-1 min-w-0">' +
        '    <span class="d-block fw-semibold text-truncate">' + esc(g.Title) + '</span>' +
        '    <span class="d-block small text-muted">' + esc(g.StatusText) + '</span>' +
        '  </span>' +
        '  <span class="small text-muted text-end">' + (g.CurrentValue != null ? (g.IsBodyweight ? 'Now ' + esc(glKg(g.CurrentValue)) : 'Best ' + esc(glGoalBest(g))) : '') + '</span>' +
        '</a>';
}

// Small version for the dashboard
function glGoalMiniHtml(g, detailsUrl) {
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
        return $modal.find('input[name="GoalType"]:checked').val();
    }

    function preview() {
        var text;
        if (type() === 'Bodyweight') {
            var from = parseFloat($modal.find('#goalStartWeight').val());
            var to = parseFloat($modal.find('#goalTargetBodyweight').val());
            text = to ? 'Reach ' + glKg(to) + ' bodyweight' + (from ? ' (' + (to < from ? 'lose ' : 'gain ') + glKg(Math.abs(to - from)) + ')' : '') : '';
        } else {
            var ex = $modal.find('#goalExercise').val();
            var sets = parseInt($modal.find('#goalSets').val(), 10) || 1;
            var reps = parseInt($modal.find('#goalReps').val(), 10) || 1;
            var w = parseFloat($modal.find('#goalWeight').val());
            if (ex && w) {
                text = sets <= 1 && reps <= 1 ? ex + ' ' + glKg(w)
                    : sets <= 1 ? ex + ' ' + glKg(w) + ' \u00d7 ' + reps
                    : ex + ' ' + sets + '\u00d7' + reps + ' at ' + glKg(w);
            }
        }
        var date = glIsoDate($modal.find('#goalTargetDate').val());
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
        preview();
    }

    $modal.on('change', 'input[name="GoalType"]', switchType);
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
