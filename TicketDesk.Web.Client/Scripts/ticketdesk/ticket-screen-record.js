// TODO: Added By Vishnu 07-10-2026
/**
 * Screen Video Recorder for TicketDesk
 * Allows recording screen (tab, window, full screen) with optional mic audio.
 * Displays preview, duration timer, pause/resume, and auto-uploads / attaches webm/mp4 video to tickets and chat editors.
 */
(function (window, $) {
    'use strict';

    var currentTargetEditorId = null;
    var mediaRecorder = null;
    var recordedChunks = [];
    var captureStream = null;
    var micStream = null;
    var combinedStream = null;
    var timerInterval = null;
    var secondsElapsed = 0;
    var recordedBlob = null;
    var recordedVideoUrl = null;
    // TODO: Added By Vishnu 07-10-2026 - Video Editing Addon state
    var videoDuration = 0;
    var trimStartTime = 0;
    var trimEndTime = 0;
    var isVideoMuted = false;
    var currentSpeed = 1.0;

    // Check browser support
    function isScreenRecordingSupported() {
        return !!(navigator.mediaDevices && navigator.mediaDevices.getDisplayMedia && window.MediaRecorder);
    }

    // Build Modal DOM dynamically once
    function ensureModalDom() {
        if ($('#screenRecordModal').length) return;

        var html = [
            '<div id="screenRecordModal" class="screen-record-modal-overlay" style="display:none;">',
            '  <div class="screen-record-modal-container">',
            '    <div class="screen-record-modal-header">',
            '      <div class="sr-header-title">',
            '        <span class="sr-record-indicator-dot"></span>',
            '        <svg width="20" height="20" viewBox="0 0 24 24" fill="none" stroke="#EF4444" stroke-width="2" stroke-linecap="round" stroke-linejoin="round">',
            '          <polygon points="23 7 16 12 23 17 23 7"></polygon>',
            '          <rect x="1" y="5" width="15" height="14" rx="2" ry="2"></rect>',
            '        </svg>',
            '        <span>Screen Video Recorder</span>',
            '      </div>',
            '      <button type="button" class="sr-close-btn" onclick="window.closeScreenRecordModal()" title="Close">&times;</button>',
            '    </div>',

            '    <div class="screen-record-body">',
            '      <!-- Video Preview Area -->',
            '      <div class="sr-preview-container">',
            '        <video id="srLivePreviewVideo" autoplay muted playsinline class="sr-video-element" style="display:none;"></video>',
            '        <video id="srPlaybackVideo" controls playsinline class="sr-video-element" style="display:none;"></video>',
            '        <div id="srPlaceholder" class="sr-placeholder">',
            '          <div class="sr-placeholder-icon">',
            '            <svg width="48" height="48" viewBox="0 0 24 24" fill="none" stroke="#94A3B8" stroke-width="1.6" stroke-linecap="round" stroke-linejoin="round">',
            '              <polygon points="23 7 16 12 23 17 23 7"></polygon>',
            '              <rect x="1" y="5" width="15" height="14" rx="2" ry="2"></rect>',
            '            </svg>',
            '          </div>',
            '          <p class="sr-placeholder-text">Click "Start Recording" to share your screen and record video.</p>',
            '          <p class="sr-placeholder-sub">Capture entire screen, window, or browser tab with optional mic audio.</p>',
            '        </div>',
            '      </div>',

            '      <!-- Recording Status Bar -->',
            '      <div id="srStatusBar" class="sr-status-bar" style="display:none;">',
            '        <div class="sr-status-left">',
            '          <span class="sr-pulse-dot"></span>',
            '          <span id="srStatusText" class="sr-status-text">Recording</span>',
            '          <span id="srTimerDisplay" class="sr-timer">00:00</span>',
            '        </div>',
            '        <div class="sr-status-right">',
            '          <button type="button" id="srBtnPause" class="sr-control-btn" onclick="window.togglePauseScreenRecord()" title="Pause Recording">',
            '            <svg width="14" height="14" viewBox="0 0 24 24" fill="currentColor"><rect x="6" y="4" width="4" height="16"></rect><rect x="14" y="4" width="4" height="16"></rect></svg>',
            '            <span id="srPauseBtnText">Pause</span>',
            '          </button>',
            '          <button type="button" id="srBtnStop" class="sr-control-btn sr-btn-danger" onclick="window.stopScreenRecord()" title="Finish Recording">',
            '            <svg width="14" height="14" viewBox="0 0 24 24" fill="currentColor"><rect x="4" y="4" width="16" height="16" rx="2"></rect></svg>',
            '            <span>Stop & Preview</span>',
            '          </button>',
            '        </div>',
            '      </div>',
            '    </div>',

            '    <!-- Bottom Footer Controls -->',
            '    <div class="screen-record-modal-footer">',
            '      <div class="sr-footer-left">',
            '        <label class="sr-checkbox-label" title="Record microphone voiceover with screen">',
            '          <input type="checkbox" id="srIncludeMicCheckbox" />',
            '          <svg width="15" height="15" viewBox="0 0 24 24" fill="none" stroke="#475569" stroke-width="2" stroke-linecap="round" stroke-linejoin="round" style="margin-right:2px;"><path d="M12 1a3 3 0 0 0-3 3v8a3 3 0 0 0 6 0V4a3 3 0 0 0-3-3z"></path><path d="M19 10v2a7 7 0 0 1-14 0v-2"></path><line x1="12" y1="19" x2="12" y2="23"></line><line x1="8" y1="23" x2="16" y2="23"></line></svg>',
            '          <span>Include Microphone Audio</span>',
            '        </label>',
            '        <label class="sr-checkbox-label" title="Auto-upload video as ticket attachment">',
            '          <input type="checkbox" id="srAttachCheckbox" checked />',
            '          <span>Attach to ticket files</span>',
            '        </label>',
            '      </div>',
            '      <div class="sr-footer-right">',
            '        <button type="button" class="sr-btn-cancel" onclick="window.closeScreenRecordModal()">Cancel</button>',
            '        <button type="button" id="srBtnStart" class="sr-btn-primary" onclick="window.startScreenRecording()">',
            '          <svg width="15" height="15" viewBox="0 0 24 24" fill="none" stroke="currentColor" stroke-width="2.2" stroke-linecap="round" stroke-linejoin="round"><circle cx="12" cy="12" r="10"></circle><polygon points="10 8 16 12 10 16 10 8" fill="currentColor"></polygon></svg>',
            '          <span>Start Recording</span>',
            '        </button>',
            '        <button type="button" id="srBtnInsert" class="sr-btn-success" style="display:none;" onclick="window.insertRecordedVideo()">',
            '          <svg width="15" height="15" viewBox="0 0 24 24" fill="none" stroke="currentColor" stroke-width="2.5" stroke-linecap="round" stroke-linejoin="round"><polyline points="20 6 9 17 4 12"></polyline></svg>',
            '          <span>Insert Video</span>',
            '        </button>',
            '        <button type="button" id="srBtnReRecord" class="sr-btn-secondary" style="display:none;" onclick="window.reRecordVideo()">',
            '          <svg width="14" height="14" viewBox="0 0 24 24" fill="none" stroke="currentColor" stroke-width="2" stroke-linecap="round" stroke-linejoin="round"><polyline points="1 4 1 10 7 10"></polyline><path d="M3.51 15a9 9 0 1 0 2.13-9.36L1 10"></path></svg>',
            '          <span>Re-record</span>',
            '        </button>',
            '      </div>',
            '    </div>',
            '  </div>',
            '</div>'
        ].join('\n');

        $('body').append(html);
    }

    function formatTime(totalSeconds) {
        var mins = Math.floor(totalSeconds / 60);
        var secs = totalSeconds % 60;
        return (mins < 10 ? '0' : '') + mins + ':' + (secs < 10 ? '0' : '') + secs;
    }

    function startTimer() {
        secondsElapsed = 0;
        $('#srTimerDisplay').text('00:00');
        clearInterval(timerInterval);
        timerInterval = setInterval(function () {
            secondsElapsed++;
            $('#srTimerDisplay').text(formatTime(secondsElapsed));
        }, 1000);
    }

    function stopTimer() {
        clearInterval(timerInterval);
        timerInterval = null;
    }

    function cleanupStreams() {
        if (captureStream) {
            captureStream.getTracks().forEach(function (t) { t.stop(); });
            captureStream = null;
        }
        if (micStream) {
            micStream.getTracks().forEach(function (t) { t.stop(); });
            micStream = null;
        }
        if (combinedStream) {
            combinedStream.getTracks().forEach(function (t) { t.stop(); });
            combinedStream = null;
        }
        var liveVideo = document.getElementById('srLivePreviewVideo');
        if (liveVideo) {
            liveVideo.srcObject = null;
        }
    }

    window.openScreenRecordModal = function (editorId) {
        if (!isScreenRecordingSupported()) {
            alert('Screen recording is not supported in this browser. Please use Chrome, Edge, or Firefox.');
            return;
        }
        currentTargetEditorId = editorId || 'quickCommentText';
        ensureModalDom();
        resetToInitialState();
        $('#screenRecordModal').fadeIn(200);
    };

    window.closeScreenRecordModal = function () {
        if (mediaRecorder && mediaRecorder.state !== 'inactive') {
            if (!confirm('Recording is still in progress. Stop and discard?')) {
                return;
            }
            try { mediaRecorder.stop(); } catch (e) { }
        }
        stopTimer();
        cleanupStreams();
        if (recordedVideoUrl) {
            try { URL.revokeObjectURL(recordedVideoUrl); } catch (e) { }
            recordedVideoUrl = null;
        }
        recordedBlob = null;
        recordedChunks = [];
        $('#screenRecordModal').fadeOut(150);
    };

    function resetToInitialState() {
        stopTimer();
        cleanupStreams();
        recordedBlob = null;
        recordedChunks = [];
        if (recordedVideoUrl) {
            try { URL.revokeObjectURL(recordedVideoUrl); } catch (e) { }
            recordedVideoUrl = null;
        }

        $('#srPlaceholder').show();
        $('#srLivePreviewVideo').hide();
        $('#srPlaybackVideo').hide();
        $('#srStatusBar').hide();
        $('#srBtnStart').show();
        $('#srBtnInsert').hide();
        $('#srBtnReRecord').hide();
        $('#srBtnPause').show();
        $('#srPauseBtnText').text('Pause');
        $('#srIncludeMicCheckbox').prop('disabled', false);
    }

    window.startScreenRecording = async function () {
        if (!isScreenRecordingSupported()) {
            alert('Screen recording is not supported in this browser.');
            return;
        }

        var includeMic = $('#srIncludeMicCheckbox').is(':checked');

        try {
            // 1. Get Screen Stream at native resolution and high framerate
            var displayMediaOptions = {
                video: {
                    cursor: 'always',
                    displaySurface: 'monitor',
                    frameRate: { ideal: 24, max: 30 },
                    width: { ideal: 1920, max: 1920 },
                    height: { ideal: 1080, max: 1080 }
                },
                audio: true,
                preferCurrentTab: false,
                selfBrowserSurface: 'exclude',
                surfaceSwitching: 'include'
            };


            captureStream = await navigator.mediaDevices.getDisplayMedia(displayMediaOptions);

            // Handle user clicking native browser "Stop sharing" bar
            captureStream.getVideoTracks()[0].onended = function () {
                if (mediaRecorder && mediaRecorder.state !== 'inactive') {
                    window.stopScreenRecord();
                }
            };

            var tracks = [...captureStream.getVideoTracks()];

            // 2. Optional Microphone
            if (includeMic) {
                try {
                    micStream = await navigator.mediaDevices.getUserMedia({ audio: true, video: false });
                    var micAudioTrack = micStream.getAudioTracks()[0];
                    if (micAudioTrack) {
                        tracks.push(micAudioTrack);
                    }
                } catch (micErr) {
                    console.warn('Microphone permission denied or unavailable:', micErr);
                }
            }

            // Include system audio if user shared audio tab/screen
            var systemAudioTracks = captureStream.getAudioTracks();
            if (systemAudioTracks.length > 0) {
                tracks.push(systemAudioTracks[0]);
            }

            combinedStream = new MediaStream(tracks);

            // Set up live preview
            var liveVideo = document.getElementById('srLivePreviewVideo');
            liveVideo.srcObject = combinedStream;
            liveVideo.muted = true; // prevent echo
            liveVideo.play();

            $('#srPlaceholder').hide();
            $('#srPlaybackVideo').hide();
            $('#srLivePreviewVideo').show();
            $('#srStatusBar').show();
            $('#srBtnStart').hide();
            $('#srIncludeMicCheckbox').prop('disabled', true);
            $('#srStatusText').text('Recording').removeClass('paused');

            // 3. Select best supported MIME type (VP9 provides better compression than VP8)
            var mimeType = 'video/webm;codecs=vp9,opus';
            if (!MediaRecorder.isTypeSupported(mimeType)) {
                mimeType = 'video/webm;codecs=vp8,opus';
                if (!MediaRecorder.isTypeSupported(mimeType)) {
                    mimeType = 'video/webm';
                    if (!MediaRecorder.isTypeSupported(mimeType)) {
                        mimeType = 'video/mp4';
                    }
                }
            }

            recordedChunks = [];
            var options = {
                mimeType: mimeType,
                videoBitsPerSecond: 1500000, // 1.5 Mbps - crisp text, still compact file
                audioBitsPerSecond: 96000
            };

            mediaRecorder = new MediaRecorder(combinedStream, options);

            mediaRecorder.ondataavailable = function (e) {
                if (e.data && e.data.size > 0) {
                    recordedChunks.push(e.data);
                }
            };

            mediaRecorder.onstop = function () {
                stopTimer();
                var actualType = mediaRecorder.mimeType || 'video/webm';
                recordedBlob = new Blob(recordedChunks, { type: actualType });

                if (recordedVideoUrl) {
                    try { URL.revokeObjectURL(recordedVideoUrl); } catch (e) { }
                }
                recordedVideoUrl = URL.createObjectURL(recordedBlob);

                // Switch preview to playback mode
                var playbackVideo = document.getElementById('srPlaybackVideo');
                playbackVideo.src = recordedVideoUrl;
                playbackVideo.load();

                $('#srLivePreviewVideo').hide();
                $('#srPlaceholder').hide();
                $('#srPlaybackVideo').show();
                $('#srStatusBar').hide();

                $('#srBtnInsert').show();
                $('#srBtnReRecord').show();

                cleanupStreams();
            };

            mediaRecorder.start(1000); // chunk every 1 sec
            startTimer();
        } catch (err) {
            console.warn('Screen recording start error:', err);
            cleanupStreams();
            resetToInitialState();
            if (err.name !== 'NotAllowedError') {
                alert('Could not start screen recording: ' + (err.message || err.name));
            }
        }
    };

    window.togglePauseScreenRecord = function () {
        if (!mediaRecorder) return;
        if (mediaRecorder.state === 'recording') {
            mediaRecorder.pause();
            clearInterval(timerInterval);
            $('#srStatusText').text('Paused').addClass('paused');
            $('#srPauseBtnText').text('Resume');
        } else if (mediaRecorder.state === 'paused') {
            mediaRecorder.resume();
            timerInterval = setInterval(function () {
                secondsElapsed++;
                $('#srTimerDisplay').text(formatTime(secondsElapsed));
            }, 1000);
            $('#srStatusText').text('Recording').removeClass('paused');
            $('#srPauseBtnText').text('Pause');
        }
    };

    window.stopScreenRecord = function () {
        if (mediaRecorder && mediaRecorder.state !== 'inactive') {
            mediaRecorder.stop();
        }
    };

    window.reRecordVideo = function () {
        resetToInitialState();
        window.startScreenRecording();
    };

    window.insertRecordedVideo = function () {
        if (!recordedBlob) return;

        var targetEditor = document.getElementById(currentTargetEditorId) || document.getElementById('quickCommentText') || document.getElementById('activityCommentEditor');
        var ticketId = null;
        if (targetEditor && targetEditor.getAttribute('data-ticket-id')) {
            ticketId = parseInt(targetEditor.getAttribute('data-ticket-id'), 10);
        }
        if (!ticketId) {
            var $tInput = $('input[name="ticketId"], #ticketId, input[name="id"]');
            if ($tInput.length && $tInput.val()) {
                ticketId = parseInt($tInput.val(), 10);
            }
        }

        var tempId = $('input[name="tempId"]').val() || $('#tempId').val() || '';
        var ext = recordedBlob.type.indexOf('mp4') !== -1 ? '.mp4' : '.webm';
        var fileName = 'ScreenRecord_' + Date.now() + ext;

        var $insertBtn = $('#srBtnInsert');
        $insertBtn.prop('disabled', true).html('<span>Uploading Video...</span>');

        uploadRecordedVideo(recordedBlob, fileName, tempId, ticketId, function (serverUrl, actualFileName) {
            $insertBtn.prop('disabled', false).html('<svg width="15" height="15" viewBox="0 0 24 24" fill="none" stroke="currentColor" stroke-width="2.5" stroke-linecap="round" stroke-linejoin="round"><polyline points="20 6 9 17 4 12"></polyline></svg> <span>Insert Video</span>');

            var mediaUrl = serverUrl || recordedVideoUrl;
            var displayFileName = actualFileName || fileName;

            if (targetEditor) {
                targetEditor.focus();
                var videoHtml = [
                    '<p>',
                    '  <video controls style="max-width:100%; border-radius:8px; margin:8px 0; box-shadow:0 2px 8px rgba(0,0,0,0.12);" preload="metadata">',
                    '    <source src="' + mediaUrl + '" type="' + recordedBlob.type + '">',
                    '    Your browser does not support HTML5 video.',
                    '  </video>',
                    '</p>',
                    '<p><small style="color:#64748B;">&#127916; ' + displayFileName + ' (' + formatTime(secondsElapsed) + ')</small></p>',
                    '<p><br></p>'
                ].join('');

                try {
                    document.execCommand('insertHTML', false, videoHtml);
                } catch (e) {
                    targetEditor.innerHTML += videoHtml;
                }
            }

            $('#screenRecordModal').fadeOut(150);
        });
    };

    function uploadRecordedVideo(blob, fileName, tempId, ticketId, callback) {
        var formData = new FormData();
        var uploadParams = [];

        if (tempId) {
            uploadParams.push('tempId=' + encodeURIComponent(tempId));
        } else {
            // Generate temporary Guid if neither was provided
            var autoTemp = 'xxxxxxxx-xxxx-4xxx-yxxx-xxxxxxxxxxxx'.replace(/[xy]/g, function (c) {
                var r = Math.random() * 16 | 0, v = c === 'x' ? r : (r & 0x3 | 0x8);
                return v.toString(16);
            });
            tempId = autoTemp;
            uploadParams.push('tempId=' + encodeURIComponent(tempId));
        }

        formData.append('file', blob, fileName);

        var url = '/file/uploadMedia' + (uploadParams.length ? '?' + uploadParams.join('&') : '');

        $.ajax({
            url: url,
            type: 'POST',
            data: formData,
            processData: false,
            contentType: false,
            success: function (res) {
                console.log('Screen recording attachment uploaded:', res);
                var resolvedUrl = null;
                var savedName = fileName;

                if (res && res.data) {
                    savedName = res.data.fileName || fileName;
                    if (ticketId && ticketId > 0) {
                        resolvedUrl = '/file/media/' + encodeURIComponent(ticketId) + '/' + encodeURIComponent(savedName);
                    } else if (tempId) {
                        resolvedUrl = '/file/media/pending/' + encodeURIComponent(tempId) + '/' + encodeURIComponent(savedName);
                    }
                } else if (ticketId && ticketId > 0) {
                    resolvedUrl = '/file/media/' + encodeURIComponent(ticketId) + '/' + encodeURIComponent(fileName);
                } else if (tempId) {
                    resolvedUrl = '/file/media/pending/' + encodeURIComponent(tempId) + '/' + encodeURIComponent(fileName);
                }

                // Refresh dropzone attachment cards if open on page
                var $zone = $("div#attachmentsDropZone");
                if ($zone.length && $zone[0].dropzone && window.ticketFileUploader) {
                    var config = $zone.data('uploaderConfig');
                    if (config) window.ticketFileUploader.activate(config);
                }

                if (callback) callback(resolvedUrl, savedName);
            },
            error: function (err) {
                console.warn('Video upload error:', err);
                if (callback) callback(null, fileName);
            }
        });
    }

    $(document).ready(function () {
        ensureModalDom();
    });
})(window, window.jQuery);