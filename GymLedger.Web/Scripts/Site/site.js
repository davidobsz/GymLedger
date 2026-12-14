/*
 * GymLedger site scripts. Shared helpers (toasts, confirm dialogs, AJAX forms) live in ui.js (window.GL).
 */

// ---------------------------------------------------------------------------
// bootstrap-table defaults: Font Awesome icons (Bootstrap Icons aren't loaded) and friendlier wording.
// Runs before the tables auto-initialise on DOM ready.
// ---------------------------------------------------------------------------
if ($.fn.bootstrapTable) {
    $.extend($.fn.bootstrapTable.defaults, {
        iconsPrefix: 'fa-solid',
        icons: {
            paginationSwitchDown: 'fa-caret-down',
            paginationSwitchUp: 'fa-caret-up',
            refresh: 'fa-rotate-right',
            toggleOff: 'fa-toggle-off',
            toggleOn: 'fa-toggle-on',
            columns: 'fa-table-columns',
            detailOpen: 'fa-plus',
            detailClose: 'fa-minus',
            fullscreen: 'fa-expand',
            search: 'fa-magnifying-glass',
            clearSearch: 'fa-xmark'
        },
        buttonsClass: 'light',
        // A failed load ({ success: false, responseText }) used to show the friendly "nothing logged yet"
        // empty state, which looked like your data was gone. Say that loading failed instead.
        responseHandler: function (res) {
            if (res && res.success === false && !res.rows) {
                if (window.GL) GL.toast('error', res.responseText || 'Could not load this list.');
                this.glLoadFailed = true; // "this" is the table's options
                return { total: 0, rows: [] };
            }
            this.glLoadFailed = false;
            return res;
        },
        formatSearch: function () { return 'Search…'; },
        formatLoadingMessage: function () { return '<span class="spinner-border spinner-border-sm me-2"></span>Loading…'; }
    });
}

// ---------------------------------------------------------------------------
// Dates: the server sends dates as "d/m/yyyy" strings (DateAsString / DateAddedAsString)
// ---------------------------------------------------------------------------
var GL_MONTHS = ['Jan', 'Feb', 'Mar', 'Apr', 'May', 'Jun', 'Jul', 'Aug', 'Sep', 'Oct', 'Nov', 'Dec'];

function glParseDate(text) {
    var m = /^(\d{1,2})\/(\d{1,2})\/(\d{4})$/.exec(String(text || '').trim());
    return m ? new Date(+m[3], +m[2] - 1, +m[1]) : null;
}

function glFormatDate(date) {
    return date ? date.getDate() + ' ' + GL_MONTHS[date.getMonth()] + ' ' + date.getFullYear() : '';
}

function glSessionVolume(row) {
    var total = 0;
    $.each((row && row.Sets) || [], function (i, s) { total += (s.Weight || 0) * (s.Reps || 0); });
    return total;
}

function glTopSet(row) {
    var top = null;
    $.each((row && row.Sets) || [], function (i, s) {
        if (!top || s.Weight > top.Weight || (s.Weight === top.Weight && s.Reps > top.Reps)) top = s;
    });
    return top;
}

function glNumber(n) {
    return Number(n || 0).toLocaleString(undefined, { maximumFractionDigits: 1 });
}

// ---------------------------------------------------------------------------
// bootstrap-table formatters and sorters (referenced from data-formatter / data-sorter)
// ---------------------------------------------------------------------------
function glDateFormatter(value) {
    var d = glParseDate(value);
    return d ? glFormatDate(d) : (value || '');
}

function glDateSorter(a, b) {
    var da = glParseDate(a), db = glParseDate(b);
    return (da ? da.getTime() : 0) - (db ? db.getTime() : 0);
}

function glKgFormatter(value) {
    return value == null || value === '' ? '' : glWeight(value);
}

function glSetsFormatter(value) {
    return '<span class="gl-pill">' + (value || 0) + (value === 1 ? ' set' : ' sets') + '</span>';
}

function glVolumeFormatter(value, row) {
    return glWeight(glSessionVolume(row));
}

