/*
 * Live GPS tracking (Cardio > Track with GPS).
 *
 * How it works, and its limits:
 *  - navigator.geolocation.watchPosition gives a position every second or so while the page is open.
 *    Browsers only allow it on HTTPS pages (and localhost), and only after you allow location.
 *  - Phones stop giving a web page positions when the screen locks or another app is in front. The
 *    Screen Wake Lock API keeps the screen on where the browser supports it. If positions stop for a
 *    while and then come back, the gap is joined with a straight line (or a new segment if it's an
 *    impossible jump), so a short screen-off costs a little accuracy, not the whole run.
 *  - The track is saved to localStorage after every point, so a refresh or a crash can be recovered.
 *    Nothing is sent to the server until you press Save.
 */

var GL_TRACK_KEY = 'gl.cardio.track';
var GL_TRACK_MAX_ACCURACY = 35; // metres; worse fixes are shown but not counted
var GL_TRACK_GAP = 20;          // seconds without a fix that counts as a gap

var glTrack = {
    state: 'idle',        // idle | running | paused
    type: 'Run',
    startedAt: null,      // epoch ms
    movingMs: 0,          // moving time before the current stretch
    resumedAt: null,      // epoch ms the current stretch started
    segments: [],         // [[[lat, lng, seconds], ...]]
    distance: 0,          // metres
    elevation: 0,         // metres climbed
    altRef: null,
    lastFix: null,        // last raw fix { lat, lng, at, accuracy }
    watchId: null,
    wakeLock: null,
    map: null,
    lines: [],
    marker: null,
    accuracyCircle: null,
    follow: true,
    timer: null
};

function glTrackMovingSeconds() {
    var ms = glTrack.movingMs + (glTrack.state === 'running' && glTrack.resumedAt ? Date.now() - glTrack.resumedAt : 0);
    return Math.max(0, ms / 1000);
}

function glTrackMinStep() {
    return glTrack.type === 'Cycle' ? 8 : 4; // metres between stored points
}

function glTrackSave() {
    // Nothing to keep once it's saved or discarded (leaving the page after a save fires visibilitychange)
    if (glTrack.state === 'idle') return;
    try {
        localStorage.setItem(GL_TRACK_KEY, JSON.stringify({
            v: 1,
            state: glTrack.state,
            type: glTrack.type,
            startedAt: glTrack.startedAt,
            movingMs: glTrackMovingSeconds() * 1000,
            savedAt: Date.now(),
            segments: glTrack.segments,
            distance: glTrack.distance,
            elevation: glTrack.elevation
        }));
    } catch (e) { /* storage full or private mode: tracking still works, just not recoverable */ }
}

function glTrackClearSaved() {
    try { localStorage.removeItem(GL_TRACK_KEY); } catch (e) { /* ignore */ }
}

function glTrackLoadSaved() {
    try {
        var raw = localStorage.getItem(GL_TRACK_KEY);
        if (!raw) return null;
        var s = JSON.parse(raw);
        return s && s.v === 1 && s.startedAt && s.state !== 'idle' ? s : null;
    } catch (e) {
        return null;
    }
}

function glTrackNotice(html, kind) {
    var $n = $('#trackNotice');
    if (!html) { $n.addClass('d-none'); return; }
    $n.removeClass('d-none alert-warning alert-danger alert-info').addClass('alert-' + (kind || 'warning'));
    $('#trackNoticeText').html(html);
}

function glTrackGps(state, text) {
    $('#trackGps').attr('data-state', state);
    $('#trackGpsText').text(text);
}

// ---------------------------------------------------------------------------
// Map
// ---------------------------------------------------------------------------
function glTrackEnsureMap(lat, lng) {
    if (glTrack.map || !window.L) return;
    $('#trackMapPlaceholder').remove();
    glTrack.map = L.map('trackMap', { zoomControl: true }).setView([lat, lng], 16);
    glCardioTileLayer().addTo(glTrack.map);
    // Dragging the map stops it following you until you tap "Follow me"
    glTrack.map.on('dragstart', function () {
        glTrack.follow = false;
        $('#trackRecenter').removeClass('d-none');
    });
    glTrackRedrawLines();
}

