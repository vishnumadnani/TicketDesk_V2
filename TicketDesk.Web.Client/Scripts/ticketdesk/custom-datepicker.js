/*!
 * Custom DatePicker Plugin - Exact Match Reference Design
 * Provides window.initCustomDatePicker and $.fn.customDatePicker
 */

(function (window, $) {
    'use strict';

    var MONTHS = [
        'January', 'February', 'March', 'April', 'May', 'June',
        'July', 'August', 'September', 'October', 'November', 'December'
    ];
    var WEEKDAYS = ['Mo', 'Tu', 'We', 'Th', 'Fr', 'Sat', 'Su'];

    var activePicker = null;

    function CustomDatePicker(element, options) {
        this.$input = $(element);
        if (this.$input.is('#liveDateRange') || this.$input.is('#dateRangeFrom') || this.$input.is('#dateRangeTo') || this.$input.hasClass('no-custom-datepicker')) {
            return;
        }
        this.options = $.extend({
            format: 'dd/mm/yyyy',
            weekStart: 1, // Monday
            onSelect: null
        }, options);

        this.currentView = 'days'; // 'days', 'months', 'years'
        this.selectedDate = this.parseDate(this.$input.val()) || new Date();
        this.viewDate = new Date(this.selectedDate.getFullYear(), this.selectedDate.getMonth(), 1);

        this.init();
    }

    CustomDatePicker.prototype.parseDate = function (val) {
        if (!val) return null;
        if (typeof val === 'object' && val instanceof Date) return isNaN(val.getTime()) ? null : val;
        if (window.moment) {
            var m = moment(val, ['MMM DD, YYYY', 'MMM D, YYYY', 'M dd, yyyy', 'dd/mm/yyyy', 'DD/MM/YYYY', 'MM/DD/YYYY', 'YYYY-MM-DD', 'YYYY/MM/DD', 'DD-MM-YYYY', 'D MMM, YYYY', 'D MMMM, YYYY', 'MMMM D, YYYY'], false);
            if (m.isValid()) return m.toDate();
            var mFuzzy = moment(val);
            if (mFuzzy.isValid()) return mFuzzy.toDate();
        }
        var parts;
        if (val.indexOf('/') > -1) {
            parts = val.split('/');
            if (parts.length === 3) {
                var d = parseInt(parts[0], 10);
                var m = parseInt(parts[1], 10) - 1;
                var y = parseInt(parts[2], 10);
                if (!isNaN(d) && !isNaN(m) && !isNaN(y)) {
                    return new Date(y, m, d);
                }
            }
        } else if (val.indexOf('-') > -1) {
            parts = val.split('-');
            if (parts.length === 3) {
                var y = parseInt(parts[0], 10);
                var m = parseInt(parts[1], 10) - 1;
                var d = parseInt(parts[2], 10);
                if (!isNaN(d) && !isNaN(m) && !isNaN(y)) {
                    return new Date(y, m, d);
                }
            }
        }
        var dt = new Date(val);
        return isNaN(dt.getTime()) ? null : dt;
    };

    CustomDatePicker.prototype.formatDate = function (date) {
        if (!date) return '';
        var fmt = (this.options.format || 'dd/mm/yyyy').toLowerCase();
        if (fmt.indexOf('mmm') > -1 || fmt === 'm dd, yyyy') {
            var monthNames = ['Jan', 'Feb', 'Mar', 'Apr', 'May', 'Jun', 'Jul', 'Aug', 'Sep', 'Oct', 'Nov', 'Dec'];
            var d = ('0' + date.getDate()).slice(-2);
            var m = monthNames[date.getMonth()];
            var y = date.getFullYear();
            return m + ' ' + d + ', ' + y;
        }
        var d = ('0' + date.getDate()).slice(-2);
        var m = ('0' + (date.getMonth() + 1)).slice(-2);
        var y = date.getFullYear();
        return d + '/' + m + '/' + y;
    };

    CustomDatePicker.prototype.init = function () {
        var self = this;
        this.createPopup();
        this.bindEvents();
    };

    CustomDatePicker.prototype.createPopup = function () {
        var self = this;
        var popupHtml =
            '<div class="kira-custom-datepicker-popup">' +
            '<div class="kdp-header">' +
            '<div class="kdp-header-left">' +
            '<button type="button" class="kdp-dropdown-btn kdp-month-btn">' +
            '<span class="kdp-month-text">January</span>' +
            '<svg width="9" height="5" viewBox="0 0 10 6" fill="none"><path d="M1 1L5 5L9 1" stroke="#64748B" stroke-width="1.8" stroke-linecap="round" stroke-linejoin="round"/></svg>' +
            '</button>' +
            '<button type="button" class="kdp-dropdown-btn kdp-year-btn">' +
            '<span class="kdp-year-text">2026</span>' +
            '<svg width="9" height="5" viewBox="0 0 10 6" fill="none"><path d="M1 1L5 5L9 1" stroke="#64748B" stroke-width="1.8" stroke-linecap="round" stroke-linejoin="round"/></svg>' +
            '</button>' +
            '</div>' +
            '<div class="kdp-header-right">' +
            '<button type="button" class="kdp-nav-btn kdp-prev-btn">' +
            '<svg width="7" height="12" viewBox="0 0 7 12" fill="none"><path d="M6 1L1 6L6 11" stroke="#94A3B8" stroke-width="1.8" stroke-linecap="round" stroke-linejoin="round"/></svg>' +
            '</button>' +
            '<button type="button" class="kdp-nav-btn kdp-next-btn">' +
            '<svg width="7" height="12" viewBox="0 0 7 12" fill="none"><path d="M1 1L6 6L1 11" stroke="#94A3B8" stroke-width="1.8" stroke-linecap="round" stroke-linejoin="round"/></svg>' +
            '</button>' +
            '</div>' +
            '</div>' +
            '<div class="kdp-calendar-view">' +
            '<div class="kdp-weekdays">' +
            WEEKDAYS.map(function (w) { return '<div class="kdp-weekday">' + w + '</div>'; }).join('') +
            '</div>' +
            '<div class="kdp-days-grid"></div>' +
            '</div>' +
            '<div class="kdp-picker-view kdp-months-view"></div>' +
            '<div class="kdp-picker-view kdp-years-view"></div>' +
            '</div>';

        this.$popup = $(popupHtml);
        $('body').append(this.$popup);
    };

    CustomDatePicker.prototype.render = function () {
        var year = this.viewDate.getFullYear();
        var month = this.viewDate.getMonth();

        // Update header texts
        this.$popup.find('.kdp-month-text').text(MONTHS[month]);
        this.$popup.find('.kdp-year-text').text(year);

        if (this.currentView === 'days') {
            this.$popup.find('.kdp-calendar-view').show();
            this.$popup.find('.kdp-months-view').removeClass('active').hide();
            this.$popup.find('.kdp-years-view').removeClass('active').hide();
            this.$popup.find('.kdp-month-btn, .kdp-year-btn').removeClass('active');
            this.renderDays();
        } else if (this.currentView === 'months') {
            this.$popup.find('.kdp-calendar-view').hide();
            this.$popup.find('.kdp-years-view').removeClass('active').hide();
            this.$popup.find('.kdp-months-view').addClass('active').show();
            this.$popup.find('.kdp-month-btn').addClass('active');
            this.$popup.find('.kdp-year-btn').removeClass('active');
            this.renderMonths();
        } else if (this.currentView === 'years') {
            this.$popup.find('.kdp-calendar-view').hide();
            this.$popup.find('.kdp-months-view').removeClass('active').hide();
            this.$popup.find('.kdp-years-view').addClass('active').show();
            this.$popup.find('.kdp-year-btn').addClass('active');
            this.$popup.find('.kdp-month-btn').removeClass('active');
            this.renderYears();
        }
    };

    function isHolidayDate(dayCounter, monthIndex, year) {
        if (!window.disabledHolidaysList || !window.disabledHolidaysList.length) return false;
        var dStr = String(dayCounter);
        var dPad = ('0' + dayCounter).slice(-2);
        var mStr = String(monthIndex + 1);
        var mPad = ('0' + (monthIndex + 1)).slice(-2);
        var yStr = String(year);

        var formats = [
            dPad + '/' + mPad + '/' + yStr,
            dStr + '/' + mStr + '/' + yStr,
            dPad + '-' + mPad + '-' + yStr,
            yStr + '-' + mPad + '-' + dPad,
            yStr + '/' + mPad + '/' + dPad
        ];

        for (var i = 0; i < window.disabledHolidaysList.length; i++) {
            var item = window.disabledHolidaysList[i];
            var itemStr = typeof item === 'string' ? item : (item ? (item.date || item.HolidayDate || '') : '');
            if (itemStr && formats.indexOf(itemStr.trim()) !== -1) {
                return true;
            }
        }
        return false;
    }

    CustomDatePicker.prototype.renderDays = function () {
        var year = this.viewDate.getFullYear();
        var month = this.viewDate.getMonth();
        var today = new Date();

        var firstDayIndex = new Date(year, month, 1).getDay(); // 0 = Sun, 1 = Mon ...
        var startingDay = (firstDayIndex === 0 ? 6 : firstDayIndex - 1); // Monday start
        var daysInMonth = new Date(year, month + 1, 0).getDate();
        var daysInPrevMonth = new Date(year, month, 0).getDate();

        var html = '';
        var dayCounter = 1;
        var nextMonthCounter = 1;

        // Total 42 cells (6 rows) or 35 cells (5 rows)
        var totalCells = (startingDay + daysInMonth > 35) ? 42 : 35;

        for (var i = 0; i < totalCells; i++) {
            if (i < startingDay) {
                // Previous month day
                var pDay = daysInPrevMonth - startingDay + i + 1;
                html += '<div class="kdp-day-cell other-month prev-month" data-day="' + pDay + '" data-month="' + (month - 1) + '" data-year="' + year + '"><span class="kdp-day-number">' + pDay + '</span></div>';
            } else if (dayCounter <= daysInMonth) {
                // Current month day
                var isSelected = this.selectedDate &&
                    this.selectedDate.getDate() === dayCounter &&
                    this.selectedDate.getMonth() === month &&
                    this.selectedDate.getFullYear() === year;

                var isToday = today.getDate() === dayCounter &&
                    today.getMonth() === month &&
                    today.getFullYear() === year;

                var currentDateObj = new Date(year, month, dayCounter);
                var dayOfWeek = currentDateObj.getDay(); // 0 = Sun, 6 = Sat

                var isDisabled = false;

                // 1. Sunday is ALWAYS disabled default
                if (dayOfWeek === 0) {
                    isDisabled = true;
                }

                // 2. Company Holiday is ALWAYS disabled
                if (isHolidayDate(dayCounter, month, year)) {
                    isDisabled = true;
                }

                // 3. Saturday check based on selected user's SatOffMode
                if (dayOfWeek === 6) {
                    var satNum = Math.ceil(dayCounter / 7);
                    var mode = (this.options && this.options.satOffMode !== undefined) ? this.options.satOffMode : window.currentAssignedUserSatOffMode;
                    if (mode === 1 && (satNum === 1 || satNum === 3)) {
                        isDisabled = true;
                    } else if (mode === 2 && (satNum === 2 || satNum === 4)) {
                        isDisabled = true;
                    }
                }

                var classes = ['kdp-day-cell'];
                if (isSelected) classes.push('selected');
                if (isToday) classes.push('today');
                if (isDisabled) classes.push('disabled');

                var disabledStyle = isDisabled ? ' style="pointer-events: none !important; opacity: 0.35 !important; background: #F8FAFC !important; color: #CBD5E1 !important; cursor: not-allowed !important;"' : '';

                html += '<div class="' + classes.join(' ') + '" data-day="' + dayCounter + '" data-month="' + month + '" data-year="' + year + '"' + disabledStyle + '><span class="kdp-day-number"' + (isDisabled ? ' style="color: #CBD5E1 !important; text-decoration: line-through;"' : '') + '>' + dayCounter + '</span></div>';
                dayCounter++;
            } else {
                // Next month day
                html += '<div class="kdp-day-cell other-month next-month" data-day="' + nextMonthCounter + '" data-month="' + (month + 1) + '" data-year="' + year + '"><span class="kdp-day-number">' + nextMonthCounter + '</span></div>';
                nextMonthCounter++;
            }
        }

        this.$popup.find('.kdp-days-grid').html(html);
    };

    CustomDatePicker.prototype.renderMonths = function () {
        var curMonth = this.viewDate.getMonth();
        var html = '';
        for (var i = 0; i < 12; i++) {
            var activeClass = (i === curMonth) ? ' active' : '';
            html += '<div class="kdp-picker-item' + activeClass + '" data-month="' + i + '">' + MONTHS[i] + '</div>';
        }
        this.$popup.find('.kdp-months-view').html(html);
    };

    CustomDatePicker.prototype.renderYears = function () {
        var curYear = this.viewDate.getFullYear();
        var startYear = curYear - 12;
        var endYear = curYear + 12;
        var html = '';
        for (var y = startYear; y <= endYear; y++) {
            var activeClass = (y === curYear) ? ' active' : '';
            html += '<div class="kdp-picker-item' + activeClass + '" data-year="' + y + '">' + y + '</div>';
        }
        this.$popup.find('.kdp-years-view').html(html);
    };

    CustomDatePicker.prototype.position = function () {
        var offset = this.$input.offset();
        if (!offset) return;

        var inputHeight = this.$input.outerHeight() || 40;
        var inputWidth = this.$input.outerWidth();

        // Temporarily show hidden to get accurate dimensions
        var wasOpen = this.$popup.hasClass('open');
        if (!wasOpen) {
            this.$popup.css({ display: 'block', visibility: 'hidden', position: 'absolute' });
        }
        var popupHeight = this.$popup.outerHeight() || 340;
        var popupWidth = this.$popup.outerWidth() || 330;
        if (!wasOpen) {
            this.$popup.css({ display: '', visibility: '' });
        }

        var windowWidth = $(window).width();
        var windowHeight = $(window).height();
        var scrollTop = $(window).scrollTop();
        var scrollLeft = $(window).scrollLeft();

        // Smart vertical positioning (flip above if overflowing viewport bottom)
        var spaceBelow = (scrollTop + windowHeight) - (offset.top + inputHeight);
        var spaceAbove = offset.top - scrollTop;

        var top;
        if (spaceBelow < popupHeight + 15 && spaceAbove >= popupHeight + 15) {
            top = offset.top - popupHeight - 8;
        } else {
            top = offset.top + inputHeight + 8;
        }

        // Horizontal positioning: align to input, but keep within viewport margins (min 20px, max windowWidth - 20px)
        var left = offset.left;
        if (left + popupWidth > windowWidth - 20) {
            left = windowWidth - popupWidth - 20;
        }
        if (left < 20) {
            left = 20;
        }

        this.$popup.css({
            position: 'absolute',
            top: Math.round(top) + 'px',
            left: Math.round(left) + 'px',
            zIndex: 100100
        });
    };

    CustomDatePicker.prototype.show = function () {
        if (this.$input.prop('disabled') || this.$input.prop('readonly')) return;
        // Kill old bootstrap datepicker popups
        $('.datepicker.dropdown-menu, .datepicker.datepicker-dropdown').hide().remove();

        // Close any open select2 dropdowns
        try {
            if (window.jQuery && window.jQuery.fn && window.jQuery.fn.select2) {
                window.jQuery('select').select2('close');
            }
        } catch (e) { }
        $('.toolbar-custom-dropdown').removeClass('open');

        if (activePicker && activePicker !== this) {
            activePicker.hide();
        }

        var parsed = this.parseDate(this.$input.val());
        if (parsed) {
            this.selectedDate = parsed;
            this.viewDate = new Date(parsed.getFullYear(), parsed.getMonth(), 1);
        } else {
            this.viewDate = new Date();
        }

        this.currentView = 'days';
        this.render();
        this.$popup.addClass('open');
        this.position();
        activePicker = this;
    };

    CustomDatePicker.prototype.hide = function () {
        this.$popup.removeClass('open');
        if (activePicker === this) {
            activePicker = null;
        }
    };

    CustomDatePicker.prototype.bindEvents = function () {
        var self = this;

        // Input Focus / Click
        this.$input.on('focus click', function (e) {
            if (self.$input.prop('disabled') || self.$input.prop('readonly')) return;
            e.stopPropagation();
            self.show();
        });

        // Associated Icon Click
        this.$input.closest('.kira-date-input-wrap, .activity-date-input-wrap, .input-group').find('.kira-date-icon, .activity-date-icon, .input-group-addon').on('click', function (e) {
            if (self.$input.prop('disabled') || self.$input.prop('readonly')) return;
            e.stopPropagation();
            self.$input.focus();
            self.show();
        });

        // Prev Month / Next Month Navigation
        this.$popup.on('click', '.kdp-prev-btn', function (e) {
            e.stopPropagation();
            if (self.currentView === 'days') {
                self.viewDate.setMonth(self.viewDate.getMonth() - 1);
            } else if (self.currentView === 'months') {
                self.viewDate.setFullYear(self.viewDate.getFullYear() - 1);
            } else if (self.currentView === 'years') {
                self.viewDate.setFullYear(self.viewDate.getFullYear() - 10);
            }
            self.render();
        });

        this.$popup.on('click', '.kdp-next-btn', function (e) {
            e.stopPropagation();
            if (self.currentView === 'days') {
                self.viewDate.setMonth(self.viewDate.getMonth() + 1);
            } else if (self.currentView === 'months') {
                self.viewDate.setFullYear(self.viewDate.getFullYear() + 1);
            } else if (self.currentView === 'years') {
                self.viewDate.setFullYear(self.viewDate.getFullYear() + 10);
            }
            self.render();
        });

        // Month / Year Toggle
        this.$popup.on('click', '.kdp-month-btn', function (e) {
            e.stopPropagation();
            self.currentView = (self.currentView === 'months') ? 'days' : 'months';
            self.render();
        });

        this.$popup.on('click', '.kdp-year-btn', function (e) {
            e.stopPropagation();
            self.currentView = (self.currentView === 'years') ? 'days' : 'years';
            self.render();
        });

        // Select Month Item
        this.$popup.on('click', '.kdp-months-view .kdp-picker-item', function (e) {
            e.stopPropagation();
            var m = parseInt($(this).data('month'), 10);
            self.viewDate.setMonth(m);
            self.currentView = 'days';
            self.render();
        });

        // Select Year Item
        this.$popup.on('click', '.kdp-years-view .kdp-picker-item', function (e) {
            e.stopPropagation();
            var y = parseInt($(this).data('year'), 10);
            self.viewDate.setFullYear(y);
            self.currentView = 'days';
            self.render();
        });

        // Select Day Cell
        this.$popup.on('click', '.kdp-day-cell', function (e) {
            e.stopPropagation();
            if ($(this).hasClass('disabled') || $(this).hasClass('other-month')) {
                return; // Prevent clicking disabled days or other month days
            }
            var d = parseInt($(this).data('day'), 10);
            var m = parseInt($(this).data('month'), 10);
            var y = parseInt($(this).data('year'), 10);

            var pickedDate = new Date(y, m, d);
            self.selectedDate = pickedDate;
            self.viewDate = new Date(y, m, 1);

            var formatted = self.formatDate(pickedDate);
            self.$input.val(formatted).trigger('change');

            if (typeof self.options.onSelect === 'function') {
                self.options.onSelect(formatted, pickedDate);
            }

            self.hide();
        });

        // Prevent popup inner clicks from closing
        this.$popup.on('click', function (e) {
            e.stopPropagation();
        });
    };

    function updateCurrentAssignedUserMode() {
        var $assignedSelect = $('#activityAssignedTo, #popupAssignedTo, #AssignedTo, select[name="AssignedTo"]').filter(':visible').first();
        if (!$assignedSelect.length) {
            $assignedSelect = $('#activityAssignedTo, #popupAssignedTo, #AssignedTo, select[name="AssignedTo"]').first();
        }
        if ($assignedSelect.length) {
            var val = ($assignedSelect.val() || '').toLowerCase().trim();
            if (val && window.userSatPoliciesMap && window.userSatPoliciesMap[val] !== undefined) {
                window.currentAssignedUserSatOffMode = window.userSatPoliciesMap[val];
            } else {
                window.currentAssignedUserSatOffMode = null;
            }
        } else {
            window.currentAssignedUserSatOffMode = null;
        }
    }

    // Global document click to close picker
    $(document).on('click', function (e) {
        if (activePicker) {
            if (!$(e.target).closest('.kira-custom-datepicker-popup, input, .kira-date-input-wrap, .activity-date-input-wrap').length) {
                activePicker.hide();
            }
        }
    });

    // Listen to changes on Assigned To user dropdowns
    $(document).on('change', '#activityAssignedTo, #popupAssignedTo, #AssignedTo, select[name="AssignedTo"]', function () {
        updateCurrentAssignedUserMode();
        if (activePicker) {
            activePicker.render();
        }
    });

    // Global helper to close active custom datepicker
    window.closeActiveCustomDatePicker = function () {
        if (activePicker) {
            activePicker.hide();
        }
    };

    // Window or modal container scroll repositions active popup
    $(window).add('.modal, .modal-body, .kira-modal-body, #newTicketModal, #ticketModal, #ticketModalBody').on('resize scroll', function () {
        if (activePicker) {
            activePicker.position();
        }
    });

    // jQuery Plugin Definition
    $.fn.customDatePicker = function (options) {
        return this.each(function () {
            var $this = $(this);
            var data = $this.data('customDatePicker');
            if (!data) {
                data = new CustomDatePicker(this, options);
                $this.data('customDatePicker', data);
            }
            if (typeof options === 'string' && typeof data[options] === 'function') {
                data[options]();
            }
        });
    };

    // Common Global Initializer Object & Function
    window.customDatePicker = {
        init: function (selector, options) {
            var sel = selector || 'input.datepicker, input[data-provide="datepicker"], #popupDueDate, #DueDateAsString, #activityDueDate, .activity-date-control, input[name*="Date"]';
            $(sel).customDatePicker(options);
        }
    };
    window.initCustomDatePicker = window.customDatePicker.init;

    // Auto-initialize on ready & fetch disabled dates
    $(document).ready(function () {
        window.customDatePicker.init();

        // Fetch disabled holidays & user Saturday policies if not already loaded
        if (!window.disabledHolidaysList) {
            $.get('/ticket-activity/get-disabled-holidays', function (res) {
                if (res && res.holidays) {
                    window.disabledHolidaysList = res.holidays;
                } else if (Array.isArray(res)) {
                    window.disabledHolidaysList = res;
                }
                if (res && res.userSatPolicies) {
                    window.userSatPoliciesMap = res.userSatPolicies;
                }
            });
        }

        $(document).on('focus click', 'input.datepicker, input[data-provide="datepicker"], #popupDueDate, #DueDateAsString, #activityDueDate, .activity-date-control, input[name*="Date"]', function () {
            if ($(this).prop('disabled') || $(this).prop('readonly')) return;
            updateCurrentAssignedUserMode();
            if (!$(this).data('customDatePicker')) {
                $(this).customDatePicker();
            }
            var dp = $(this).data('customDatePicker');
            if (dp) {
                dp.show();
            }
        });
    });

})(window, window.jQuery);