function glVolumeSorter(a, b, rowA, rowB) {
    return glSessionVolume(rowA) - glSessionVolume(rowB);
}

function glTopSetFormatter(value, row) {
    var top = glTopSet(row);
    if (!top) return '<span class="text-muted">—</span>';
    // Bodyweight sets: the weight already includes bodyweight; show how it splits
    var extra = top.BodyweightKg != null ? top.Weight - top.BodyweightKg : null;
    var tag = top.BodyweightKg != null
        ? '<span class="bw-tag" title="Bodyweight ' + glWeight(top.BodyweightKg) + (extra > 0 ? ' + ' + glWeight(extra) + ' extra' : '') + '">BW' + (extra > 0 ? ' +' + glNumber(glToUnit(extra)) : '') + '</span>'
        : '';
    return glWeight(top.Weight) + ' × ' + top.Reps + tag;
}

function glTopSetSorter(a, b, rowA, rowB) {
    var ta = glTopSet(rowA) || { Weight: 0, Reps: 0 }, tb = glTopSet(rowB) || { Weight: 0, Reps: 0 };
    return (ta.Weight - tb.Weight) || (ta.Reps - tb.Reps);
}

function glExerciseNameFormatter(value) {
    return '<span class="fw-semibold">' + GL.escapeHtml(value) + '</span>';
}

function glExerciseActionsFormatter(value, row) {
    var url = $('#exerciseTable').data('details-url');
    return '<a class="btn btn-sm btn-light" href="' + url + '?uniqueId=' + encodeURIComponent(row.UniqueId) + '">' +
        '<i class="fa-solid fa-chart-line me-1 text-primary"></i>View progress</a>';
}

// Friendly empty state when a table has no rows at all (searches keep the default "no matching records")
$(document).on('post-body.bs.table', 'table[data-empty-title]', function () {
    var $table = $(this);
    var $cell = $table.find('tbody tr.no-records-found td');
    if (!$cell.length) return;

    var options = $table.bootstrapTable('getOptions');
    if (options.searchText) return;

    if (options.glLoadFailed) {
        $cell.html(
            '<div class="empty-state">' +
            '  <div class="empty-state-icon"><i class="fa-solid fa-triangle-exclamation"></i></div>' +
            '  <h6>Couldn\'t load this list</h6>' +
            '  <div class="small">Your data is safe. Refresh the page to try again.</div>' +
            '</div>');
        return;
    }

    var action = $table.data('empty-action')
        ? '<button type="button" class="btn btn-primary btn-sm mt-2" data-empty-trigger="' + $table.data('empty-action') + '">' +
          '<i class="fa-solid fa-plus me-1"></i>' + GL.escapeHtml($table.data('empty-action-text') || 'Add') + '</button>'
        : '';

    $cell.html(
        '<div class="empty-state">' +
        '  <div class="empty-state-icon"><i class="fa-solid ' + ($table.data('empty-icon') || 'fa-inbox') + '"></i></div>' +
        '  <h6>' + GL.escapeHtml($table.data('empty-title')) + '</h6>' +
        '  <div class="small">' + GL.escapeHtml($table.data('empty-text') || '') + '</div>' + action +
        '</div>');
});

$(document).on('click', '[data-empty-trigger]', function (e) {
    e.stopPropagation();
    $($(this).data('empty-trigger')).trigger('click');
});

