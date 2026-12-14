/*
 * Charts on the Progress page and on each exercise's page.
 * Every chart is described once in the table below; a chart only loads when its canvas is on the page.
 */
(function ($) {
    'use strict';

    if (typeof Chart === 'undefined') return;

    var palette = ['#2563eb', '#16a34a', '#f59e0b', '#7c3aed', '#0891b2', '#db2777', '#65a30d', '#ea580c', '#475467', '#dc2626'];

    function alpha(hex, a) {
        var n = parseInt(hex.slice(1), 16);
        return 'rgba(' + (n >> 16 & 255) + ',' + (n >> 8 & 255) + ',' + (n & 255) + ',' + a + ')';
    }

    function colours(count) {
        var out = [];
        for (var i = 0; i < count; i++) out.push(palette[i % palette.length]);
        return out;
    }

    // /Date(1733616000000)/ -> "8 Dec"
    function shortDate(value) {
        var ms = parseInt(String(value).replace(/[^\d-]/g, ''), 10);
        if (isNaN(ms)) return value;
        var d = new Date(ms);
        // The server serialises its local midnight; reading it back in local time gives the same calendar day
        return d.getDate() + ' ' + ['Jan', 'Feb', 'Mar', 'Apr', 'May', 'Jun', 'Jul', 'Aug', 'Sep', 'Oct', 'Nov', 'Dec'][d.getMonth()];
    }

    function fixed(n, digits) {
        return Number(n || 0).toLocaleString(undefined, { maximumFractionDigits: digits });
    }

    // Shared look
    Chart.defaults.font.family = getComputedStyle(document.body).fontFamily;
    Chart.defaults.color = '#667085';
    Chart.defaults.borderColor = '#eaecf0';
    Chart.defaults.plugins.legend.labels.usePointStyle = true;
    Chart.defaults.plugins.legend.labels.boxWidth = 8;
    Chart.defaults.plugins.tooltip.backgroundColor = '#101828';
    Chart.defaults.plugins.tooltip.padding = 10;
    Chart.defaults.plugins.tooltip.cornerRadius = 8;
    Chart.defaults.maintainAspectRatio = false;

    // Solid background (the card colour) so downloaded PNGs aren't transparent
    Chart.register({
        id: 'glWhiteBackground',
        beforeDraw: function (chart) {
            var ctx = chart.ctx;
            ctx.save();
            ctx.globalCompositeOperation = 'destination-over';
            ctx.fillStyle = document.documentElement.getAttribute('data-bs-theme') === 'dark' ? '#161d2a' : '#ffffff';
            ctx.fillRect(0, 0, chart.width, chart.height);
            ctx.restore();
        }
    });

    function barOptions(unit) {
        return {
            plugins: {
                legend: { display: false },
                tooltip: { callbacks: { label: function (c) { return ' ' + fixed(c.raw, 2) + unit; } } }
            },
            scales: {
                x: { grid: { display: false } },
                y: { beginAtZero: true, ticks: { callback: function (v) { return fixed(v, 1) + unit; } } }
            }
        };
    }

    function lineDataset(label, values, colour) {
        return {
            label: label,
            data: values,
            borderColor: colour,
            backgroundColor: alpha(colour, .12),
            fill: true,
            borderWidth: 2,
            tension: .35,
            pointRadius: 3,
            pointHoverRadius: 5,
            pointBackgroundColor: colour
        };
    }

    var charts = [
        {
            canvas: 'exercisesPieChart',
            url: '#chartDataUrl',
            start: '#startDate', end: '#endDate', run: '#runReportExercises',
            empty: function (d) { return !d.Sessions || !d.Sessions.length; },
            build: function (d) {
                return {
                    type: 'doughnut',
                    data: {
                        labels: d.Exercise,
                        datasets: [{ label: 'Sessions', data: d.Sessions, backgroundColor: colours(d.Sessions.length), borderColor: '#fff', borderWidth: 2 }]
                    },
                    options: {
                        cutout: '62%',
                        plugins: {
                            legend: { position: 'bottom' },
                            tooltip: { callbacks: { label: function (c) { return ' ' + c.label + ': ' + c.raw + (c.raw === 1 ? ' session' : ' sessions'); } } }
                        }
                    }
                };
            }
        },
        {
            canvas: 'sessionsLineChart',
            url: '#sessionDataUrl',
            start: '#startDate2', end: '#endDate2', run: '#runReportSessions',
            empty: function (d) { return !d.Progress || !d.Progress.length; },
            build: function (d) {
                var options = barOptions('%');
                return {
                    type: 'bar',
                    data: {
                        labels: d.Exercises,
                        datasets: [{
                            label: 'Volume progress',
                            data: d.Progress,
                            backgroundColor: d.Progress.map(function (v) { return v < 0 ? alpha('#dc2626', .8) : alpha('#16a34a', .8); }),
                            borderRadius: 6,
                            maxBarThickness: 48
                        }]
                    },
                    options: options
                };
            }
        },
        {
            canvas: 'setsLineChart',
            url: '#setsDataUrl',
            start: '#startDate3', end: '#endDate3', run: '#runReportSets',
            empty: function (d) { return !d.Sets || !d.Sets.length; },
            build: function (d) {
                var options = barOptions('');
                options.plugins.tooltip.callbacks.label = function (c) { return ' ' + c.raw + (c.raw === 1 ? ' set' : ' sets'); };
                return {
                    type: 'bar',
                    data: {
                        labels: d.Exercise,
                        datasets: [{ label: 'Sets', data: d.Sets, backgroundColor: alpha('#2563eb', .85), borderRadius: 6, maxBarThickness: 48 }]
                    },
                    options: options
                };
            }
        },
        {
            canvas: 'setsBarchartExercise',
            url: '#setsBarchartDataUrlExercise',
            start: '#startDate4', end: '#endDate4', run: '#runReportSetsExercise',
            empty: function (d) { return !d.GetExercisesSetsBarchartDetailViews || !d.GetExercisesSetsBarchartDetailViews.length; },
            build: function (d) {
                var rows = d.GetExercisesSetsBarchartDetailViews;
                var values = rows.map(function (r) { return r.SetProgress; });
                return {
                    type: 'bar',
                    data: {
                        labels: rows.map(function (r) { return 'Set ' + r.SetNumber; }),
                        datasets: [{
                            label: 'Progress per set',
                            data: values,
                            backgroundColor: values.map(function (v) { return v < 0 ? alpha('#dc2626', .8) : alpha('#16a34a', .8); }),
                            borderRadius: 6,
                            maxBarThickness: 48
                        }]
                    },
                    options: barOptions('%')
                };
            }
        },
        {
            canvas: 'oneRepMaxChart',
            url: '#oneRepMaxDataUrlExercise',
            start: '#startDate5', end: '#endDate5', run: '#runReportOneRepMax',
            empty: function (d) { return !d.DataPoints || !d.DataPoints.length; },
            build: function (d) {
                return {
                    type: 'line',
                    data: {
                        labels: d.DataPoints.map(function (p) { return shortDate(p.Date); }),
                        datasets: [lineDataset('Estimated 1RM', d.DataPoints.map(function (p) { return glToUnit(p.EstimatedOneRepMax); }), '#7c3aed')]
                    },
                    options: {
                        plugins: {
                            legend: { display: false },
                            tooltip: { callbacks: { label: function (c) { return ' ' + fixed(c.raw, 1) + ' ' + glUnit(); } } }
                        },
                        scales: {
                            x: { grid: { display: false } },
                            y: { beginAtZero: false, ticks: { callback: function (v) { return fixed(v, 0) + ' ' + glUnit(); } } }
                        }
                    }
                };
            }
        },
        {
            canvas: 'volumePerSessionChart',
            url: '#volumePerSessionDataUrlExercise',
            start: '#startDateVolume', end: '#endDateVolume', run: '#runReportVolume',
            empty: function (d) { return !d.DataPoints || !d.DataPoints.length; },
            build: function (d) {
                return {
                    type: 'line',
                    data: {
                        labels: d.DataPoints.map(function (p) { return shortDate(p.Date); }),
                        datasets: [lineDataset('Total volume', d.DataPoints.map(function (p) { return glToUnit(p.TotalVolume); }), '#0891b2')]
                    },
                    options: {
                        plugins: {
                            legend: { display: false },
                            tooltip: { callbacks: { label: function (c) { return ' ' + fixed(c.raw, 0) + ' ' + glUnit(); } } }
                        },
                        scales: {
                            x: { grid: { display: false } },
                            y: { beginAtZero: true, ticks: { callback: function (v) { return fixed(v, 0) + ' ' + glUnit(); } } }
                        }
                    }
                };
            }
        }
    ];

    var lastData = {};

    function setState($wrap, state, message) {
        $wrap.toggleClass('is-loading', state === 'loading');
        $wrap.toggleClass('is-empty', state === 'empty');
        if (message) $wrap.find('.chart-empty-text').text(message);
    }

    function load(def, dates) {
        var canvas = document.getElementById(def.canvas);
        var $wrap = $(canvas).closest('.chart-wrap');
        setState($wrap, 'loading');

        $.ajax({ url: $(def.url).data('url'), method: 'GET', data: dates, dataType: 'json' })
            .done(function (response) {
                var existing = Chart.getChart(canvas);
                if (existing) existing.destroy();

                var data = response && response.success ? response.Data : null;
                if (!data || def.empty(data)) {
                    delete lastData[def.canvas];
                    var message = response && !response.success && response.responseText
                        ? response.responseText
                        : (dates ? 'No data in this date range.' : 'Log some sessions to see this chart.');
                    setState($wrap, 'empty', message);
                    return;
                }

                lastData[def.canvas] = data;
                setState($wrap, 'ready');
                new Chart(canvas, def.build(data));
            })
            .fail(function () {
                setState($wrap, 'empty', 'Could not load this chart. Please try again.');
            });
    }

    $(function () {
        $.each(charts, function (i, def) {
            if (!document.getElementById(def.canvas)) return;

            load(def, null);

            $(def.run).on('click', function () {
                var start = $(def.start).val();
                var end = $(def.end).val();
                if (start && end && start > end) {
                    GL.toast('warning', 'The start date must be before the end date.');
                    return;
                }
                load(def, (start || end) ? { StartDate: start || null, EndDate: end || null } : null);
            });
        });

        // Expand a chart into the large dialog
        var pending = null;
        $(document).on('click', '.expand-chart', function (e) {
            var id = $(this).data('chart');
            if (!lastData[id]) {
                e.stopImmediatePropagation();
                GL.toast('info', 'There is no chart data to show yet.');
                return false;
            }
            pending = id;
            $('#chartModalLabel').text($(this).closest('.card').find('.card-title').first().text() || 'Chart');
            bootstrap.Modal.getOrCreateInstance(document.getElementById('chartModal')).show();
        });

        $('#chartModal').on('shown.bs.modal', function () {
            var def = charts.filter(function (c) { return c.canvas === pending; })[0];
            var canvas = document.getElementById('expandedChart');
            var existing = Chart.getChart(canvas);
            if (existing) existing.destroy();
            if (def && lastData[pending]) new Chart(canvas, def.build(lastData[pending]));
        });
    });
})(jQuery);