function glTrackRedrawLines() {
    if (!glTrack.map) return;
    $.each(glTrack.lines, function (i, l) { glTrack.map.removeLayer(l); });
    glTrack.lines = glTrack.segments.map(function (seg) {
        return L.polyline(seg.map(function (p) { return [p[0], p[1]]; }), { color: '#2563eb', weight: 5, opacity: 0.9 }).addTo(glTrack.map);
    });
}

function glTrackShowPosition(fix) {
    glTrackEnsureMap(fix.lat, fix.lng);
    if (!glTrack.map) return;
    var latlng = [fix.lat, fix.lng];
    if (!glTrack.marker) {
        glTrack.accuracyCircle = L.circle(latlng, { radius: fix.accuracy, color: '#2563eb', weight: 1, fillOpacity: 0.08 }).addTo(glTrack.map);
        glTrack.marker = L.circleMarker(latlng, { radius: 8, color: '#fff', weight: 3, fillColor: '#2563eb', fillOpacity: 1 }).addTo(glTrack.map);
    } else {
        glTrack.marker.setLatLng(latlng);
        glTrack.accuracyCircle.setLatLng(latlng).setRadius(fix.accuracy);
    }
    if (glTrack.follow) glTrack.map.panTo(latlng, { animate: true });
}

// ---------------------------------------------------------------------------
// Positions
// ---------------------------------------------------------------------------
function glTrackOnPosition(pos) {
    var c = pos.coords;
    var fix = { lat: c.latitude, lng: c.longitude, accuracy: c.accuracy || 999, altitude: c.altitude, at: pos.timestamp || Date.now() };

    // A fix arrived, so location is allowed now: drop a "blocked" warning left from earlier
    if ($('#trackNotice').hasClass('alert-danger')) glTrackNotice(null);

    var good = fix.accuracy <= GL_TRACK_MAX_ACCURACY;
    glTrackGps(good ? 'good' : 'weak', good ? 'GPS good (±' + Math.round(fix.accuracy) + ' m)' : 'Weak GPS signal (±' + Math.round(fix.accuracy) + ' m)');
    glTrackShowPosition(fix);

    if (glTrack.state !== 'running' || !good) return;

    var t = Math.round(glTrackMovingSeconds());
    var seg = glTrack.segments[glTrack.segments.length - 1];
    var point = [Math.round(fix.lat * 1e6) / 1e6, Math.round(fix.lng * 1e6) / 1e6, t];

    if (!seg || !seg.length) {
        if (!seg) glTrack.segments.push(seg = []);
        seg.push(point);
        glTrackElevation(fix.altitude);
        glTrack.lastFix = fix;
        glTrackRedrawLines();
        glTrackSave();
        return;
    }

    var last = seg[seg.length - 1];
    var d = glCardioMeters(last, point);
    var dt = Math.max(1, t - last[2]);
    var maxSpeed = { Run: 11, Walk: 4, Hike: 6, Cycle: 28 }[glTrack.type] || 15;

    if (d / dt > maxSpeed) {
        // An impossible jump (bad fix, or a long gap): start a new segment from here rather than count it
        if (dt >= GL_TRACK_GAP) {
            glTrack.segments.push([point]);
            glTrack.lastFix = fix;
            glTrackRedrawLines();
            glTrackSave();
        }
        return;
    }
    if (d < glTrackMinStep()) return; // standing still or GPS jitter

    seg.push(point);
    glTrack.distance += d;
    glTrackElevation(fix.altitude);
    glTrack.lastFix = fix;

    var line = glTrack.lines[glTrack.lines.length - 1];
    if (line && glTrack.lines.length === glTrack.segments.length) line.addLatLng([point[0], point[1]]);
    else glTrackRedrawLines();

    glTrackSave();
    glTrackRender();
}

// Climb only counts steps of 3 m or more, so GPS altitude noise doesn't add up to a mountain
function glTrackElevation(altitude) {
    if (altitude == null || isNaN(altitude)) return;
    if (glTrack.altRef == null) { glTrack.altRef = altitude; return; }
    var diff = altitude - glTrack.altRef;
    if (diff >= 3) { glTrack.elevation += diff; glTrack.altRef = altitude; }
    else if (diff <= -3) glTrack.altRef = altitude;
}

