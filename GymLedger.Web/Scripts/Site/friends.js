/*
 * Friends: requests, sharing settings, leaderboards, strength head to head and the
 * "you vs a friend" comparison. The server only sends what each friend shares
 * (FriendStats.cs); a missing section here means "not shared".
 * Uses helpers from site.js, goals.js and fasting.js.
 */

// Hours of a running fast so far
function glFriendRunningHours(fast) {
    return Math.max(0, glFastNow() - Date.parse(fast.StartUtc)) / 3600000;
}

function glFriendFastHours(p) {
    if (!p.Fasting) return null;
    var running = 0;
    $.each(p.Fasting.Running || [], function (i, f) { running += glFriendRunningHours(f); });
    return p.Fasting.Hours30Days + running;
}

function glFriendLongestFast(p) {
    if (!p.Fasting) return null;
    var longest = p.Fasting.LongestHours30Days || 0;
    $.each(p.Fasting.Running || [], function (i, f) { longest = Math.max(longest, glFriendRunningHours(f)); });
    return longest;
}

function glPlural(n, one, many) {
    return n + ' ' + (n === 1 ? one : many);
}

// The things people compete on. value() returns null when the person doesn't share it.
var GL_FRIEND_BOARDS = [
    { key: 'week', title: 'Sessions, last 7 days', icon: 'fa-calendar-week', shared: 'activity',
      value: function (p) { return p.Activity ? p.Activity.SessionsThisWeek : null; },
      text: function (v) { return glPlural(v, 'session', 'sessions'); } },
    { key: 'streak', title: 'Training streak', icon: 'fa-fire-flame-curved', shared: 'activity',
      value: function (p) { return p.Activity ? p.Activity.StreakWeeks : null; },
      text: function (v) { return glPlural(v, 'week', 'weeks'); } },
    { key: 'volume', title: 'Volume, last 30 days', icon: 'fa-weight-hanging', shared: 'activity',
      value: function (p) { return p.Activity ? p.Activity.Volume30Days : null; },
      text: function (v) { return glNumber(Math.round(glToUnit(v))) + ' ' + glUnit(); } },
    { key: 'goals', title: 'Goals achieved', icon: 'fa-trophy', shared: 'goals',
      value: function (p) { return p.Goals ? p.Goals.Achieved : null; },
      text: function (v) { return glPlural(v, 'goal', 'goals'); } },
    { key: 'fastHours', title: 'Hours fasted, last 30 days', icon: 'fa-hourglass-half', shared: 'fasting',
      value: glFriendFastHours,
      text: function (v) { return glNumber(v) + 'h'; } },
    { key: 'longestFast', title: 'Longest fast, last 30 days', icon: 'fa-stopwatch', shared: 'fasting',
      value: glFriendLongestFast,
      text: function (v) { return glFastDuration(v * 3600000); } },
    { key: 'cardioKm', title: 'Cardio distance, last 30 days', icon: 'fa-route', shared: 'cardio',
      value: function (p) { return p.Cardio ? p.Cardio.DistanceKm30Days : null; },
      text: function (v) { return glNumber(v) + ' km'; } },
    // Lower is better: the fastest time wins
    { key: 'best5k', title: 'Fastest 5K', icon: 'fa-stopwatch-20', shared: 'cardio', lower: true,
      shares: function (p) { return !!p.Cardio; },
      value: function (p) { return p.Cardio && p.Cardio.Best5kSeconds ? p.Cardio.Best5kSeconds : null; },
      text: function (v) { return glCardioClock(v); } }
];

var glFriendsData = null;

function glFriendAvatar(name, isMe) {
    return '<span class="gl-avatar friend-avatar' + (isMe ? ' friend-avatar-me' : '') + '">' + GL.escapeHtml((name || '?').substring(0, 1)) + '</span>';
}

function glFriendName(p) {
    return p.IsMe ? 'You' : p.Username;
}

function glRankIcon(rank) {
    if (rank === 1) return '<span class="friend-rank friend-rank-1" title="1st"><i class="fa-solid fa-crown"></i></span>';
    if (rank === 2) return '<span class="friend-rank friend-rank-2" title="2nd">2</span>';
    if (rank === 3) return '<span class="friend-rank friend-rank-3" title="3rd">3</span>';
    return '<span class="friend-rank">' + rank + '</span>';
}