// ---------------------------------------------------------------------------
// AJAX forms: every create / edit / delete form on the site
// ---------------------------------------------------------------------------
(function () {
    var forms = {
        '#addSessionForm': {},
        '#addExerciseForm': {},
        '#addOneRepMaxForm': {},
        '#editSessionForm': {},
        '#editExerciseForm': {},
        '#editOneRepMaxForm': {},
        '#changePasswordForm': {},
        '#addGoalForm': {},
        '#editGoalForm': {},
        '#deleteGoalForm': {
            confirm: {
                title: 'Delete this goal?',
                message: 'The goal will be removed. Your sessions are not affected.',
                confirmText: 'Delete goal',
                danger: true
            }
        },
        '#sendFriendRequestForm': {},
        '#myStatsForm': {},
        '#addFastForm': {},
        '#editFastForm': {},
        '#endFastForm': {
            confirm: {
                title: 'End this fast?',
                message: 'The timer stops now and the fast moves to your recent fasts.',
                confirmText: 'End fast',
                danger: false
            }
        },
        '#deleteFastForm': {
            confirm: {
                title: 'Delete this fast?',
                message: 'The fast and its timer will be permanently deleted.',
                confirmText: 'Delete fast',
                danger: true
            }
        },
        '#addCardioForm': {},
        '#editCardioForm': {},
        '#deleteCardioForm': {
            confirm: {
                title: 'Delete this activity?',
                message: 'The activity and its GPS route will be permanently deleted.',
                confirmText: 'Delete activity',
                danger: true
            }
        },
        '#deleteExerciseForm': {
            confirm: {
                title: 'Delete this exercise?',
                message: 'The exercise and all of its sessions, one rep maxes and goals will be permanently deleted. This cannot be undone.',
                confirmText: 'Delete exercise',
                danger: true
            }
        },
        '#deleteSessionForm': {
            confirm: {
                title: 'Delete this session?',
                message: 'The session and all of its sets will be permanently deleted.',
                confirmText: 'Delete session',
                danger: true
            }
        },
        '#deleteOneRepMaxForm': {
            confirm: {
                title: 'Delete this one rep max?',
                message: 'This entry will be permanently deleted.',
                confirmText: 'Delete',
                danger: true
            }
        },
        '#deleteUserForm': {
            confirm: {
                title: 'Delete your account?',
                message: 'Your account and all of your training data will be permanently deleted. This cannot be undone.',
                confirmText: 'Delete my account',
                danger: true
            }
        },
        '#calculateOneRepMaxForm': {
            successMessage: 'One rep max calculated',
            onSuccess: function (response) {
                var value = response.Data && response.Data.OneRepMax;
                $('#oneRepMaxResult').html(
                    '<div class="result-callout mt-3">' +
                    '  <i class="fa-solid fa-trophy fa-xl"></i>' +
                    '  <div><div class="small">Estimated one rep max</div>' +
                    '  <div class="result-value">' + GL.escapeHtml(glWeight(value)) + '</div></div>' +
                    '</div>');
            }
        }
    };

    $.each(forms, function (selector, options) {
        $(document).on('submit', selector, function (e) {
            e.preventDefault();
            GL.submitForm($(this), options);
        });
    });
})();

// ---------------------------------------------------------------------------
// Sets: add / remove rows in the add-session and edit-session forms
// ---------------------------------------------------------------------------
function glUpdateSetsSummary($container) {
    var sets = 0, volume = 0;
    var bw = glBodyweightState($container.closest('form'));
    $container.find('.set-entry').each(function () {
        var w = parseFloat($(this).find('input[name$=".Weight"]').val()) || 0;
        var r = parseFloat($(this).find('input[name$=".Reps"]').val()) || 0;
        if (bw.on) w = bw.kg + (bw.extra ? w : 0);
        sets++;
        volume += w * r;
    });
    $($container.data('summary')).text(sets + (sets === 1 ? ' set' : ' sets') + ' · ' + glUnitText(volume) + ' total volume' +
        (bw.on ? ' (incl. bodyweight)' : ''));
}

// ---------------------------------------------------------------------------
// Bodyweight sets: "Use my bodyweight" counts your My Stats bodyweight in every set,
// "Add extra weight" turns the weight column into the extra kg (belt, vest)
// ---------------------------------------------------------------------------
function glBodyweightState($form) {
    var $opts = $form.find('[data-bw-options]');
    var on = $opts.find('[data-bw-toggle]').is(':checked');
    return {
        on: on,
        extra: on && $opts.find('[data-bw-extra]').is(':checked'),
        // In the chosen unit (kg or lb), like the weight inputs it is added to
        kg: glToUnit(parseFloat($opts.data('bodyweight')) || 0)
    };
}