function glTrackOnError(err) {
    if (err.code === 1) {
        glTrackGps('off', 'Location blocked');
        glTrackNotice('<strong>Location is blocked for this site.</strong> Allow location in your browser\'s site settings (the icon next to the address), then reload this page. ' +
            'On iPhone also check Settings &gt; Privacy &amp; Security &gt; Location Services &gt; your browser.', 'danger');
        if (glTrack.state === 'running') glTrackPause();
    } else if (err.code === 3) {
        glTrackGps('weak', 'Waiting for GPS…');
    } else {
        glTrackGps('weak', 'GPS unavailable, retrying…');
    }
}

function glTrackWatch() {
    if (glTrack.watchId != null || !navigator.geolocation) return;
    glTrackGps('weak', 'Finding you…');
    glTrack.watchId = navigator.geolocation.watchPosition(glTrackOnPosition, glTrackOnError, {
        enableHighAccuracy: true,
        maximumAge: 0,
        timeout: 20000
    });
}

function glTrackUnwatch() {
    if (glTrack.watchId != null && navigator.geolocation) navigator.geolocation.clearWatch(glTrack.watchId);
    glTrack.watchId = null;
}

// ---------------------------------------------------------------------------
// Keep the screen on
// ---------------------------------------------------------------------------
function glTrackWake(on) {
    if (!('wakeLock' in navigator)) return;
    if (on) {
        if (glTrack.wakeLock) return;
        navigator.wakeLock.request('screen').then(function (lock) {
            glTrack.wakeLock = lock;
            lock.addEventListener('release', function () { glTrack.wakeLock = null; });
        }).catch(function () { /* low battery mode etc.; the tips tell people to keep the screen on */ });
    } else if (glTrack.wakeLock) {
        glTrack.wakeLock.release().catch(function () { });
        glTrack.wakeLock = null;
    }
}

// ---------------------------------------------------------------------------
// Controls
// ---------------------------------------------------------------------------
function glTrackRender() {
    var secs = glTrackMovingSeconds();
    var km = glTrack.distance / 1000;
    $('#trackTime').text(glCardioClock(secs));
    $('#trackDistance').text(km.toFixed(2));

    var isSpeed = glTrack.type === 'Cycle';
    $('#trackPaceLabel').text(isSpeed ? 'current speed' : 'current pace');
    $('#trackAvgLabel').text(isSpeed ? 'average km/h' : 'average /km');

    var avg = km >= 0.05 ? glCardioPaceParts(glTrack.type === 'Other' ? 'Run' : glTrack.type, secs, km) : null;
    $('#trackAvg').text(avg ? avg.value : '–');

    // Current pace: the last ~30 seconds of points
    var cur = null;
    var seg = glTrack.segments[glTrack.segments.length - 1];
    if (glTrack.state === 'running' && seg && seg.length > 1) {
        var end = seg[seg.length - 1], i = seg.length - 1, d = 0;
        while (i > 0 && end[2] - seg[i - 1][2] <= 30) { d += glCardioMeters(seg[i - 1], seg[i]); i--; }
        var dt = end[2] - seg[i][2];
        if (d > 20 && dt > 0 && secs - end[2] < 15) cur = glCardioPaceParts(glTrack.type === 'Other' ? 'Run' : glTrack.type, dt, d / 1000);
    }
    $('#trackPace').text(cur ? cur.value : '–');

    var labels = { idle: 'Ready', running: 'Recording', paused: 'Paused' };
    $('#trackState').text(labels[glTrack.state]).attr('data-state', glTrack.state);
    $('#trackStart').toggleClass('d-none', glTrack.state !== 'idle');
    $('#trackRunning').toggleClass('d-none', glTrack.state === 'idle');
    $('#trackPause').toggleClass('d-none', glTrack.state !== 'running');
    $('#trackResume').toggleClass('d-none', glTrack.state !== 'paused');
    $('#trackTypeWrap input').prop('disabled', glTrack.state !== 'idle');
    $('body').toggleClass('track-active', glTrack.state !== 'idle');
}

function glTrackStart() {
    glTrack.type = $('input[name="trackType"]:checked').val() || 'Run';
    glTrack.state = 'running';
    glTrack.startedAt = Date.now();
    glTrack.resumedAt = Date.now();
    glTrack.movingMs = 0;
    glTrack.segments = [[]];
    glTrack.distance = 0;
    glTrack.elevation = 0;
    glTrack.altRef = null;
    glTrackWatch();
    glTrackWake(true);
    glTrackSave();
    glTrackRender();
}