// Sorted rows with shared ranks for ties: [{ person, value, rank }]
function glFriendRank(people, valueFn, lower) {
    var rows = people.map(function (p) { return { person: p, value: valueFn(p) }; })
        .filter(function (r) { return r.value != null; })
        .sort(function (a, b) { return lower ? a.value - b.value : b.value - a.value; });
    var rank = 0, last = null;
    $.each(rows, function (i, r) {
        if (last === null || (lower ? r.value > last : r.value < last)) { rank = i + 1; last = r.value; }
        r.rank = rank;
    });
    return rows;
}

function glFriendBoardHtml(board, people) {
    var esc = GL.escapeHtml;
    var rows = glFriendRank(people, board.value, board.lower);
    // shares() tells "doesn't share" apart from "shares but has none yet" (no 5K run)
    var hidden = board.shares
        ? people.filter(function (p) { return !board.shares(p); }).length
        : people.length - rows.length;
    var anyone = rows.some(function (r) { return r.value > 0; });

    var body = hidden === people.length
        ? '<div class="small text-muted py-2">No one is sharing this yet.</div>'
        : !anyone
            ? '<div class="small text-muted py-2">No one has any yet. Be the first!</div>'
            : rows.slice(0, 5).map(function (r) {
                return '<div class="friend-board-row' + (r.person.IsMe ? ' is-me' : '') + '">' +
                    glRankIcon(r.rank) +
                    '<span class="flex-grow-1 text-truncate">' + esc(glFriendName(r.person)) + '</span>' +
                    '<span class="fw-semibold text-nowrap">' + esc(board.text(r.value)) + '</span>' +
                    '</div>';
            }).join('');

    var me = rows.filter(function (r) { return r.person.IsMe; })[0];
    var footer = [];
    if (me && rows.length > 5 && me.rank > 5) footer.push('You: ' + me.rank + ' of ' + rows.length);
    if (hidden > 0) footer.push(glPlural(hidden, 'friend doesn\'t', 'friends don\'t') + ' share this');

    return '<div class="col-12 col-md-6">' +
        '<div class="card friend-board h-100"><div class="card-body">' +
        '  <div class="d-flex align-items-center gap-2 mb-2"><i class="fa-solid ' + board.icon + ' text-primary"></i><span class="fw-semibold">' + esc(board.title) + '</span></div>' +
        body +
        (footer.length ? '<div class="small text-muted mt-2">' + esc(footer.join(' · ')) + '</div>' : '') +
        '</div></div></div>';
}

// Lifts matched by name across everyone who shares strength: [{ name, cells: { username: lift } }]
function glFriendCommonLifts(people) {
    var map = {};
    $.each(people, function (i, p) {
        $.each(p.Lifts || [], function (j, lift) {
            var key = $.trim(lift.Exercise).toLowerCase();
            if (!map[key]) map[key] = { name: lift.Exercise, cells: {}, count: 0 };
            if (!map[key].cells[p.Username]) map[key].count++;
            map[key].cells[p.Username] = lift;
        });
    });
    return Object.keys(map).map(function (k) { return map[k]; })
        .filter(function (row) { return row.count >= 2; })
        .sort(function (a, b) { return b.count - a.count || a.name.localeCompare(b.name); });
}

function glFriendLiftsHtml(people) {
    var esc = GL.escapeHtml;
    var sharing = people.filter(function (p) { return p.Lifts; });
    var rows = glFriendCommonLifts(sharing);

    if (sharing.length < 2) {
        return '<div class="small text-muted pb-2">None of your friends share their strength yet.</div>';
    }
    if (!rows.length) {
        return '<div class="small text-muted pb-2">No lifts in common yet. Lifts are matched by name, so use the same names as your friends, like "Bench Press" or "Squat".</div>';
    }

    var head = '<tr><th>Lift</th>' + sharing.map(function (p) {
        return '<th class="text-end' + (p.IsMe ? ' is-me' : '') + '">' + esc(glFriendName(p)) + '</th>';
    }).join('') + '</tr>';

    var body = rows.map(function (row) {
        var best = 0;
        $.each(row.cells, function (name, lift) { best = Math.max(best, lift.EstimatedMax); });
        return '<tr><td class="fw-semibold">' + esc(row.name) + '</td>' + sharing.map(function (p) {
            var lift = row.cells[p.Username];
            if (!lift) return '<td class="text-end text-muted">&ndash;</td>';
            var top = lift.EstimatedMax === best;
            return '<td class="text-end' + (p.IsMe ? ' is-me' : '') + '">' +
                (top ? '<i class="fa-solid fa-crown text-warning me-1" title="Strongest"></i>' : '') +
                '<span class="fw-semibold">' + esc(glWeight(lift.EstimatedMax)) + '</span>' +
                '<div class="small text-muted">' + esc(glKgText(lift.BestSet)) + '</div></td>';
        }).join('') + '</tr>';
    }).join('');

    return '<table class="table friend-lifts-table align-middle mb-0"><thead>' + head + '</thead><tbody>' + body + '</tbody></table>';
}