function glSyncBodyweight($form) {
    if (!$form.find('[data-bw-options]').length) return;
    var bw = glBodyweightState($form);

    // CSS shows the extra-weight switch whenever bodyweight is ticked (:has); the class covers older browsers
    $form.find('[data-bw-options]').toggleClass('bw-on', bw.on);
    var unit = glUnit();
    $form.find('[data-weight-label]').text(bw.on ? (bw.extra ? 'Extra weight (' + unit + ')' : 'Weight') : 'Weight (' + unit + ')');

    $form.find('input[name$=".Weight"]').each(function () {
        var $input = $(this);
        var $chip = $input.next('.bw-chip');
        if (!$chip.length) $chip = $('<span class="bw-chip d-none"></span>').insertAfter($input);
        var bodyweightOnly = bw.on && !bw.extra;

        // Bodyweight only: the weight is your bodyweight, nothing to type (the server ignores the value)
        if (bodyweightOnly) $input.val(0);
        $input.toggleClass('d-none', bodyweightOnly);
        $chip.text('Bodyweight' + (bw.kg ? ' · ' + glUnitText(bw.kg) : '')).toggleClass('d-none', !bodyweightOnly);
        $input.attr('aria-label', bw.extra ? 'Extra weight in ' + unit : 'Weight in ' + unit);
    });

    var $sets = $form.find('.sets-container');
    if ($sets.length) glUpdateSetsSummary($sets);
}

// Switching bodyweight off: put the bodyweight back into each set so the weights stay the full load,
// and clear "Add extra weight" so it doesn't come back ticked next time
function glBodyweightOff($form) {
    var $opts = $form.find('[data-bw-options]');
    var kg = glToUnit(parseFloat($opts.data('bodyweight')) || 0);
    var hadExtra = $opts.find('[data-bw-extra]').is(':checked');
    $form.find('input[name$=".Weight"]').each(function () {
        var extra = hadExtra ? (parseFloat(this.value) || 0) : 0;
        this.value = Math.round(kg + extra);
    });
    $opts.find('[data-bw-extra]').prop('checked', false);
}

$(document).on('change', '[data-bw-toggle], [data-bw-extra]', function () {
    var $form = $(this).closest('form');
    if ($(this).is('[data-bw-toggle]')) {
        // You chose this yourself: picking another exercise won't flip it back
        $(this).attr('data-bw-auto', null);
        if (!this.checked) glBodyweightOff($form);
    }
    glSyncBodyweight($form);
});

// Picking an exercise you last did with bodyweight (e.g. Pull-ups) ticks "Use my bodyweight" for you.
// It only unticks it again if it was ticked automatically, so a switch you set by hand
// (and the "Add extra weight" option under it) doesn't vanish when you choose the exercise afterwards.
$(document).on('change', '#addSessionForm select[name="ExerciseName"]', function () {
    var $form = $(this).closest('form');
    var $opts = $form.find('[data-bw-options]');
    var $toggle = $opts.find('[data-bw-toggle]');
    if (!$opts.length || $toggle.prop('disabled')) return;

    var names = $opts.data('bw-exercises') || [];
    var isBodyweightExercise = $.inArray(this.value, names) !== -1;

    if (isBodyweightExercise && !$toggle.is(':checked')) {
        $toggle.prop('checked', true).attr('data-bw-auto', '1');
    } else if (!isBodyweightExercise && $toggle.is(':checked') && $toggle.attr('data-bw-auto')) {
        glBodyweightOff($form);
        $toggle.prop('checked', false).attr('data-bw-auto', null);
    }
    glSyncBodyweight($form);
});

$(document).on('show.bs.modal', '.modal', function () {
    var $form = $(this).find('form').has('[data-bw-options]').first();
    if ($form.length) glSyncBodyweight($form);
});

// ---------------------------------------------------------------------------
// Progress hint: picking an exercise shows what to try after last time ("Try +2 kg"
// when every rep was hit, "Get every rep first" when some were missed), with a button
// that fills in the sets for you
// ---------------------------------------------------------------------------
var glHintRequest = 0;

