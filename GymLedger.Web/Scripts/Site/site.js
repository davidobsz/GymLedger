/*
 * GymLedger site scripts. Shared helpers (toasts, confirm dialogs, AJAX forms) live in ui.js (window.GL).
 */

// ---------------------------------------------------------------------------
// Tables
// ---------------------------------------------------------------------------
$(function () {
    if ($.fn.bootstrapTable) {
        $(".bootstrap-table").bootstrapTable();
    }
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
        '#deleteExerciseForm': {
            confirm: {
                title: 'Delete this exercise?',
                message: 'The exercise will be removed from your ledger. This cannot be undone.',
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
                    '<div class="alert alert-primary d-flex align-items-center gap-2 mb-0">' +
                    '<i class="fa-solid fa-trophy"></i> Estimated 1RM: <strong>' + GL.escapeHtml(value) + ' kg</strong></div>');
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
function glAddSetRow($container, templateHtml) {
    var index = $container.find('.set-entry').length;
    var $row = $(templateHtml.replace(/Sets\[0\]/g, 'Sets[' + index + ']'));
    $container.append($row);

    // Suggest the next set number
    var max = 0;
    $container.find('input[name$=".SetNumber"]').each(function () {
        var n = parseInt(this.value, 10);
        if (!isNaN(n) && n > max) max = n;
    });
    $row.find('input[name$=".SetNumber"]').val(max + 1);
    $row.find('input[name$=".Reps"], input[name$=".Weight"]').first().trigger('focus');
}

// Add-session modal
$(document).on('click', '#add-set', function () {
    glAddSetRow($('#sets-container'), $('#set-template').html());
});

// Edit-session modal (and any other .add-set button with data-target / data-template)
$(document).on('click', '.add-set', function () {
    var $btn = $(this);
    var template = document.querySelector($btn.data('template'));
    glAddSetRow($($btn.data('target')), template ? template.innerHTML : '');
});

$(document).on('click', '.remove-set', function () {
    var $container = $(this).closest('.sets-container, #sets-container');
    $(this).closest('.set-entry').remove();
    GL.reindexSets($container);
});

// ---------------------------------------------------------------------------
// Modals loaded from the server
// ---------------------------------------------------------------------------
function glLoadModal(url, data, modalId, failMessage, $target) {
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
                new bootstrap.Modal(el).show();
            }
        })
        .fail(function () {
            GL.toast('error', failMessage);
        });
}

$(function () {
    $('#exerciseTable').on('click', 'tbody tr', function () {
        var uniqueId = $(this).attr('data-uniqueid');
        if (uniqueId) {
            glLoadModal($('#exerciseTableContainer').data('url'), { uniqueId: uniqueId }, 'exerciseModal', 'Could not load this exercise.');
        }
    });

    $('#OneRepMaxesTable').on('click', 'tbody tr', function () {
        var uniqueId = $(this).attr('data-uniqueid');
        if (uniqueId) {
            glLoadModal($('#oneRepMaxTableContainer').data('url'), { uniqueId: uniqueId }, 'oneRepMaxModal', 'Could not load this one rep max.');
        }
    });

    $('#sessionTable').on('click', 'tbody tr', function () {
        var uniqueId = $(this).attr('data-uniqueid');
        if (uniqueId) {
            glLoadModal($('#sessionTableContainer').data('url'), { uniqueId: uniqueId }, 'sessionDetailModal', 'Could not load this session.');
        }
    });

    $('#addExercise').on('click', function (e) {
        e.preventDefault();
        glLoadModal($('#addExerciseContainer').data('url'), null, 'modalModal', 'Could not load the add exercise form.');
    });
});

$(document).on('click', '#addOneRepMax', function (e) {
    e.preventDefault();
    glLoadModal($('#addOneRepMaxContainer').data('url'), null, 'addOneRepMaxModal', 'Could not load the add one rep max form.', $('#addOneRepMaxContainer'));
});

$(document).on('click', '#addSession', function (e) {
    e.preventDefault();
    glLoadModal($('#addSessionContainer').data('url'), null, 'sessionModal', 'Could not load the add session form.', $('#addSessionContainer'));
});

function toggleSidebar() {
    document.getElementById('sidebar').classList.toggle('open');
}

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
    $(tableSelector + ' thead th').each(function () { header.push(glCsvCell($(this).text())); });
    lines.push(header.join(','));

    $(tableSelector + ' tbody tr').each(function () {
        var cells = $(this).find('td');
        if (cells.length === 1 && cells.first().attr('colspan')) return; // "No matching records"
        var row = [];
        cells.each(function () { row.push(glCsvCell($(this).text())); });
        lines.push(row.join(','));
    });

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
        '#downloadSessionsLineChart': ['sessionsLineChart', 'sessions_line_chart.png'],
        '#downloadSetsBarChart': ['setsLineChart', 'sets_bar_chart.png'],
        '#downloadSetsProgressChart': ['setsBarchartExercise', 'sets_progress_chart.png'],
        '#downloadORMChart': ['oneRepMaxChart', 'one_rep_max_chart.png'],
        '#downloadVolumeChart': ['volumePerSessionChart', 'volume_chart.png']
    };

    $.each(charts, function (selector, chart) {
        $(document).on('click', selector, function () {
            var canvas = document.getElementById(chart[0]);
            if (!canvas) return;
            var link = document.createElement('a');
            link.href = canvas.toDataURL('image/png');
            link.download = chart[1];
            link.click();
        });
    });
})();