// One line about what a friend is up to right now
function glFriendStatusHtml(p) {
    var esc = GL.escapeHtml;
    if (p.Fasting && p.Fasting.Running && p.Fasting.Running.length) {
        var f = p.Fasting.Running[0];
        return '<i class="fa-solid fa-hourglass-half text-primary me-1"></i>Fasting for <span data-fast-since="' + esc(f.StartUtc) + '"></span>';
    }
    if (p.Activity && p.Activity.LastSessionIso) {
        var days = Math.round((glIsoDate(glTodayIso()) - glIsoDate(p.Activity.LastSessionIso)) / 86400000);
        var when = days <= 0 ? 'today' : days === 1 ? 'yesterday' : days + ' days ago';
        var streak = p.Activity.StreakWeeks > 1 ? ' · ' + p.Activity.StreakWeeks + ' week streak' : '';
        return '<i class="fa-solid fa-dumbbell text-primary me-1"></i>Trained ' + esc(when + streak);
    }
    if (p.Cardio && p.Cardio.Activities30Days > 0) {
        return '<i class="fa-solid fa-person-running text-primary me-1"></i>' +
            esc(glPlural(p.Cardio.Activities30Days, 'cardio activity', 'cardio activities') +
                (p.Cardio.DistanceKm30Days > 0 ? ' · ' + glNumber(p.Cardio.DistanceKm30Days) + ' km' : '') + ', last 30 days');
    }
    return '<span class="text-muted">Nothing shared yet</span>';
}

function glTodayIso() {
    var d = new Date(glFastNow());
    return d.getFullYear() + '-' + glPad(d.getMonth() + 1) + '-' + glPad(d.getDate());
}

function glFriendListHtml(friend, stats) {
    var esc = GL.escapeHtml;
    return '<a href="#" class="list-group-item list-group-item-action d-flex align-items-center gap-3" data-friend="' + esc(friend.Username) + '">' +
        glFriendAvatar(friend.Username) +
        '<span class="flex-grow-1 min-w-0">' +
        '  <span class="d-block fw-semibold text-truncate">' + esc(friend.Username) + '</span>' +
        '  <span class="d-block small text-truncate">' + (stats ? glFriendStatusHtml(stats) : '') + '</span>' +
        '</span>' +
        '<span class="btn btn-sm btn-light text-nowrap"><i class="fa-solid fa-scale-balanced me-1"></i>Compare</span>' +
        '</a>';
}

function glFriendRequestHtml(r, incoming) {
    var esc = GL.escapeHtml;
    var sent = r.SentIso ? glFormatDate(glIsoDate(r.SentIso)) : '';
    var buttons = incoming
        ? '<button type="button" class="btn btn-sm btn-primary" data-friend-respond="' + esc(r.UniqueId) + '" data-accept="true"><i class="fa-solid fa-check me-1"></i>Accept</button>' +
          '<button type="button" class="btn btn-sm btn-light" data-friend-respond="' + esc(r.UniqueId) + '" data-accept="false">Decline</button>' +
          '<button type="button" class="btn btn-sm btn-light text-danger" data-friend-block="' + esc(r.Username) + '" title="Block ' + esc(r.Username) + '" aria-label="Block ' + esc(r.Username) + '"><i class="fa-solid fa-ban"></i></button>'
        : '<button type="button" class="btn btn-sm btn-light" data-friend-cancel="' + esc(r.UniqueId) + '" data-name="' + esc(r.Username) + '">Cancel</button>';

    return '<div class="list-group-item d-flex flex-wrap align-items-center gap-3">' +
        glFriendAvatar(r.Username) +
        '<span class="flex-grow-1 min-w-0">' +
        '  <span class="d-block fw-semibold text-truncate">' + esc(r.Username) + '</span>' +
        '  <span class="d-block small text-muted">' + (incoming ? 'Wants to be your friend' : 'Waiting for them to accept') + (sent ? ' · ' + esc(sent) : '') + '</span>' +
        '</span>' +
        '<span class="d-flex gap-2">' + buttons + '</span>' +
        '</div>';
}