$(document).on('change', '#addSessionForm select[name="ExerciseName"]', function () {
    var $form = $(this).closest('form');
    var $hint = $form.find('[data-progress-hint]');
    if (!$hint.length) return;

    var request = ++glHintRequest;
    $hint.addClass('d-none').empty().removeData('hint');
    if (!this.value) return;

    $.getJSON($hint.data('url'), { exerciseName: this.value }).done(function (response) {
        // Only the latest pick counts if you change exercise quickly
        if (request !== glHintRequest || !response || !response.success || !response.Data || !response.Data.HasHint) return;
        glRenderProgressHint($form, $hint, response.Data);
    });
});

function glRenderProgressHint($form, $hint, hint) {
    var repeat = hint.Kind === 'repeat';
    var when = hint.LastDateIso ? glFormatDate(glIsoDate(hint.LastDateIso)) : '';
    // Bodyweight hints need "Use my bodyweight", which needs a bodyweight in My Stats
    var canFill = hint.Sets > 0 && (!hint.UseBodyweight || !$form.find('[data-bw-toggle]').prop('disabled'));

    $hint.data('hint', hint).toggleClass('progress-hint-repeat', repeat).html(
        '<span class="progress-hint-icon"><i class="fa-solid ' + (repeat ? 'fa-rotate-right' : 'fa-arrow-trend-up') + '"></i></span>' +
        '<div class="flex-grow-1">' +
        '  <div class="progress-hint-title">' + GL.escapeHtml(glKgText(hint.Title)) + '</div>' +
        '  <div class="small">' + GL.escapeHtml(glKgText(hint.Text)) + (when ? ' <span class="opacity-75">(last session ' + GL.escapeHtml(when) + ')</span>' : '') + '</div>' +
        (canFill ? '  <button type="button" class="btn btn-sm ' + (repeat ? 'btn-outline-secondary' : 'btn-primary') + ' mt-2" data-progress-hint-use>' +
                   '<i class="fa-solid fa-wand-magic-sparkles me-1"></i>Fill in these sets</button>' : '') +
        '</div>').removeClass('d-none');
}

$(document).on('click', '[data-progress-hint-use]', function () {
    var $form = $(this).closest('form');
    var hint = $form.find('[data-progress-hint]').data('hint');
    if (hint) glApplyProgressHint($form, hint);
});

function glApplyProgressHint($form, hint) {
    var $opts = $form.find('[data-bw-options]');
    var $toggle = $opts.find('[data-bw-toggle]');
    if ($toggle.length && !$toggle.prop('disabled')) {
        // Set by the hint, so treat it like a choice you made (picking another exercise won't flip it)
        $toggle.prop('checked', !!hint.UseBodyweight).attr('data-bw-auto', null);
        $opts.find('[data-bw-extra]').prop('checked', !!hint.UseBodyweight && !!hint.AddExtraWeight);
    }

    var $container = $form.find('.sets-container').first();
    $container.find('.set-entry').slice(1).remove();
    var $first = $container.find('.set-entry').first();
    $first.find('input[name$=".SetNumber"]').val(1);
    // The hint is in kg; the inputs are in the chosen unit
    $first.find('input[name$=".Weight"]').val(glRoundUnit(glToUnit(hint.Weight)));
    $first.find('input[name$=".Reps"]').val(hint.Reps);

    // New rows copy the row above, so every set gets the same weight and reps
    var template = glSetTemplate('#set-template');
    for (var i = 1; i < hint.Sets; i++) glAddSetRow($container, template);

    GL.reindexSets($container);
    glSyncBodyweight($form);
    GL.toast('info', 'Sets filled in. Change anything you did differently.');
}