function glTrackPause() {
    if (glTrack.state !== 'running') return;
    glTrack.movingMs += Date.now() - glTrack.resumedAt;
    glTrack.resumedAt = null;
    glTrack.state = 'paused';
    glTrackSave();
    glTrackRender();
}

function glTrackResume() {
    if (glTrack.state !== 'paused') return;
    glTrack.state = 'running';
    glTrack.resumedAt = Date.now();
    glTrack.segments.push([]); // the bit you moved while paused isn't counted
    glTrackWatch();
    glTrackWake(true);
    glTrackSave();
    glTrackRender();
}

// Keeps a long route under the server's limit by dropping every other point in the middle
function glTrackThin(segments, max) {
    var total = 0;
    $.each(segments, function (i, s) { total += s.length; });
    while (total > max) {
        total = 0;
        segments = segments.map(function (s) {
            var kept = s.filter(function (p, i) { return i === 0 || i === s.length - 1 || i % 2 === 0; });
            total += kept.length;
            return kept;
        });
    }
    return segments;
}

function glTrackFinish() {
    if (glTrack.state === 'running') glTrackPause();
    var secs = Math.round(glTrackMovingSeconds());
    var km = glTrack.distance / 1000;

    if (secs < 30) {
        GL.toast('info', 'That\'s under 30 seconds. Keep going a little longer, or discard it.');
        return;
    }

    var segments = glTrackThin(glTrack.segments.filter(function (s) { return s.length; }), 15000);
    $('#trackSaveType').val(glTrack.type);
    var onFoot = GL_CARDIO_STEP_TYPES.indexOf(glTrack.type) >= 0;
    $('#trackSaveStepsField').toggleClass('d-none', !onFoot).find('input').prop('disabled', !onFoot);
    $('#trackSaveStart').val(new Date(glTrack.startedAt).toISOString());
    $('#trackSaveDuration').val(secs);
    $('#trackSaveDistance').val(km >= 0.01 ? km.toFixed(3) : '');
    $('#trackSaveElevation').val(glTrack.elevation >= 1 ? Math.round(glTrack.elevation) : '');
    $('#trackSaveRoute').val(segments.length ? JSON.stringify(segments) : '');

    var bits = [glCardioClock(secs)];
    if (km >= 0.01) {
        bits.unshift(glCardioKm(km));
        var pace = glCardioPace(glTrack.type === 'Other' ? 'Run' : glTrack.type, secs, km);
        if (pace) bits.push(pace);
    }
    $('#trackSaveSummary').text(bits.join(' · '));
    $('#trackSaveName').attr('placeholder', glCardioTitle({ StartUtc: new Date(glTrack.startedAt).toISOString(), Type: glTrack.type }));
    if (km < 0.01) {
        GL.toast('warning', 'No distance was recorded, so this saves as time only. GPS may not have found you.');
    }
    bootstrap.Modal.getOrCreateInstance(document.getElementById('trackSaveModal')).show();
}

function glTrackReset() {
    glTrackUnwatch();
    glTrackWake(false);
    glTrackClearSaved();
    glTrack.state = 'idle';
    glTrack.segments = [];
    glTrack.distance = 0;
    glTrack.elevation = 0;
    glTrack.movingMs = 0;
    glTrackRedrawLines();
    glTrackRender();
}