// ---------------------------------------------------------------------------
// You vs a friend
// ---------------------------------------------------------------------------
function glFriendCompare(username) {
    var data = glFriendsData;
    if (!data) {
        GL.toast('info', 'Still loading your friends. Try again in a moment.');
        return;
    }
    // Usernames are compared as text, case-insensitively, so names like "1234" or "Sam" vs "sam" still match
    var key = String(username == null ? '' : username).toLowerCase();
    function same(name) { return String(name == null ? '' : name).toLowerCase() === key; }
    var me = data.People.filter(function (p) { return p.IsMe; })[0];
    var them = data.People.filter(function (p) { return !p.IsMe && same(p.Username); })[0];
    var friend = data.Friends.filter(function (f) { return same(f.Username); })[0];
    if (!me || !them || !friend) {
        GL.toast('error', 'Could not load the comparison for ' + username + '. Please refresh the page.');
        return;
    }

    var esc = GL.escapeHtml;
    var wins = { me: 0, them: 0 };

    function cell(value, text, other, mine, lower) {
        var win = value != null && other != null && (lower ? value < other : value > other);
        if (win) wins[mine ? 'me' : 'them']++;
        return '<td class="text-end' + (win ? ' friend-win' : '') + '">' +
            (value == null ? '<span class="text-muted small">Not shared</span>' : (win ? '<i class="fa-solid fa-crown text-warning me-1"></i>' : '') + esc(text(value))) +
            '</td>';
    }

    var rows = GL_FRIEND_BOARDS.map(function (b) {
        var a = b.value(me), c = b.value(them);
        return '<tr><td>' + '<i class="fa-solid ' + b.icon + ' text-muted me-2"></i>' + esc(b.title) + '</td>' + cell(a, b.text, c, true, b.lower) + cell(c, b.text, a, false, b.lower) + '</tr>';
    }).join('');

    // Lifts both of you have
    var lifts = (me.Lifts && them.Lifts) ? glFriendCommonLifts([me, them]) : [];
    var liftRows = lifts.map(function (row) {
        var a = row.cells[me.Username], c = row.cells[them.Username];
        var max = Math.max(a.EstimatedMax, c.EstimatedMax) || 1;
        function bar(lift, other, mine) {
            var win = lift.EstimatedMax > other.EstimatedMax;
            if (win) wins[mine ? 'me' : 'them']++;
            return '<div class="friend-bar' + (mine ? ' is-me' : '') + (win ? ' is-win' : '') + '">' +
                '<span class="friend-bar-fill" style="width:' + Math.round(lift.EstimatedMax / max * 100) + '%"></span>' +
                '<span class="friend-bar-text">' + esc(glFriendName(mine ? me : them)) + ' · <strong>' + esc(glWeight(lift.EstimatedMax)) + '</strong> <span class="text-muted">(' + esc(glKgText(lift.BestSet)) + ')</span></span>' +
                '</div>';
        }
        return '<div class="mb-3"><div class="fw-semibold small mb-1">' + esc(row.name) + '</div>' + bar(a, c, true) + bar(c, a, false) + '</div>';
    }).join('');

    var liftsHtml = !me.Lifts || !them.Lifts
        ? '<div class="small text-muted">' + esc(them.Lifts ? 'You don\'t share your strength.' : them.Username + ' doesn\'t share their strength.') + '</div>'
        : liftRows || '<div class="small text-muted">No lifts in common yet. Lifts are matched by exercise name.</div>';

    function goalsHtml(p) {
        if (!p.Goals) return '<div class="small text-muted">Not shared</div>';
        if (!p.Goals.Active.length) return '<div class="small text-muted">No goals in progress</div>';
        return p.Goals.Active.slice(0, 4).map(function (g) {
            return '<div class="mb-2"><div class="d-flex justify-content-between small"><span class="text-truncate me-2">' + esc(glKgText(g.Title)) + '</span><span class="fw-semibold">' + g.Progress + '%</span></div>' +
                glGoalProgressBar({ Progress: g.Progress, IsAchieved: false }) + '</div>';
        }).join('');
    }

    function fastingHtml(p) {
        if (!p.Fasting) return '<div class="small text-muted">Not shared</div>';
        var running = (p.Fasting.Running || []).map(function (f) {
            return '<div class="small"><i class="fa-solid fa-hourglass-half text-primary me-1"></i>' + esc(glFastTitle(f)) + ': <strong data-fast-since="' + esc(f.StartUtc) + '"></strong></div>';
        }).join('');
        return (running || '<div class="small text-muted">Not fasting right now</div>') +
            '<div class="small text-muted mt-1">' + glPlural(p.Fasting.Completed30Days, 'fast', 'fasts') + ' completed in the last 30 days</div>';
    }

    var html =
        '<table class="table friend-compare-table align-middle mb-4"><thead><tr><th></th>' +
        '<th class="text-end">' + glFriendAvatar(me.Username, true) + ' You</th>' +
        '<th class="text-end">' + glFriendAvatar(them.Username) + ' ' + esc(them.Username) + '</th></tr></thead><tbody>' + rows + '</tbody></table>' +
        '<h6 class="fw-semibold mb-2"><i class="fa-solid fa-dumbbell text-primary me-2"></i>Strength</h6>' + liftsHtml +
        '<div class="row g-4 mt-1">' +
        '  <div class="col-md-6"><h6 class="fw-semibold mb-2"><i class="fa-solid fa-bullseye text-primary me-2"></i>Your goals</h6>' + goalsHtml(me) + '</div>' +
        '  <div class="col-md-6"><h6 class="fw-semibold mb-2"><i class="fa-solid fa-bullseye text-primary me-2"></i>' + esc(them.Username) + '\'s goals</h6>' + goalsHtml(them) + '</div>' +
        '  <div class="col-md-6"><h6 class="fw-semibold mb-2"><i class="fa-solid fa-hourglass-half text-primary me-2"></i>Your fasting</h6>' + fastingHtml(me) + '</div>' +
        '  <div class="col-md-6"><h6 class="fw-semibold mb-2"><i class="fa-solid fa-hourglass-half text-primary me-2"></i>' + esc(them.Username) + '\'s fasting</h6>' + fastingHtml(them) + '</div>' +
        '</div>' +
        '<div class="small text-muted mt-3">Friends since ' + esc(glFormatDate(glIsoDate(friend.SinceIso))) + '.</div>';

    var score = wins.me > wins.them ? 'You lead ' + wins.me + ' to ' + wins.them
        : wins.them > wins.me ? them.Username + ' leads ' + wins.them + ' to ' + wins.me
        : 'All square at ' + wins.me + ' each';

    var $modal = $('#friendCompareModal');
    $modal.find('#friendCompareModalLabel').text('You vs ' + them.Username);
    $modal.find('#friendCompareScore').text(score);
    $modal.find('#friendCompareBody').html(html);
    $modal.find('#friendRemove').data('friendship', friend.UniqueId).data('name', them.Username);
    $modal.find('#friendBlock').data('name', them.Username);
    glFriendTick();
    bootstrap.Modal.getOrCreateInstance($modal[0]).show();
}