function glAddSetRow($container, templateHtml) {
    var index = $container.find('.set-entry').length;
    var $last = $container.find('.set-entry').last();
    var $row = $(templateHtml.replace(/Sets\[0\]/g, 'Sets[' + index + ']'));
    glMarkUnitsDone($row);
    $container.append($row);

    // Suggest the next set number and copy the previous set's weight and reps
    var max = 0;
    $container.find('input[name$=".SetNumber"]').each(function () {
        var n = parseInt(this.value, 10);
        if (!isNaN(n) && n > max) max = n;
    });
    $row.find('input[name$=".SetNumber"]').val(max + 1);
    if ($last.length) {
        $row.find('input[name$=".Weight"]').val($last.find('input[name$=".Weight"]').val());
        $row.find('input[name$=".Reps"]').val($last.find('input[name$=".Reps"]').val());
    }
    glSyncBodyweight($container.closest('form'));
    $row.find('input[name$=".Weight"]:visible, input[name$=".Reps"]').first().trigger('focus').trigger('select');
    glUpdateSetsSummary($container);
}

function glSetTemplate(selector) {
    var template = document.querySelector(selector);
    return template ? template.innerHTML : '';
}

// Add-session modal (legacy id) and any .add-set button with data-target / data-template
$(document).on('click', '#add-set', function () {
    glAddSetRow($('#sets-container'), glSetTemplate('#set-template'));
});

$(document).on('click', '.add-set', function () {
    var $btn = $(this);
    glAddSetRow($($btn.data('target')), glSetTemplate($btn.data('template')));
});

$(document).on('click', '.remove-set', function () {
    var $container = $(this).closest('.sets-container, #sets-container');
    if ($container.find('.set-entry').length <= 1) {
        GL.toast('warning', 'A session needs at least one set.');
        return;
    }
    $(this).closest('.set-entry').remove();
    GL.reindexSets($container);
    glUpdateSetsSummary($container);
});

$(document).on('input', '.sets-container input, #sets-container input', function () {
    glUpdateSetsSummary($(this).closest('.sets-container, #sets-container'));
});

$(document).on('shown.bs.modal', '.modal', function () {
    var $sets = $(this).find('.sets-container');
    if ($sets.length) glUpdateSetsSummary($sets);
    // Focus the first editable field so you can start typing straight away
    $(this).find('input:not([type=hidden]):not([disabled]), select').filter(':visible').first().trigger('focus');
});

// ---------------------------------------------------------------------------
// Modals loaded from the server
// ---------------------------------------------------------------------------
function glLoadModal(url, data, modalId, failMessage, $target, onLoaded) {
    $.ajax({ url: url, type: 'GET', data: data })
        .done(function (html) {
            $('#' + modalId).remove();
            if ($target && $target.length) {
                $target.html(html);
            } else {
                $('body').append(html);
            }
            var el = document.getElementById(modalId);
            if (el) {
                if (onLoaded) onLoaded($(el));
                new bootstrap.Modal(el).show();
            }
        })
        .fail(function () {
            GL.toast('error', failMessage);
        });
}

function glOpenSession(uniqueId) {
    glLoadModal($('#sessionTableContainer').data('url'), { uniqueId: uniqueId }, 'sessionDetailModal', 'Could not load this session.');
}

$(function () {
    // Clicking a row opens it for editing (links and buttons inside the row keep their own behaviour)
    function rowClick(tableSelector, open) {
        $(tableSelector).on('click', 'tbody tr', function (e) {
            if ($(e.target).closest('a, button').length) return;
            var uniqueId = $(this).attr('data-uniqueid');
            if (uniqueId) open(uniqueId);
        });
    }

    rowClick('#exerciseTable', function (id) {
        glLoadModal($('#exerciseTableContainer').data('url'), { uniqueId: id }, 'exerciseModal', 'Could not load this exercise.');
    });
    rowClick('#OneRepMaxesTable', function (id) {
        glLoadModal($('#oneRepMaxTableContainer').data('url'), { uniqueId: id }, 'oneRepMaxModal', 'Could not load this one rep max.');
    });
    rowClick('#sessionTable', glOpenSession);

    // Tooltips
    $('[data-bs-toggle="tooltip"]').each(function () { new bootstrap.Tooltip(this); });
});

