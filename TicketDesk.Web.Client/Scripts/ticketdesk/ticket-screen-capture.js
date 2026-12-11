// TODO: Added By Vishnu 07-10-2026
/**
 * Screen Capture & Annotation Editor for TicketDesk
 * Features:
 * - Direct Screen capture pre-filtering: displays Surface: 'monitor' so Chrome/Edge restricts or defaults directly to Entire Screen.
 *   Also provides a built-in "Capture Entire Screen" button.
 * - Arrow tool with end-point inline Comment Box:
 *   When you drag an arrow, an inline input pops up at the end of the arrow so you can type your note right away!
 * - Annotation Tools:
 *     - Arrow (with optional note/comment text at the tip)
 *     - Rectangle Box
 *     - Text annotation
 *     - Freehand Pen / Marker
 *     - Undo last action
 *     - Clear all
 * - Direct insertion into active editor
 * - Auto-upload to ticket attachments
 */
(function (window, $) {
    'use strict';

    var currentTargetEditorId = null;
    var rawCapturedImage = null; // Image element
    var drawingCanvas = null;
    var drawCtx = null;
    var activeTool = 'arrow'; // arrow | rect | text | pen
    var activeColor = '#EF4444'; // Red default
    var activeLineWidth = 3;

    var historyStack = [];
    var redoStack = [];
    var isDrawing = false;
    var startX = 0;
    var startY = 0;
    var pendingArrowItem = null;
    var currentZoom = 1.0;
    var minZoom = 0.25;
    var maxZoom = 4.0;

    function addHistoryAction(action) {
        historyStack.push(action);
        redoStack = []; // Clear redo stack whenever a new action is performed
    }

    // Build Modal DOM dynamically once
    function ensureModalDom() {
        if ($('#screenCaptureModal').length) return;

        var html = [
            '<div id="screenCaptureModal" class="screen-capture-modal-overlay" style="display:none;">',
            '  <div class="screen-capture-modal-container">',
            '    <div class="screen-capture-modal-header">',
            '      <div class="sc-header-title">',
            '        <svg width="20" height="20" viewBox="0 0 24 24" fill="none" stroke="#2563EB" stroke-width="2" stroke-linecap="round" stroke-linejoin="round">',
            '          <path d="M23 19a2 2 0 0 1-2 2H3a2 2 0 0 1-2-2V8a2 2 0 0 1 2-2h4l2-3h6l2 3h4a2 2 0 0 1 2 2z"></path>',
            '          <circle cx="12" cy="13" r="4"></circle>',
            '        </svg>',
            '        <span>Screen Capture & Annotation Editor</span>',
            '      </div>',
            '      <button type="button" class="sc-close-btn" onclick="window.closeScreenCaptureModal()" title="Close">&times;</button>',
            '    </div>',
            '    <div class="screen-capture-toolbar">',
            '      <div class="sc-tool-group">',
            '        <button type="button" class="sc-tool-btn active" data-tool="arrow" title="Draw Arrow with note">',
            '          <svg width="18" height="18" viewBox="0 0 24 24" fill="none" stroke="currentColor" stroke-width="2" stroke-linecap="round" stroke-linejoin="round"><line x1="5" y1="12" x2="19" y2="12"></line><polyline points="12 5 19 12 12 19"></polyline></svg>',
            '          <span>Arrow</span>',
            '        </button>',
            '        <button type="button" class="sc-tool-btn" data-tool="rect" title="Rectangle Box">',
            '          <svg width="18" height="18" viewBox="0 0 24 24" fill="none" stroke="currentColor" stroke-width="2" stroke-linecap="round" stroke-linejoin="round"><rect x="3" y="3" width="18" height="18" rx="2" ry="2"></rect></svg>',
            '          <span>Box</span>',
            '        </button>',
            '        <button type="button" class="sc-tool-btn" data-tool="text" title="Add Text">',
            '          <svg width="18" height="18" viewBox="0 0 24 24" fill="none" stroke="currentColor" stroke-width="2" stroke-linecap="round" stroke-linejoin="round"><polyline points="4 7 4 4 20 4 20 7"></polyline><line x1="9" y1="20" x2="15" y2="20"></line><line x1="12" y1="4" x2="12" y2="20"></line></svg>',
            '          <span>Text</span>',
            '        </button>',
            '        <button type="button" class="sc-tool-btn" data-tool="pen" title="Freehand Pen">',
            '          <svg width="18" height="18" viewBox="0 0 24 24" fill="none" stroke="currentColor" stroke-width="2" stroke-linecap="round" stroke-linejoin="round"><path d="M12 19l7-7 3 3-7 7-3-3z"></path><path d="M18 13l-1.5-7.5L2 2l3.5 14.5L13 18l5-5z"></path></svg>',
            '          <span>Pen</span>',
            '        </button>',
            '      </div>',
            '      <span class="sc-divider"></span>',
            '      <div class="sc-tool-group">',
            '        <div class="sc-color-picker-wrap" title="Color">',
            '          <span class="sc-color-circle" style="background:#EF4444;"></span>',
            '          <input type="color" id="scColorInput" value="#EF4444" />',
            '        </div>',
            '        <select id="scStrokeWidth" class="sc-select" title="Line Thickness">',
            '          <option value="2">Thin (2px)</option>',
            '          <option value="3" selected>Normal (3px)</option>',
            '          <option value="5">Thick (5px)</option>',
            '          <option value="8">Extra (8px)</option>',
            '        </select>',
            '      </div>',
            '      <span class="sc-divider"></span>',
            '      <div class="sc-tool-group">',
            '        <button type="button" class="sc-tool-btn" id="btnScUndo" title="Undo (Ctrl+Z)">',
            '          <svg width="17" height="17" viewBox="0 0 24 24" fill="none" stroke="currentColor" stroke-width="2" stroke-linecap="round" stroke-linejoin="round"><polyline points="1 4 1 10 7 10"></polyline><path d="M3.51 15a9 9 0 1 0 2.13-9.36L1 10"></path></svg>',
            '          <span>Undo</span>',
            '        </button>',
            '        <button type="button" class="sc-tool-btn" id="btnScRedo" title="Redo (Ctrl+Y)">',
            '          <svg width="17" height="17" viewBox="0 0 24 24" fill="none" stroke="currentColor" stroke-width="2" stroke-linecap="round" stroke-linejoin="round"><polyline points="23 4 23 10 17 10"></polyline><path d="M20.49 15a9 9 0 1 1-2.12-9.36L23 10"></path></svg>',
            '          <span>Redo</span>',
            '        </button>',
            '        <button type="button" class="sc-tool-btn" id="btnScClear" title="Clear All Annotations">',
            '          <svg width="17" height="17" viewBox="0 0 24 24" fill="none" stroke="currentColor" stroke-width="2" stroke-linecap="round" stroke-linejoin="round"><polyline points="3 6 5 6 21 6"></polyline><path d="M19 6v14a2 2 0 0 1-2 2H7a2 2 0 0 1-2-2V6m3 0V4a2 2 0 0 1 2-2h4a2 2 0 0 1 2 2v2"></path></svg>',
            '          <span>Clear</span>',
            '        </button>',
            '        <button type="button" class="sc-tool-btn" id="btnScRecapture" title="Capture Entire Screen Again">',
            '          <svg width="17" height="17" viewBox="0 0 24 24" fill="none" stroke="currentColor" stroke-width="2" stroke-linecap="round" stroke-linejoin="round"><path d="M23 19a2 2 0 0 1-2 2H3a2 2 0 0 1-2-2V8a2 2 0 0 1 2-2h4l2-3h6l2 3h4a2 2 0 0 1 2 2z"></path><circle cx="12" cy="13" r="4"></circle></svg>',
            '          <span>Recapture</span>',
            '        </button>',
            '      </div>',
            '      <span class="sc-divider"></span>',
            '      <div class="sc-tool-group sc-zoom-group">',
            '        <button type="button" class="sc-tool-btn sc-btn-icon-only" id="btnScZoomOut" title="Zoom Out (Mouse Wheel Down)">',
            '          <svg width="15" height="15" viewBox="0 0 24 24" fill="none" stroke="currentColor" stroke-width="2.2" stroke-linecap="round" stroke-linejoin="round"><circle cx="11" cy="11" r="8"></circle><line x1="21" y1="21" x2="16.65" y2="16.65"></line><line x1="8" y1="11" x2="14" y2="11"></line></svg>',
            '        </button>',
            '        <span class="sc-zoom-level-label" id="scZoomLevelLabel" title="Reset Zoom">100%</span>',
            '        <button type="button" class="sc-tool-btn sc-btn-icon-only" id="btnScZoomIn" title="Zoom In (Mouse Wheel Up)">',
            '          <svg width="15" height="15" viewBox="0 0 24 24" fill="none" stroke="currentColor" stroke-width="2.2" stroke-linecap="round" stroke-linejoin="round"><circle cx="11" cy="11" r="8"></circle><line x1="21" y1="21" x2="16.65" y2="16.65"></line><line x1="11" y1="8" x2="11" y2="14"></line><line x1="8" y1="11" x2="14" y2="11"></line></svg>',
            '        </button>',
            '        <button type="button" class="sc-tool-btn" id="btnScZoomReset" title="Reset Zoom (Fit to Screen)">',
            '          <span>Fit</span>',
            '        </button>',
            '      </div>',
            '    </div>',
            '    <div class="screen-capture-canvas-wrapper" id="scCanvasContainer">',
            '      <div class="sc-canvas-inner-wrap" id="scCanvasInnerWrap">',
            '        <canvas id="scDrawCanvas"></canvas>',
            '        <div id="scArrowCommentBox" class="sc-arrow-comment-box" style="display:none;">',
            '          <textarea id="scArrowCommentInput" placeholder="Add comment text..." rows="2" autocomplete="off"></textarea>',
            '          <div class="sc-arrow-comment-actions">',
            '            <button type="button" id="btnSaveArrowComment" title="Save Note (Ctrl+Enter)">',
            '              <svg width="14" height="14" viewBox="0 0 24 24" fill="none" stroke="currentColor" stroke-width="3" stroke-linecap="round" stroke-linejoin="round"><polyline points="20 6 9 17 4 12"></polyline></svg>',
            '            </button>',
            '            <button type="button" id="btnCancelArrowComment" title="Cancel">&times;</button>',
            '          </div>',
            '        </div>',
            '      </div>',
            '    </div>',
            '    <div class="screen-capture-modal-footer">',
            '      <div class="sc-footer-left">',
            '        <label class="sc-checkbox-label">',
            '          <input type="checkbox" id="scAttachCheckbox" checked />',
            '          <span>Also save as ticket attachment</span>',
            '        </label>',
            '      </div>',
            '      <div class="sc-footer-right">',
            '        <button type="button" class="sc-btn-cancel" onclick="window.closeScreenCaptureModal()">Cancel</button>',
            '        <button type="button" class="sc-btn-insert" id="btnScInsert">',
            '          <svg width="16" height="16" viewBox="0 0 24 24" fill="none" stroke="currentColor" stroke-width="2" stroke-linecap="round" stroke-linejoin="round"><path d="M5 12h14"></path><path d="M12 5l7 7-7 7"></path></svg>',
            '          <span>Insert into Editor</span>',
            '        </button>',
            '      </div>',
            '    </div>',
            '  </div>',
            '</div>'
        ].join('');

        $('body').append(html);
        bindModalEvents();
    }

    function bindModalEvents() {
        // Tool buttons
        $('.sc-tool-btn[data-tool]').on('click', function () {
            $('.sc-tool-btn[data-tool]').removeClass('active');
            $(this).addClass('active');
            activeTool = $(this).data('tool');
            closeArrowCommentBox();
        });

        // Color input
        $('#scColorInput').on('input change', function () {
            activeColor = $(this).val();
            $('.sc-color-circle').css('background', activeColor);
        });

        // Stroke width
        $('#scStrokeWidth').on('change', function () {
            activeLineWidth = parseInt($(this).val(), 10) || 3;
        });

        // Undo
        $('#btnScUndo').on('click', function () {
            undoAction();
        });

        // Redo
        $('#btnScRedo').on('click', function () {
            redoAction();
        });

        // Clear
        $('#btnScClear').on('click', function () {
            closeArrowCommentBox();
            if (historyStack.length > 0) {
                historyStack = [];
                redoStack = [];
                redrawFromHistory();
            }
        });

        // Recapture
        $('#btnScRecapture').on('click', function () {
            closeArrowCommentBox();
            startCapture(currentTargetEditorId);
        });

        // Insert
        $('#btnScInsert').on('click', function () {
            debugger
            closeArrowCommentBox(true);
            insertAnnotatedImage();
        });

        // Arrow comment submit
        $('#btnSaveArrowComment').on('click', function () {
            saveArrowComment();
        });

        $('#btnCancelArrowComment').on('click', function () {
            closeArrowCommentBox();
        });

        $('#scArrowCommentInput').on('keydown', function (e) {
            if (e.key === 'Enter' && !e.shiftKey) {
                e.preventDefault();
                saveArrowComment();
            } else if (e.key === 'Escape') {
                closeArrowCommentBox();
            }
        });

        // Global Undo (Ctrl+Z) & Redo (Ctrl+Y or Ctrl+Shift+Z) shortcuts when modal is open
        $(document).off('keydown.scHotkeys').on('keydown.scHotkeys', function (e) {
            if (!$('#screenCaptureModal').is(':visible')) return;
            // Ignore if typing inside the comment note textarea
            if ($(e.target).is('#scArrowCommentInput')) return;

            var isCtrl = e.ctrlKey || e.metaKey;
            if (isCtrl && (e.key === 'z' || e.key === 'Z')) {
                e.preventDefault();
                if (e.shiftKey) {
                    redoAction();
                } else {
                    undoAction();
                }
            } else if (isCtrl && (e.key === 'y' || e.key === 'Y')) {
                e.preventDefault();
                redoAction();
            }
        });

        // Zoom controls
        $('#btnScZoomIn').on('click', function () {
            zoomAtCenter(1.2);
        });

        $('#btnScZoomOut').on('click', function () {
            zoomAtCenter(0.8);
        });

        $('#btnScZoomReset, #scZoomLevelLabel').on('click', function () {
            resetZoom();
        });

        // Mouse Wheel Zoom on Canvas Wrapper
        $('#scCanvasContainer').off('wheel').on('wheel', function (e) {
            e.preventDefault();
            var origEvent = e.originalEvent || e;
            var delta = origEvent.deltaY;

            // Zoom In if wheel scroll up (delta < 0), Zoom Out if wheel scroll down (delta > 0)
            var factor = delta < 0 ? 1.15 : 0.85;

            var container = this;
            var cRect = container.getBoundingClientRect();
            var mouseClientX = origEvent.clientX;
            var mouseClientY = origEvent.clientY;

            // Zoom centered around current mouse cursor position
            zoomAtPoint(factor, mouseClientX, mouseClientY);
        });

        // Canvas interactions
        setupCanvasDrawing();
    }

    function applyZoom() {
        var $inner = $('#scCanvasInnerWrap');
        if (!$inner.length) return;

        // Apply CSS transform scale smoothly
        $inner.css({
            'transform': 'scale(' + currentZoom + ')',
            'transform-origin': 'center center'
        });

        var pct = Math.round(currentZoom * 100) + '%';
        $('#scZoomLevelLabel').text(pct);
    }

    function zoomAtCenter(factor) {
        var newZoom = Math.max(minZoom, Math.min(maxZoom, currentZoom * factor));
        if (Math.abs(newZoom - currentZoom) < 0.001) return;
        currentZoom = newZoom;
        applyZoom();
    }

    function resetZoom() {
        currentZoom = 1.0;
        applyZoom();
        var $wrapper = $('#scCanvasContainer');
        var $inner = $('#scCanvasInnerWrap');
        if ($wrapper.length && $inner.length) {
            // Scroll to center
            var scrollX = ($inner.outerWidth() - $wrapper.width()) / 2;
            var scrollY = ($inner.outerHeight() - $wrapper.height()) / 2;
            $wrapper.scrollLeft(Math.max(0, scrollX));
            $wrapper.scrollTop(Math.max(0, scrollY));
        }
    }

    function zoomAtPoint(factor, clientX, clientY) {
        var $wrapper = $('#scCanvasContainer');
        var $inner = $('#scCanvasInnerWrap');
        if (!$wrapper.length || !$inner.length) return;

        var prevZoom = currentZoom;
        var nextZoom = Math.max(minZoom, Math.min(maxZoom, prevZoom * factor));
        if (Math.abs(nextZoom - prevZoom) < 0.001) return;

        var wRect = $wrapper[0].getBoundingClientRect();
        var mouseRelX = clientX - wRect.left + $wrapper.scrollLeft();
        var mouseRelY = clientY - wRect.top + $wrapper.scrollTop();

        var ratio = nextZoom / prevZoom;

        currentZoom = nextZoom;
        applyZoom();

        // Adjust scroll position so point under mouse remains anchored
        var newScrollLeft = mouseRelX * ratio - (clientX - wRect.left);
        var newScrollTop = mouseRelY * ratio - (clientY - wRect.top);

        $wrapper.scrollLeft(newScrollLeft);
        $wrapper.scrollTop(newScrollTop);
    }

    function undoAction() {
        closeArrowCommentBox();
        if (historyStack.length > 0) {
            var item = historyStack.pop();
            redoStack.push(item);
            redrawFromHistory();
        }
    }

    function redoAction() {
        closeArrowCommentBox();
        if (redoStack.length > 0) {
            var item = redoStack.pop();
            historyStack.push(item);
            redrawFromHistory();
        }
    }

    function saveArrowComment() {
        var text = $('#scArrowCommentInput').val().trim();
        if (pendingArrowItem) {
            if (text) {
                pendingArrowItem.text = text;
            }
            addHistoryAction(pendingArrowItem);
            pendingArrowItem = null;
        }
        closeArrowCommentBox();
        redrawFromHistory();
    }

    function closeArrowCommentBox(commitIfAny) {
        if (commitIfAny && pendingArrowItem) {
            var text = $('#scArrowCommentInput').val().trim();
            if (text) pendingArrowItem.text = text;
            addHistoryAction(pendingArrowItem);
            pendingArrowItem = null;
        } else if (pendingArrowItem) {
            // Commit arrow even without text if user cancelled comment box
            addHistoryAction(pendingArrowItem);
            pendingArrowItem = null;
        }
        $('#scArrowCommentBox').hide();
        $('#scArrowCommentInput').val('');
        redrawFromHistory();
    }

    function snapToAxis(x1, y1, x, y, e) {
        if (!e || !e.shiftKey) return { x: x, y: y };
        var dx = Math.abs(x - x1);
        var dy = Math.abs(y - y1);
        if (dx >= dy) {
            return { x: x, y: y1 }; // Snap to horizontal
        } else {
            return { x: x1, y: y }; // Snap to vertical
        }
    }

    function setupCanvasDrawing() {
        var canvas = document.getElementById('scDrawCanvas');
        if (!canvas) return;

        $(canvas).off('mousedown');
        $(document).off('mousemove.scDraw mouseup.scDraw');

        var tempDrawingState = null;

        $(canvas).on('mousedown', function (e) {
            closeArrowCommentBox(true);

            var rect = canvas.getBoundingClientRect();
            var scaleX = canvas.width / rect.width;
            var scaleY = canvas.height / rect.height;

            startX = Math.max(0, Math.min(canvas.width, (e.clientX - rect.left) * scaleX));
            startY = Math.max(0, Math.min(canvas.height, (e.clientY - rect.top) * scaleY));
            isDrawing = true;

            if (activeTool === 'text') {
                isDrawing = false;
                promptAddText(startX, startY);
                return;
            }

            if (activeTool === 'pen') {
                tempDrawingState = {
                    tool: 'pen',
                    color: activeColor,
                    width: activeLineWidth,
                    points: [{ x: startX, y: startY }]
                };
            }
        });

        // Listen on document for smooth drag even when cursor leaves canvas bounds
        $(document).on('mousemove.scDraw', function (e) {
            if (!isDrawing) return;

            var rect = canvas.getBoundingClientRect();
            var scaleX = canvas.width / rect.width;
            var scaleY = canvas.height / rect.height;

            // Clamp raw coordinates to canvas bounds
            var currentX = Math.max(0, Math.min(canvas.width, (e.clientX - rect.left) * scaleX));
            var currentY = Math.max(0, Math.min(canvas.height, (e.clientY - rect.top) * scaleY));

            redrawFromHistory();

            drawCtx.save();
            drawCtx.strokeStyle = activeColor;
            drawCtx.fillStyle = activeColor;
            drawCtx.lineWidth = activeLineWidth;
            drawCtx.lineCap = 'round';
            drawCtx.lineJoin = 'round';

            if (activeTool === 'arrow') {
                var snapped = snapToAxis(startX, startY, currentX, currentY, e);
                // Point arrow from current cursor (snapped.x, snapped.y) towards target element at (startX, startY)
                drawArrow(drawCtx, startX, startY, snapped.x, snapped.y, activeLineWidth, activeColor);
            } else if (activeTool === 'rect') {
                drawRect(drawCtx, startX, startY, currentX, currentY, activeLineWidth, activeColor);
            } else if (activeTool === 'pen' && tempDrawingState) {
                tempDrawingState.points.push({ x: currentX, y: currentY });
                drawPen(drawCtx, tempDrawingState);
            }

            drawCtx.restore();
        });

        $(document).on('mouseup.scDraw', function (e) {
            if (!isDrawing) return;
            isDrawing = false;

            var rect = canvas.getBoundingClientRect();
            var scaleX = canvas.width / rect.width;
            var scaleY = canvas.height / rect.height;

            // Clamp to canvas bounds so arrow heads never get cut off
            var endX = Math.max(0, Math.min(canvas.width, (e.clientX - rect.left) * scaleX));
            var endY = Math.max(0, Math.min(canvas.height, (e.clientY - rect.top) * scaleY));

            if (activeTool === 'arrow') {
                var snappedEnd = snapToAxis(startX, startY, endX, endY, e);
                endX = snappedEnd.x;
                endY = snappedEnd.y;

                // Ignore accidental clicks / micro-drags under 10px
                if (Math.hypot(endX - startX, endY - startY) >= 10) {
                    pendingArrowItem = {
                        tool: 'arrow',
                        x1: startX,
                        y1: startY,
                        x2: endX,
                        y2: endY,
                        width: activeLineWidth,
                        color: activeColor,
                        text: ''
                    };

                    // Place the comment box at the end point where user released the drag
                    var cssEndX = (endX / scaleX);
                    var cssEndY = (endY / scaleY);
                    showArrowCommentBox(cssEndX, cssEndY);
                }
            } else if (activeTool === 'rect') {
                if (Math.abs(endX - startX) > 5 && Math.abs(endY - startY) > 5) {
                    addHistoryAction({
                        tool: 'rect',
                        x1: startX,
                        y1: startY,
                        x2: endX,
                        y2: endY,
                        width: activeLineWidth,
                        color: activeColor
                    });
                }
            } else if (activeTool === 'pen' && tempDrawingState) {
                if (tempDrawingState.points.length > 1) {
                    addHistoryAction(tempDrawingState);
                }
                tempDrawingState = null;
            }

            redrawFromHistory();
        });
    }

    function showArrowCommentBox(cssX, cssY) {
        var $box = $('#scArrowCommentBox');
        var canvas = document.getElementById('scDrawCanvas');
        if (!canvas) return;

        var boxW = 240;
        var boxH = 65;

        // Anchor neatly around the comment text box position and strictly clamp inside canvas viewport
        var posX = Math.max(10, Math.min(canvas.clientWidth - boxW - 10, cssX - (boxW / 2)));
        var posY = Math.max(10, Math.min(canvas.clientHeight - boxH - 10, cssY - (boxH / 2)));

        $box.css({
            left: posX + 'px',
            top: posY + 'px'
        }).fadeIn(120);

        setTimeout(function () {
            $('#scArrowCommentInput').focus();
        }, 50);
    }

    function promptAddText(x, y) {
        var text = prompt('Enter annotation text:');
        if (text && text.trim()) {
            addHistoryAction({
                tool: 'text',
                x: x,
                y: y,
                text: text.trim(),
                color: activeColor,
                fontSize: Math.max(16, activeLineWidth * 5)
            });
            redrawFromHistory();
        }
    }

    function drawArrow(ctx, fromx, fromy, tox, toy, lineWidth, color, text) {
        if (!text) {
            // Arrow pointing from current drag cursor (tox, toy) to the target element (fromx, fromy)
            drawArrowShaftAndHead(ctx, tox, toy, fromx, fromy, lineWidth, color);
            return;
        }

        // Callout Arrow:
        // (fromx, fromy) is the Arrow Pointer Tip pointing directly at the target element
        // (tox, toy) is the Callout Text Box position where drag ended
        var lines = text.split('\n');
        var fontSize = 14;
        var lineHeight = 20;
        ctx.font = '600 ' + fontSize + 'px -apple-system, BlinkMacSystemFont, "Segoe UI", Roboto, sans-serif';

        var paddingX = 12;
        var paddingY = 8;
        var maxLineWidth = 0;
        for (var i = 0; i < lines.length; i++) {
            var w = ctx.measureText(lines[i]).width;
            if (w > maxLineWidth) maxLineWidth = w;
        }

        var boxWidth = Math.max(60, maxLineWidth + (paddingX * 2));
        var boxHeight = Math.max(34, (lines.length * lineHeight) + (paddingY * 2));

        // Position callout text box around the end point (tox, toy)
        var boxX = tox - (boxWidth / 2);
        var boxY = toy - (boxHeight / 2);

        // Keep inside canvas bounds
        if (boxX < 10) boxX = 10;
        if (boxX + boxWidth > ctx.canvas.width - 10) boxX = ctx.canvas.width - boxWidth - 10;
        if (boxY < 10) boxY = 10;
        if (boxY + boxHeight > ctx.canvas.height - 10) boxY = ctx.canvas.height - boxHeight - 10;

        // Find intersection point on the text box perimeter towards the target tip (fromx, fromy)
        var boxCenter = { x: boxX + (boxWidth / 2), y: boxY + (boxHeight / 2) };
        var startPoint = getRectIntersection(boxCenter.x, boxCenter.y, boxWidth, boxHeight, fromx, fromy);

        // Draw arrow shaft and arrowhead from the box edge pointing towards target (fromx, fromy)
        drawArrowShaftAndHead(ctx, startPoint.x, startPoint.y, fromx, fromy, lineWidth, color);

        // Draw Callout Box (attached at the base of the arrow)
        ctx.save();
        ctx.shadowColor = 'rgba(0,0,0,0.3)';
        ctx.shadowBlur = 8;
        ctx.shadowOffsetY = 2;

        ctx.fillStyle = '#FFFFFF';
        ctx.strokeStyle = color;
        ctx.lineWidth = Math.max(2, lineWidth);

        ctx.beginPath();
        roundRect(ctx, boxX, boxY, boxWidth, boxHeight, 8);
        ctx.fill();
        ctx.stroke();
        ctx.restore();

        // Render Callout Text inside the box
        ctx.save();
        ctx.fillStyle = '#0F172A';
        ctx.textBaseline = 'top';
        for (var j = 0; j < lines.length; j++) {
            ctx.fillText(lines[j], boxX + paddingX, boxY + paddingY + (j * lineHeight));
        }
        ctx.restore();
    }

    function drawArrowShaftAndHead(ctx, fromx, fromy, tox, toy, lineWidth, color) {
        var headlen = Math.max(14, lineWidth * 4);
        var angle = Math.atan2(toy - fromy, tox - fromx);

        ctx.beginPath();
        ctx.strokeStyle = color;
        ctx.fillStyle = color;
        ctx.lineWidth = lineWidth;
        ctx.lineCap = 'round';
        ctx.moveTo(fromx, fromy);
        ctx.lineTo(tox, toy);
        ctx.stroke();

        // Arrow head pointing at (tox, toy)
        ctx.beginPath();
        ctx.moveTo(tox, toy);
        ctx.lineTo(tox - headlen * Math.cos(angle - Math.PI / 6), toy - headlen * Math.sin(angle - Math.PI / 6));
        ctx.lineTo(tox - headlen * Math.cos(angle + Math.PI / 6), toy - headlen * Math.sin(angle + Math.PI / 6));
        ctx.closePath();
        ctx.fill();
    }

    function getRectIntersection(cx, cy, w, h, targetX, targetY) {
        var dx = targetX - cx;
        var dy = targetY - cy;
        if (dx === 0 && dy === 0) return { x: cx, y: cy };

        var halfW = w / 2;
        var halfH = h / 2;

        var tan = Math.abs(dy / (dx || 0.0001));
        var rectTan = halfH / halfW;

        var sx, sy;
        if (tan <= rectTan) {
            sx = dx > 0 ? halfW : -halfW;
            sy = sx * (dy / dx);
        } else {
            sy = dy > 0 ? halfH : -halfH;
            sx = sy * (dx / dy);
        }

        return { x: cx + sx, y: cy + sy };
    }

    function roundRect(ctx, x, y, width, height, radius) {
        ctx.moveTo(x + radius, y);
        ctx.lineTo(x + width - radius, y);
        ctx.quadraticCurveTo(x + width, y, x + width, y + radius);
        ctx.lineTo(x + width, y + height - radius);
        ctx.quadraticCurveTo(x + width, y + height, x + width - radius, y + height);
        ctx.lineTo(x + radius, y + height);
        ctx.quadraticCurveTo(x, y + height, x, y + height - radius);
        ctx.lineTo(x, y + radius);
        ctx.quadraticCurveTo(x, y, x + radius, y);
    }

    function drawRect(ctx, x1, y1, x2, y2, lineWidth, color) {
        ctx.beginPath();
        ctx.strokeStyle = color;
        ctx.lineWidth = lineWidth;
        var rx = Math.min(x1, x2);
        var ry = Math.min(y1, y2);
        var rw = Math.abs(x2 - x1);
        var rh = Math.abs(y2 - y1);
        ctx.strokeRect(rx, ry, rw, rh);
    }

    function drawPen(ctx, item) {
        if (!item.points || item.points.length < 2) return;
        ctx.beginPath();
        ctx.strokeStyle = item.color;
        ctx.lineWidth = item.width;
        ctx.lineCap = 'round';
        ctx.lineJoin = 'round';
        ctx.moveTo(item.points[0].x, item.points[0].y);
        for (var i = 1; i < item.points.length; i++) {
            ctx.lineTo(item.points[i].x, item.points[i].y);
        }
        ctx.stroke();
    }

    function drawTextItem(ctx, item) {
        ctx.font = 'bold ' + (item.fontSize || 20) + 'px -apple-system, BlinkMacSystemFont, "Segoe UI", Roboto, sans-serif';
        ctx.fillStyle = item.color;
        ctx.textBaseline = 'top';

        ctx.shadowColor = 'rgba(0,0,0,0.6)';
        ctx.shadowBlur = 4;
        ctx.shadowOffsetX = 1;
        ctx.shadowOffsetY = 1;

        ctx.fillText(item.text, item.x, item.y);
        ctx.shadowColor = 'transparent';
    }

    function redrawFromHistory() {
        if (!drawingCanvas || !drawCtx || !rawCapturedImage) return;

        // Reset to original image
        drawCtx.clearRect(0, 0, drawingCanvas.width, drawingCanvas.height);
        drawCtx.drawImage(rawCapturedImage, 0, 0);

        // Apply all actions
        for (var i = 0; i < historyStack.length; i++) {
            var item = historyStack[i];
            drawCtx.save();
            if (item.tool === 'arrow') {
                drawArrow(drawCtx, item.x1, item.y1, item.x2, item.y2, item.width, item.color, item.text);
            } else if (item.tool === 'rect') {
                drawRect(drawCtx, item.x1, item.y1, item.x2, item.y2, item.width, item.color);
            } else if (item.tool === 'pen') {
                drawPen(drawCtx, item);
            } else if (item.tool === 'text') {
                drawTextItem(drawCtx, item);
            }
            drawCtx.restore();
        }

        // Pending arrow being commented on
        if (pendingArrowItem) {
            drawCtx.save();
            drawArrow(drawCtx, pendingArrowItem.x1, pendingArrowItem.y1, pendingArrowItem.x2, pendingArrowItem.y2, pendingArrowItem.width, pendingArrowItem.color, pendingArrowItem.text);
            drawCtx.restore();
        }
    }

    function startCapture(targetEditorId) {
        currentTargetEditorId = targetEditorId || 'activityCommentEditor';
        ensureModalDom();
        closeArrowCommentBox();

        // Hide annotation modal while capturing to avoid recursive screenshot of the modal itself
        $('#screenCaptureModal').hide();

        // Screen Capture Options: request monitor surface directly to target Entire Screen
        var displayMediaOptions = {
            video: {
                cursor: 'always',
                displaySurface: 'monitor' // Prefers Entire Screen directly
            },
            audio: false,
            preferCurrentTab: false,
            selfBrowserSurface: 'exclude',
            surfaceSwitching: 'include',
            systemAudio: 'exclude'
        };

        if (navigator.mediaDevices && navigator.mediaDevices.getDisplayMedia) {
            navigator.mediaDevices.getDisplayMedia(displayMediaOptions).then(function (stream) {
                var video = document.createElement('video');
                video.srcObject = stream;
                video.play();

                video.onloadedmetadata = function () {
                    // Small delay (150ms) so Chrome's native "Choose what to share" dialog window fade-out animation completes and does not leave a ghost shadow
                    setTimeout(function () {
                        requestAnimationFrame(function () {
                            try {
                                var offCanvas = document.createElement('canvas');
                                offCanvas.width = video.videoWidth || 1920;
                                offCanvas.height = video.videoHeight || 1080;
                                var offCtx = offCanvas.getContext('2d');
                                offCtx.drawImage(video, 0, 0);

                                // Stop tracks immediately
                                stream.getTracks().forEach(function (t) { t.stop(); });

                                // Fast toBlob / object URL or toDataURL
                                if (offCanvas.toBlob) {
                                    offCanvas.toBlob(function (blob) {
                                        if (blob) {
                                            var blobUrl = URL.createObjectURL(blob);
                                            loadImageIntoEditor(blobUrl, true);
                                        } else {
                                            loadImageIntoEditor(offCanvas.toDataURL('image/png'), false);
                                        }
                                    }, 'image/png');
                                } else {
                                    loadImageIntoEditor(offCanvas.toDataURL('image/png'), false);
                                }
                            } catch (drawErr) {
                                console.warn('Canvas snapshot error:', drawErr);
                                stream.getTracks().forEach(function (t) { t.stop(); });
                            }
                        });
                    }, 150);
                };
            }).catch(function (err) {
                // User canceled the browser screen picker dialog or denied permission
                if (err && (err.name === 'NotAllowedError' || err.name === 'AbortError')) {
                    console.log('Screen capture was canceled by user.');
                    // If user was recapturing and already had an image open, restore the modal
                    if (rawCapturedImage) {
                        $('#screenCaptureModal').show();
                    }
                    return;
                }
                console.warn('Screen capture error:', err);
                if (rawCapturedImage) {
                    $('#screenCaptureModal').show();
                }
            });
        } else {
            console.warn('getDisplayMedia is not supported in this browser.');
        }
    }

    function loadImageIntoEditor(dataUrl, isBlobUrl) {
        ensureModalDom();
        var img = new Image();
        img.onload = function () {
            if (isBlobUrl) {
                try { URL.revokeObjectURL(dataUrl); } catch (e) { }
            }
            rawCapturedImage = img;
            historyStack = [];
            redoStack = [];
            pendingArrowItem = null;

            drawingCanvas = document.getElementById('scDrawCanvas');
            drawingCanvas.width = img.width;
            drawingCanvas.height = img.height;
            drawCtx = drawingCanvas.getContext('2d');

            redrawFromHistory();
            resetZoom();

            $('#screenCaptureModal').fadeIn(200);
        };
        img.src = dataUrl;
    }

    function insertAnnotatedImage() {
        if (!drawingCanvas) return;

        var finalDataUrl = drawingCanvas.toDataURL('image/jpeg', 0.88);
        var targetEditor = document.getElementById(currentTargetEditorId) || document.getElementById('activityCommentEditor') || document.getElementById('quickCommentText');
        var shouldAttach = $('#scAttachCheckbox').is(':checked');

        // Get tempId from hidden input, editor attribute, or generate a new one
        var tempId = $('input[name="tempId"]').val() || $('#tempId').val() || '';
        if (!tempId && targetEditor) {
            tempId = targetEditor.getAttribute('data-temp-id') || '';
        }
        if (!tempId) {
            // Generate a new GUID
            tempId = 'xxxxxxxx-xxxx-4xxx-yxxx-xxxxxxxxxxxx'.replace(/[xy]/g, function (c) {
                var r = Math.random() * 16 | 0, v = c === 'x' ? r : (r & 0x3 | 0x8);
                return v.toString(16);
            });
        }

        // Always set data-temp-id on the target editor so submitQuickComment can read it
        if (targetEditor && tempId) {
            targetEditor.setAttribute('data-temp-id', tempId);
        }
        // Also set hidden input if it exists
        if ($('input[name="tempId"]').length) {
            $('input[name="tempId"]').val(tempId);
        }

        function insertImgHtmlIntoEditor(imgSrc) {
            if (!targetEditor) return;
            var imgHtml = '<p><img src="' + imgSrc + '" alt="Screenshot" style="max-width:100%; border-radius:8px; margin:8px 0; box-shadow:0 2px 8px rgba(0,0,0,0.12);" /></p><p><br></p>';
            // Close modal first, then insert after a brief delay so editor can receive focus
            window.closeScreenCaptureModal();
            setTimeout(function () {
                targetEditor.focus();
                try {
                    // Place cursor at end of contenteditable
                    var range = document.createRange();
                    var sel = window.getSelection();
                    range.selectNodeContents(targetEditor);
                    range.collapse(false);
                    sel.removeAllRanges();
                    sel.addRange(range);
                    document.execCommand('insertHTML', false, imgHtml);
                } catch (e) {
                    targetEditor.innerHTML += imgHtml;
                }
                // Trigger input event so chat UI detects the change
                $(targetEditor).trigger('input').trigger('change');
            }, 200);
        }

        // Always upload as attachment with the tempId
        uploadBlobAsAttachment(finalDataUrl, tempId, function (url) {
            if (url) {
                insertImgHtmlIntoEditor(url);
            } else {
                // Upload failed, fallback to inline base64
                insertImgHtmlIntoEditor(finalDataUrl);
            }
        });
    }

    function uploadBlobAsAttachment(dataUrl, tempId, callback) {
        var arr = dataUrl.split(','), mime = arr[0].match(/:(.*?);/)[1],
            bstr = atob(arr[1]), n = bstr.length, u8arr = new Uint8Array(n);
        while (n--) {
            u8arr[n] = bstr.charCodeAt(n);
        }
        var blob = new Blob([u8arr], { type: mime });
        var fileName = 'Screenshot_' + Date.now() + '.jpg';

        var formData = new FormData();
        var uploadParams = [];
        if (tempId) {
            uploadParams.push('tempId=' + encodeURIComponent(tempId));
            formData.append('tempId', tempId);
        }
        formData.append('file', blob, fileName);

        var uploadUrl = '/file/uploadMedia' + (uploadParams.length ? '?' + uploadParams.join('&') : '');

        $.ajax({
            url: uploadUrl,
            type: 'POST',
            data: formData,
            processData: false,
            contentType: false,
            success: function (res) {
                console.log('Screenshot attachment saved successfully:', res);
                var $zone = $("div#attachmentsDropZone");
                if ($zone.length && $zone[0].dropzone && window.ticketFileUploader) {
                    var config = $zone.data('uploaderConfig');
                    if (config) window.ticketFileUploader.activate(config);
                }

                var savedName = fileName;
                if (res && res.data) savedName = res.data.fileName || fileName;
                var resolvedUrl = '/file/media/pending/' + encodeURIComponent(tempId) + '/' + encodeURIComponent(savedName);
                if (callback) callback(resolvedUrl);
            },
            error: function (err) {
                console.warn('Screenshot upload error:', err);
                if (callback) callback(null);
            }
        });
    }

    window.closeScreenCaptureModal = function () {
        $('#screenCaptureModal').fadeOut(150);
        closeArrowCommentBox();
        resetZoom();
        rawCapturedImage = null;
        historyStack = [];
        redoStack = [];
        pendingArrowItem = null;
    };

    window.openScreenCapture = function (editorId) {
        startCapture(editorId);
    };

    $(document).ready(function () {
        ensureModalDom();
    });

})(window, window.jQuery);