// Live "fasting for" times anywhere on the page
function glFriendTick() {
    $('[data-fast-since]').each(function () {
        $(this).text(glFastDuration(glFastNow() - Date.parse($(this).data('fast-since'))));
    });
}

// Posts one of the small friend actions (accept, decline, cancel, remove) like any other form
function glFriendPost(url, fields, confirm) {
    var $form = $('<form method="post" class="d-none"></form>').attr('action', url).appendTo('body');
    $.each(fields, function (name, value) { $form.append($('<input type="hidden" />').attr('name', name).val(value)); });
    GL.submitForm($form, confirm ? { confirm: confirm } : {});
}

function glFriendBlockedHtml(b) {
    var esc = GL.escapeHtml;
    var since = b.SinceIso ? glFormatDate(glIsoDate(b.SinceIso)) : '';
    return '<div class="list-group-item d-flex align-items-center gap-3">' +
        glFriendAvatar(b.Username) +
        '<span class="flex-grow-1 min-w-0">' +
        '  <span class="d-block fw-semibold text-truncate">' + esc(b.Username) + '</span>' +
        (since ? '  <span class="d-block small text-muted">Blocked ' + esc(since) + '</span>' : '') +
        '</span>' +
        '<button type="button" class="btn btn-sm btn-light" data-friend-unblock="' + esc(b.Username) + '">Unblock</button>' +
        '</div>';
}

// ---------------------------------------------------------------------------
// Activity feed and kudos
// ---------------------------------------------------------------------------
var GL_KUDOS = {
    clap: { emoji: '👏', label: 'Clap' },
    muscle: { emoji: '💪', label: 'Strong' },
    fire: { emoji: '🔥', label: 'On fire' }
};

var GL_FEED_ICONS = {
    session: 'fa-dumbbell text-primary',
    pr: 'fa-trophy text-warning',
    goal: 'fa-bullseye text-success',
    fast: 'fa-hourglass-half text-primary',
    cardio: 'fa-person-running text-success'
};

var GL_FEED_PAGE = 15;
var glFeedItems = [];
var glFeedReactions = ['clap', 'muscle', 'fire'];
var glFeedShown = GL_FEED_PAGE;