$(document).on('click', '#addExercise', function (e) {
    e.preventDefault();
    glLoadModal($('#addExerciseContainer').data('url'), null, 'modalModal', 'Could not load the add exercise form.');
});

$(document).on('click', '#addOneRepMax', function (e) {
    e.preventDefault();
    glLoadModal($('#addOneRepMaxContainer').data('url'), null, 'addOneRepMaxModal', 'Could not load the add one rep max form.', $('#addOneRepMaxContainer'));
});

$(document).on('click', '#addSession', function (e) {
    e.preventDefault();
    // On an exercise's page the exercise is picked for you
    var exercise = $(this).data('exercise');
    glLoadModal($('#addSessionContainer').data('url'), null, 'sessionModal', 'Could not load the add session form.', $('#addSessionContainer'),
        function ($modal) {
            if (exercise) $modal.find('select[name="ExerciseName"]').val(exercise).trigger('change');
        });
});

// ---------------------------------------------------------------------------
// CSV export of the visible table rows
// ---------------------------------------------------------------------------
function glCsvCell(value) {
    var text = String(value == null ? '' : value).trim();
    return /[",\r\n]/.test(text) ? '"' + text.replace(/"/g, '""') + '"' : text;
}

function glDownloadTableCsv(tableSelector, fileName) {
    var lines = [];
    var header = [];
    var skip = [];
    $(tableSelector + ' thead th').each(function (i) {
        // Leave out action columns (e.g. "View progress" buttons)
        if ($(this).data('field') === 'Actions') { skip.push(i); return; }
        header.push(glCsvCell($(this).text()));
    });
    lines.push(header.join(','));

    $(tableSelector + ' tbody tr').each(function () {
        var cells = $(this).find('td');
        if (cells.length === 1 && cells.first().attr('colspan')) return; // "No matching records"
        var row = [];
        cells.each(function (i) {
            if (skip.indexOf(i) === -1) row.push(glCsvCell($(this).text()));
        });
        lines.push(row.join(','));
    });

    if (lines.length === 1) {
        GL.toast('info', 'There is nothing to export yet.');
        return;
    }

    var blob = new Blob(['﻿', lines.join('\r\n')], { type: 'text/csv;charset=utf-8' });
    var link = document.createElement('a');
    link.href = URL.createObjectURL(blob);
    link.download = fileName;
    document.body.appendChild(link);
    link.click();
    document.body.removeChild(link);
}

$(document).on('click', '#downloadallSessions, #downloadSessions', function () { glDownloadTableCsv('#sessionTable', 'sessions.csv'); });
$(document).on('click', '#downloadAllExercises', function () { glDownloadTableCsv('#exerciseTable', 'exercises.csv'); });
$(document).on('click', '#downloadallOneRepMaxes', function () { glDownloadTableCsv('#OneRepMaxesTable', 'one-rep-maxes.csv'); });

// ---------------------------------------------------------------------------
// Chart image downloads
// ---------------------------------------------------------------------------
(function () {
    var charts = {
        '#downloadExercisesPieChart': ['exercisesPieChart', 'exercises_pie_chart.png'],
        '#downloadSessionsLineChart': ['sessionsLineChart', 'sessions_progress_chart.png'],
        '#downloadSetsBarChart': ['setsLineChart', 'sets_bar_chart.png'],
        '#downloadSetsProgressChart': ['setsBarchartExercise', 'sets_progress_chart.png'],
        '#downloadORMChart': ['oneRepMaxChart', 'one_rep_max_chart.png'],
        '#downloadVolumeChart': ['volumePerSessionChart', 'volume_chart.png']
    };

    $.each(charts, function (selector, chart) {
        $(document).on('click', selector, function () {
            var canvas = document.getElementById(chart[0]);
            if (!canvas || !window.Chart || !Chart.getChart(canvas)) {
                GL.toast('info', 'There is no chart data to download yet.');
                return;
            }
            var link = document.createElement('a');
            link.href = canvas.toDataURL('image/png');
            link.download = chart[1];
            link.click();
        });
    });
})();
