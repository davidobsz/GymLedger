/*
 * Dashboard (Home/Index): stats, recent sessions, most trained exercises and the getting-started steps.
 * Uses the same JSON endpoints as the Exercises and Sessions tables.
 */
$(function () {
    var $dash = $('#dashboard');
    if (!$dash.length) return;

    var esc = GL.escapeHtml;

    function emptyItem(icon, title, text) {
        return '<div class="list-group-item border-0"><div class="empty-state py-4">' +
            '<div class="empty-state-icon"><i class="fa-solid ' + icon + '"></i></div>' +
            '<h6>' + esc(title) + '</h6><div class="small">' + esc(text) + '</div></div></div>';
    }

    function errorItem() {
        return '<div class="list-group-item text-center text-muted py-4">Could not load this right now. Please refresh the page.</div>';
    }

    $.when(
        $.getJSON($dash.data('exercises-url')),
        $.getJSON($dash.data('sessions-url'))
    ).done(function (exRes, seRes) {
        var exercises = (exRes[0] && exRes[0].rows) || [];
        var sessions = (seRes[0] && seRes[0].rows) || [];

        // Newest first
        sessions.forEach(function (s) { s._date = glParseDate(s.DateAsString); });
        sessions.sort(function (a, b) { return (b._date ? b._date.getTime() : 0) - (a._date ? a._date.getTime() : 0); });

        // Stats
        var weekAgo = new Date();
        weekAgo.setHours(0, 0, 0, 0);
        weekAgo.setDate(weekAgo.getDate() - 6);
        var lastWeek = sessions.filter(function (s) { return s._date && s._date >= weekAgo; }).length;
        var volume = sessions.reduce(function (sum, s) { return sum + glSessionVolume(s); }, 0);

        $('#statExercises').text(exercises.length);
        $('#statSessions').text(sessions.length);
        $('#statWeek').text(lastWeek + (lastWeek === 1 ? ' session' : ' sessions'));
        $('#statVolume').text(volume >= 10000 ? glNumber(volume / 1000) + ' t' : glNumber(volume) + ' kg');

        // Recent sessions
        var $recent = $('#recentSessions').empty();
        if (!sessions.length) {
            $recent.html(emptyItem('fa-dumbbell', 'No sessions yet', 'Use "Log a session" above to record your first workout.'));
        } else {
            sessions.slice(0, 6).forEach(function (s) {
                var top = glTopSet(s);
                $recent.append(
                    '<a href="#" class="list-group-item list-group-item-action d-flex align-items-center gap-3" data-session="' + esc(s.UniqueId) + '">' +
                    '  <span class="gl-list-icon"><i class="fa-solid fa-dumbbell"></i></span>' +
                    '  <span class="flex-grow-1 min-w-0">' +
                    '    <span class="d-block fw-semibold text-truncate">' + esc(s.Exercise) + '</span>' +
                    '    <span class="d-block small text-muted">' + esc(glFormatDate(s._date)) + ' \u00b7 ' + s.NumOfSets + (s.NumOfSets === 1 ? ' set' : ' sets') +
                    (top ? ' \u00b7 top set ' + glNumber(top.Weight) + ' kg \u00d7 ' + top.Reps : '') + '</span>' +
                    '  </span>' +
                    '  <span class="text-end small"><span class="fw-semibold">' + glNumber(glSessionVolume(s)) + ' kg</span><br><span class="text-muted">volume</span></span>' +
                    '</a>');
            });
        }

        // Most trained exercises
        var counts = {};
        sessions.forEach(function (s) { counts[s.Exercise] = (counts[s.Exercise] || 0) + 1; });
        var ranked = exercises.slice().sort(function (a, b) {
            return (counts[b.Name] || 0) - (counts[a.Name] || 0) || String(a.Name).localeCompare(b.Name);
        }).slice(0, 5);

        var $top = $('#topExercises').empty();
        if (!ranked.length) {
            $top.html(emptyItem('fa-list-check', 'No exercises yet', 'Add the lifts you train to start tracking them.'));
        } else {
            ranked.forEach(function (e) {
                var n = counts[e.Name] || 0;
                $top.append(
                    '<a class="list-group-item list-group-item-action d-flex justify-content-between align-items-center" href="' +
                    $dash.data('exercise-url') + '?uniqueId=' + encodeURIComponent(e.UniqueId) + '">' +
                    '  <span class="fw-semibold text-truncate me-2">' + esc(e.Name) + '</span>' +
                    '  <span class="gl-pill">' + n + (n === 1 ? ' session' : ' sessions') + '</span>' +
                    '</a>');
            });
        }

        // Getting started: shown until an exercise has two sessions
        var hasRepeat = Object.keys(counts).some(function (k) { return counts[k] >= 2; });
        $('#stepExercise').toggleClass('done', exercises.length > 0);
        $('#stepSession').toggleClass('done', sessions.length > 0);
        $('#stepProgress').toggleClass('done', hasRepeat);
        $('#gettingStarted').toggleClass('d-none', exercises.length > 0 && hasRepeat);
        $('#gettingStarted .gl-steps li.done .gl-step-dot').html('<i class="fa-solid fa-check"></i>');
    }).fail(function () {
        $('#recentSessions, #topExercises').html(errorItem());
    });

    // Goals: the three closest active goals
    var $goals = $('#dashboardGoals');
    $.getJSON($goals.data('url')).done(function (res) {
        var active = ((res && res.rows) || []).filter(function (g) { return !g.IsAchieved; }).slice(0, 3);
        if (!active.length) {
            $goals.html(
                '<div class="list-group-item border-0"><div class="empty-state py-4">' +
                '<div class="empty-state-icon"><i class="fa-solid fa-bullseye"></i></div>' +
                '<h6>No goals in progress</h6><div class="small mb-2">Set a target like Bench 100 kg and track it here.</div>' +
                '<a class="btn btn-primary btn-sm" href="' + $goals.data('goals-url') + '"><i class="fa-solid fa-plus me-1"></i>Set a goal</a>' +
                '</div></div>');
            return;
        }
        $goals.html(active.map(function (g) { return glGoalMiniHtml(g, $goals.data('goals-url')); }).join(''));
    }).fail(function () {
        $goals.html(errorItem());
    });

    $(document).on('click', '#recentSessions [data-session]', function (e) {
        e.preventDefault();
        glOpenSession($(this).data('session'));
    });
});