// "Today", "Yesterday", "Mon 8 Dec" or "8 Dec 2025"
function glFeedWhen(iso) {
    if (!iso) return '';
    var d = iso.length > 10 ? new Date(Date.parse(iso)) : glIsoDate(iso);
    if (!d || isNaN(d.getTime())) return '';
    var today = glIsoDate(glTodayIso());
    var day = new Date(d.getFullYear(), d.getMonth(), d.getDate());
    var diff = Math.round((today - day) / 86400000);
    if (diff === 0) return 'Today';
    if (diff === 1) return 'Yesterday';
    if (diff > 1 && diff < 7) return day.toLocaleDateString(undefined, { weekday: 'long' });
    return glFormatDate(day);
}

function glFeedKudosHtml(item) {
    var esc = GL.escapeHtml;
    if (!item.SessionId && !item.GoalId) return ''; // sessions, PRs and achieved goals take kudos

    var counts = {};
    $.each(item.Kudos || [], function (i, k) { counts[k.Reaction] = k.Count; });

    if (item.IsMine) {
        // Your own session or goal: what friends left, and who (read only)
        var any = glFeedReactions.filter(function (r) { return counts[r]; });
        if (!any.length) return '';
        var who = (item.KudosFrom || []).join(', ');
        return '<div class="friend-kudos is-mine" title="' + esc(who ? 'From ' + who : '') + '">' +
            any.map(function (r) {
                return '<span class="friend-kudos-chip">' + GL_KUDOS[r].emoji + ' <span>' + counts[r] + '</span></span>';
            }).join('') +
            (who ? '<span class="small text-muted text-truncate">from ' + esc(who) + '</span>' : '') +
            '</div>';
    }

    return '<div class="friend-kudos" role="group" aria-label="Give kudos">' +
        glFeedReactions.map(function (r) {
            var on = item.MyReaction === r;
            var k = GL_KUDOS[r];
            return '<button type="button" class="friend-kudos-btn' + (on ? ' is-on' : '') + '" data-kudos="' + esc(r) + '"' + (item.GoalId ? ' data-goal="' + esc(item.GoalId) + '"' : ' data-session="' + esc(item.SessionId) + '"') +
                ' aria-pressed="' + on + '" title="' + esc(on ? 'Take back your kudos' : k.label) + '">' +
                k.emoji + (counts[r] ? ' <span>' + counts[r] + '</span>' : '') + '</button>';
        }).join('') +
        '</div>';
}

function glFeedItemHtml(item) {
    var esc = GL.escapeHtml;
    var who = item.IsMine ? 'You' : item.Username;
    var icon = item.Type === 'cardio' && window.GL_CARDIO_TYPES ? glCardioType(item.CardioType).icon + ' text-success' : (GL_FEED_ICONS[item.Type] || 'fa-circle text-muted');
    var badge = item.IsPr && item.Type === 'session' ? ' <span class="badge text-bg-warning ms-1"><i class="fa-solid fa-trophy me-1"></i>PR</span>'
        : item.IsPr && item.Type === 'cardio' ? ' <span class="badge text-bg-warning ms-1"><i class="fa-solid fa-medal me-1"></i>Best</span>' : '';

    return '<div class="list-group-item friend-feed-item" data-feed-session="' + esc(item.SessionId || '') + '">' +
        '<div class="d-flex gap-3">' +
        glFriendAvatar(item.Username, item.IsMine) +
        '<div class="flex-grow-1 min-w-0">' +
        '  <div class="d-flex justify-content-between gap-2">' +
        '    <span class="text-truncate"><span class="fw-semibold">' + esc(who) + '</span></span>' +
        '    <span class="small text-muted text-nowrap">' + esc(glFeedWhen(item.WhenIso)) + '</span>' +
        '  </div>' +
        '  <div><i class="fa-solid ' + icon + ' me-2"></i><span class="fw-semibold">' + esc(glKgText(item.Title)) + '</span>' + badge + '</div>' +
        (item.Detail ? '  <div class="small text-muted">' + esc(glKgText(item.Detail)) + '</div>' : '') +
        '  <div class="friend-kudos-row">' + glFeedKudosHtml(item) + '</div>' +
        '</div>' +
        '</div>' +
        '</div>';
}

function glFeedRender() {
    var items = glFeedItems.slice(0, glFeedShown);
    var html = items.length
        ? items.map(glFeedItemHtml).join('')
        : '<div class="list-group-item text-muted small py-4 text-center">Nothing in the last 30 days yet. Sessions, PRs, goals, fasts and cardio from you and your friends show up here.</div>';
    $('#friendFeed').html(html);
    $('#friendFeedMoreRow').toggleClass('d-none', glFeedItems.length <= glFeedShown);
}