// ---------------------------------------------------------------------------
// Page
// ---------------------------------------------------------------------------
$(function () {
    var $page = $('#trackPage');
    if (!$page.length) return;

    // Can this browser track at all?
    if (!window.isSecureContext) {
        glTrackNotice('<strong>GPS tracking needs a secure (https://) page.</strong> Browsers only share your location with secure sites. Open GymLedger with https:// to track live, or <a href="' + $page.data('cardio-url') + '">log the activity by hand</a>.', 'danger');
        $('#trackStart').prop('disabled', true);
        return;
    }
    if (!navigator.geolocation) {
        glTrackNotice('<strong>This browser can\'t share your location.</strong> Try Chrome, Safari or Edge on your phone, or <a href="' + $page.data('cardio-url') + '">log the activity by hand</a>.', 'danger');
        $('#trackStart').prop('disabled', true);
        return;
    }
    if (!window.L) {
        glTrackNotice('The map couldn\'t load (check your connection). Tracking still works; you\'ll see the route after saving.', 'info');
    }

    // Tell people up front if location is already blocked
    if (navigator.permissions && navigator.permissions.query) {
        navigator.permissions.query({ name: 'geolocation' }).then(function (p) {
            if (p.state === 'denied') glTrackOnError({ code: 1 });
            else if (p.state === 'prompt') glTrackGps('off', 'Your browser will ask to use your location when you start');
        }).catch(function () { });
    }

    // A track left over from a refresh or a crash
    var saved = glTrackLoadSaved();
    if (saved) {
        glTrack.type = saved.type;
        glTrack.startedAt = saved.startedAt;
        glTrack.movingMs = saved.movingMs || 0;
        glTrack.segments = saved.segments || [];
        glTrack.distance = saved.distance || 0;
        glTrack.elevation = saved.elevation || 0;
        glTrack.state = 'paused';
        $('input[name="trackType"][value="' + saved.type + '"]').prop('checked', true);
        var ago = Math.round((Date.now() - (saved.savedAt || saved.startedAt)) / 60000);
        glTrackNotice('<strong>Picked up where you left off.</strong> We found a ' + GL.escapeHtml(glCardioKm(glTrack.distance / 1000) || '0 km') +
            ' track from ' + (ago < 1 ? 'just now' : ago + ' minute' + (ago === 1 ? '' : 's') + ' ago') + '. Resume it, finish and save it, or discard it.', 'info');
        var first = null;
        $.each(glTrack.segments, function (i, s) { if (!first && s.length) first = s[0]; });
        if (first) {
            glTrackEnsureMap(first[0], first[1]);
            var b = [];
            $.each(glTrack.segments, function (i, s) { $.each(s, function (j, p) { b.push([p[0], p[1]]); }); });
            if (glTrack.map && b.length > 1) glTrack.map.fitBounds(b, { padding: [24, 24] });
        }
    }

    glTrackRender();
    glTrack.timer = setInterval(glTrackRender, 1000);

    $('#trackStart').on('click', glTrackStart);
    $('#trackPause').on('click', glTrackPause);
    $('#trackResume').on('click', glTrackResume);
    $('#trackFinish').on('click', glTrackFinish);

    $('#trackRecenter').on('click', function () {
        glTrack.follow = true;
        $(this).addClass('d-none');
        if (glTrack.marker) glTrack.map.panTo(glTrack.marker.getLatLng());
    });

    $('#trackKeepGoing').on('click', function () {
        bootstrap.Modal.getOrCreateInstance(document.getElementById('trackSaveModal')).hide();
        glTrackResume();
    });

    $('#trackDiscard').on('click', function () {
        GL.confirm({ title: 'Discard this activity?', message: 'The track is deleted from this device and not saved.', confirmText: 'Discard', danger: true }).then(function (ok) {
            if (!ok) return;
            bootstrap.Modal.getOrCreateInstance(document.getElementById('trackSaveModal')).hide();
            glTrackReset();
            glTrackNotice(null);
            GL.toast('info', 'Activity discarded');
        });
    });

    $('#trackSaveForm').on('submit', function (e) {
        e.preventDefault();
        GL.submitForm($(this), {
            onSuccess: function (res) {
                glTrackUnwatch();
                glTrackWake(false);
                glTrackClearSaved();
                glTrack.state = 'idle';
                GL.flash('success', res.responseText || 'Activity saved');
                var id = res.data && res.data.UniqueId;
                window.location.href = $page.data('cardio-url') + (id ? '?open=' + encodeURIComponent(id) : '');
            }
        });
    });

    // Back on screen: the wake lock is dropped whenever the page is hidden, so ask again
    document.addEventListener('visibilitychange', function () {
        if (document.visibilityState === 'visible' && glTrack.state === 'running') {
            glTrackWake(true);
            if (glTrack.lastFix && Date.now() - glTrack.lastFix.at > GL_TRACK_GAP * 1000) {
                GL.toast('warning', 'Location paused while the screen was off. The gap is joined in a straight line.');
            }
        }
        if (document.visibilityState === 'hidden') glTrackSave();
    });

    // Leaving mid-activity: the browser asks first (the track is kept either way)
    window.addEventListener('beforeunload', function (e) {
        if (glTrack.state === 'running' || glTrack.state === 'paused') {
            glTrackSave();
            e.preventDefault();
            e.returnValue = '';
        }
    });
});