function glFeedLoad($page) {
    $.getJSON($page.data('feed-url')).done(function (res) {
        if (!res || !res.success || !res.data) return;
        glFeedItems = res.data.Items || [];
        if (res.data.Reactions && res.data.Reactions.length) {
            glFeedReactions = res.data.Reactions.filter(function (r) { return GL_KUDOS[r]; });
        }
        $('#friendFeedSection').removeClass('d-none');
        glFeedRender();
    });
}

// ---------------------------------------------------------------------------
// Badge on the Friends link in the nav bar: requests waiting for you, on every page
// ---------------------------------------------------------------------------
function glFriendSetBadge(count) {
    var $badge = $('#navFriendsBadge');
    var label = count === 1 ? '1 friend request' : count + ' friend requests';
    $badge.text(count > 9 ? '9+' : count).toggleClass('d-none', !count).attr('aria-label', label).attr('title', label);
    $('#navTogglerDot').toggleClass('d-none', !count); // so it's visible when the menu is collapsed on a phone
}

$(function () {
    var $link = $('#navFriends');
    if (!$link.length) return;
    $.getJSON($link.data('count-url')).done(function (res) {
        if (res && res.success) glFriendSetBadge(res.count || 0);
    });
});

// ---------------------------------------------------------------------------
// Friends page
// ---------------------------------------------------------------------------
$(function () {
    var $page = $('#friendsPage');
    if (!$page.length) return;

    $.getJSON($page.data('url')).done(function (res) {
        if (!res || res.success === false || !res.data) {
            $('#friendsLoading').text((res && res.responseText) || 'Could not load your friends. Please refresh the page.');
            return;
        }

        glFastSetClock(res.serverNowUtc);
        var data = glFriendsData = res.data;
        var byName = {};
        $.each(data.People, function (i, p) { byName[p.Username] = p; });

        $('#friendsLoading').addClass('d-none');
        $('#friendsContent').removeClass('d-none');

        // Requests
        var requests = data.Incoming.map(function (r) { return glFriendRequestHtml(r, true); })
            .concat(data.Outgoing.map(function (r) { return glFriendRequestHtml(r, false); }));
        $('#friendRequestsSection').toggleClass('d-none', !requests.length);
        $('#friendRequestsCount').text(data.Incoming.length ? data.Incoming.length + ' new' : requests.length);
        $('#friendRequests').html(requests.join(''));

        // Friends
        var hasFriends = data.Friends.length > 0;
        $('#friendsEmpty').toggleClass('d-none', hasFriends);
        $('#friendListSection').toggleClass('d-none', !hasFriends);
        $('#friendCount').text(data.Friends.length);
        $('#friendList').html(data.Friends.map(function (f) { return glFriendListHtml(f, byName[f.Username]); }).join(''));

        // Competition, once there's someone to compete with
        $('#friendBoardsSection, #friendLiftsSection').toggleClass('d-none', !hasFriends);
        if (hasFriends) {
            $('#friendBoards').html(GL_FRIEND_BOARDS.map(function (b) { return glFriendBoardHtml(b, data.People); }).join(''));
            $('#friendLifts').html(glFriendLiftsHtml(data.People));
        }

        // Blocked people
        var blocked = data.Blocked || [];
        $('#friendBlockedSection').toggleClass('d-none', !blocked.length);
        $('#friendBlockedCount').text(blocked.length);
        $('#friendBlocked').html(blocked.map(glFriendBlockedHtml).join(''));

        // Sharing settings
        var s = data.Settings;
        $('#shareActivity').prop('checked', s.ShareActivity);
        $('#shareStrength').prop('checked', s.ShareStrength);
        $('#shareGoals').prop('checked', s.ShareGoals);
        $('#shareBodyweight').prop('checked', s.ShareBodyweight);
        $('#shareFasting').prop('checked', s.ShareFasting);
        $('#shareCardio').prop('checked', s.ShareCardio);
        glFriendSyncBodyweight();

        glFriendTick();
        setInterval(glFriendTick, 1000);
    }).fail(function () {
        $('#friendsLoading').text('Could not load your friends. Please refresh the page.');
    });

    // The feed is its own request so the rest of the page doesn't wait for it
    glFeedLoad($page);

    $('#friendFeedMore').on('click', function () {
        glFeedShown += GL_FEED_PAGE;
        glFeedRender();
    });

    // Kudos: click a reaction to give it, click it again to take it back
    $page.on('click', '[data-kudos]', function () {
        var $b = $(this);
        var sessionId = $b.attr('data-session') || null; // attr, not data(): ids must stay strings
        var goalId = $b.attr('data-goal') || null;
        var reaction = $b.hasClass('is-on') ? '' : $b.attr('data-kudos');
        var $group = $b.closest('.friend-kudos');
        $group.find('button').prop('disabled', true);

        $.ajax({ url: $page.data('react-url'), type: 'POST', data: goalId ? { goalId: goalId, reaction: reaction } : { sessionId: sessionId, reaction: reaction }, timeout: 15000 })
            .done(function (res) {
                if (!res || !res.success) {
                    GL.toast('error', (res && res.responseText) || 'Could not send your kudos. Please try again.');
                    return;
                }
                // Every card for this session (a session and its PR share one) or goal gets the new numbers
                $.each(glFeedItems, function (i, item) {
                    if (goalId ? item.GoalId === goalId : item.SessionId === sessionId) {
                        item.Kudos = (res.data && res.data.Kudos) || [];
                        item.MyReaction = (res.data && res.data.MyReaction) || null;
                    }
                });
                glFeedRender();
            })
            .fail(function () { GL.toast('error', 'Could not send your kudos. Please check your connection.'); })
            .always(function () { $group.find('button').prop('disabled', false); });
    });

    function glFriendBlock(name) {
        glFriendPost($page.data('block-url'), { username: name }, {
            title: 'Block ' + name + '?',
            message: 'You\'ll stop being friends, any requests between you are removed, and they won\'t be able to send you new ones or see your activity. They aren\'t told. You can unblock them later.',
            confirmText: 'Block',
            danger: true
        });
    }

    $page.on('click', '[data-friend-block]', function () {
        glFriendBlock($(this).attr('data-friend-block'));
    });

    $('#friendBlock').on('click', function () {
        var name = $(this).data('name');
        bootstrap.Modal.getOrCreateInstance(document.getElementById('friendCompareModal')).hide();
        glFriendBlock(name);
    });

    $page.on('click', '[data-friend-unblock]', function () {
        var name = $(this).attr('data-friend-unblock');
        glFriendPost($page.data('unblock-url'), { username: name }, {
            title: 'Unblock ' + name + '?',
            message: 'They\'ll be able to send you friend requests again. You won\'t become friends unless one of you sends a request and the other accepts.',
            confirmText: 'Unblock'
        });
    });

    $page.on('click', '[data-friend]', function (e) {
        e.preventDefault();
        glFriendCompare($(this).attr('data-friend')); // attr, not data(): a name like "1234" must stay text
    });

    $page.on('click', '[data-friend-respond]', function () {
        glFriendPost($page.data('respond-url'), { uniqueId: $(this).data('friend-respond'), accept: $(this).data('accept') });
    });

    $page.on('click', '[data-friend-cancel]', function () {
        glFriendPost($page.data('remove-url'), { uniqueId: $(this).data('friend-cancel') },
            { title: 'Cancel this request?', message: 'Your request to ' + $(this).data('name') + ' will be withdrawn.', confirmText: 'Cancel request', cancelText: 'Keep it' });
    });

    $('#friendRemove').on('click', function () {
        var $b = $(this);
        bootstrap.Modal.getOrCreateInstance(document.getElementById('friendCompareModal')).hide();
        glFriendPost($page.data('remove-url'), { uniqueId: $b.data('friendship') },
            { title: 'Remove ' + $b.data('name') + '?', message: 'You\'ll stop seeing each other\'s stats. You can add them again later.', confirmText: 'Remove friend', danger: true });
    });

    // Sharing switches save as soon as they change
    // Bodyweight used to hang off Goals; it now also covers bodyweight exercises, so it stands on its own
    function glFriendSyncBodyweight() {
        $('#shareBodyweight').prop('disabled', false);
        $('#shareBodyweightRow').removeClass('opacity-50');
    }
    window.glFriendSyncBodyweight = glFriendSyncBodyweight;

    $('#friendSettingsForm').on('change', 'input', function () {
        glFriendSyncBodyweight();
        GL.submitForm($('#friendSettingsForm'), {
            onSuccess: function () { $('#friendSettingsStatus').text('Saved. Your friends see the change next time they open Friends.'); }
        });
    });

    $('#friendSettingsForm').on('submit', function (e) { e.preventDefault(); });

    $('#addFriendModal').on('shown.bs.modal', function () { $('#friendUsername').trigger('focus'); });
});
