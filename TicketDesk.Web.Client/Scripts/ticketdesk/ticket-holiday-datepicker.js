(function (window, $) {
    var cachedHolidays = null;
    var fetchPromise = null;

    function getHolidays(callback) {
        if (cachedHolidays) {
            callback(cachedHolidays);
            return;
        }
        if (!fetchPromise) {
            fetchPromise = $.get('/ticket-activity/get-disabled-holidays');
        }
        fetchPromise.done(function (data) {
            cachedHolidays = data || [];
            callback(cachedHolidays);
        }).fail(function () {
            callback([]);
        });
    }

    function init(inputSelector) {
        var $input = $(inputSelector);
        if (!$input.length) return;

        if ($input.is('[readonly]') || $input.is('[disabled]') || $input.prop('readonly') || $input.prop('disabled')) {
            if (typeof $input.datepicker === 'function') {
                try { $input.datepicker('destroy'); } catch (e) { }
            }
            $input.off('.holidayDom .holidayCheck .datepicker');
            return;
        }

        getHolidays(function (holidaysData) {
            var holidayMap = {};
            if (holidaysData && Array.isArray(holidaysData)) {
                holidaysData.forEach(function (h) {
                    var dateStr = typeof h === 'string' ? h : (h ? h.date : '');
                    var title = (typeof h === 'object' && h && h.typeName) ? h.typeName : 'Holiday';
                    if (dateStr && dateStr.indexOf('/') > -1) {
                        var parts = dateStr.split('/');
                        if (parts.length === 3) {
                            var dayPad = ("0" + parseInt(parts[0], 10)).slice(-2);
                            var monthPad = ("0" + parseInt(parts[1], 10)).slice(-2);
                            var yearPad = parts[2];
                            var normalizedKey = dayPad + "/" + monthPad + "/" + yearPad;
                            holidayMap[normalizedKey] = title;
                        }
                    } else if (dateStr) {
                        holidayMap[dateStr] = title;
                    }
                });
            }

            var disabledDatesList = Object.keys(holidayMap);

            // Auto-correct inverted MM/DD/YYYY to DD/MM/YYYY
            var val = $input.val();
            if (val && val.indexOf('/') > -1) {
                var p = val.split('/');
                if (p.length === 3) {
                    var p1 = parseInt(p[0], 10), p2 = parseInt(p[1], 10), p3 = parseInt(p[2], 10);
                    if (p1 <= 12 && p2 > 12) {
                        $input.val(("0" + p2).slice(-2) + "/" + ("0" + p1).slice(-2) + "/" + p3);
                    }
                }
            }

            $input.datepicker('destroy').datepicker({
                autoclose: true,
                clearBtn: true,
                todayBtn: "linked",
                startDate: '0d',
                format: "dd/mm/yyyy",
                daysOfWeekDisabled: [0], // Disable Sundays
                datesDisabled: disabledDatesList,
                beforeShowDay: function (date) {
                    var dVal = (date instanceof Date) ? date : new Date(date);
                    var day = ("0" + (dVal.getUTCDate ? dVal.getUTCDate() : dVal.getDate())).slice(-2);
                    var month = ("0" + ((dVal.getUTCMonth ? dVal.getUTCMonth() : dVal.getMonth()) + 1)).slice(-2);
                    var year = dVal.getUTCFullYear ? dVal.getUTCFullYear() : dVal.getFullYear();
                    var dateKey = day + "/" + month + "/" + year;

                    var localDay = ("0" + dVal.getDate()).slice(-2);
                    var localMonth = ("0" + (dVal.getMonth() + 1)).slice(-2);
                    var localYear = dVal.getFullYear();
                    var localDateKey = localDay + "/" + localMonth + "/" + localYear;

                    var tooltipText = holidayMap[dateKey] || holidayMap[localDateKey];

                    if (tooltipText) {
                        return {
                            enabled: false,
                            tooltip: tooltipText,
                            classes: 'disabled td-holiday-disabled'
                        };
                    }
                    return { enabled: true };
                }
            });

            // Post-render DOM patch to guarantee disabled class on matching holiday days
            function highlightAndDisableHolidaysInDOM() {
                setTimeout(function () {
                    var $picker = $('.datepicker-dropdown:visible, .datepicker-inline:visible');
                    if (!$picker.length) return;

                    var monthYearText = $picker.find('.datepicker-days thead th.datepicker-switch').text(); // e.g. "September 2026"
                    if (!monthYearText) return;

                    $picker.find('.datepicker-days tbody tr').each(function () {
                        // In bootstrap-datepicker, first day column (index 0) is Sunday
                        var $sundayCell = $(this).find('td.day').eq(0);
                        if ($sundayCell.length && !$sundayCell.hasClass('old') && !$sundayCell.hasClass('new')) {
                            $sundayCell.addClass('disabled td-sunday-disabled')
                                       .attr('title', 'Sunday (Non-Working Day)')
                                       .css({
                                           'background-color': '#f1f5f9',
                                           'color': '#94a3b8',
                                           'text-decoration': 'line-through',
                                           'cursor': 'not-allowed',
                                           'pointer-events': 'none'
                                       });
                        }
                    });

                    $picker.find('.datepicker-days tbody td.day:not(.old):not(.new)').each(function () {
                        var dayNum = parseInt($(this).text(), 10);
                        if (isNaN(dayNum)) return;

                        var dayStr = ("0" + dayNum).slice(-2);
                        // Extract month and year from view header
                        var dateObj = new Date(monthYearText);
                        if (isNaN(dateObj.getTime())) {
                            dateObj = new Date("01 " + monthYearText);
                        }
                        if (!isNaN(dateObj.getTime())) {
                            var monthStr = ("0" + (dateObj.getMonth() + 1)).slice(-2);
                            var yearStr = dateObj.getFullYear();
                            var key = dayStr + "/" + monthStr + "/" + yearStr;

                            if (holidayMap[key]) {
                                $(this).addClass('disabled td-holiday-disabled')
                                       .attr('title', holidayMap[key])
                                       .css({
                                           'background-color': '#fee2e2',
                                           'color': '#dc2626',
                                           'font-weight': 'bold',
                                           'text-decoration': 'line-through',
                                           'cursor': 'not-allowed',
                                           'pointer-events': 'none'
                                       });
                            }
                        }
                    });
                }, 10);
            }

            $input.off('show.holidayDom changeMonth.holidayDom focus.holidayDom click.holidayDom')
                  .on('show.holidayDom changeMonth.holidayDom focus.holidayDom click.holidayDom', highlightAndDisableHolidaysInDOM);

            // Prevent manual selection click events on holiday cells if datepicker triggers click
            $input.off('changeDate.holidayCheck').on('changeDate.holidayCheck', function (e) {
                if (e.date) {
                    var day = ("0" + e.date.getDate()).slice(-2);
                    var month = ("0" + (e.date.getMonth() + 1)).slice(-2);
                    var year = e.date.getFullYear();
                    var selectedKey = day + "/" + month + "/" + year;
                    if (holidayMap[selectedKey] || e.date.getDay() === 0) {
                        $input.val('');
                        $input.datepicker('clearDates');
                    }
                }
            });
        });
    }

    // Inject global disabled holiday styles
    if (!$('#td-holiday-styles').length) {
        $('<style id="td-holiday-styles">' +
            '.datepicker table tr td.td-holiday-disabled, ' +
            '.datepicker table tr td.td-holiday-disabled:hover { ' +
            '   background-color: #fee2e2 !important; ' + // Light red/pink alert tint
            '   color: #dc2626 !important; ' +            // Deep red text
            '   font-weight: bold !important; ' +
            '   text-decoration: line-through !important; ' +
            '   cursor: not-allowed !important; ' +
            '   pointer-events: none !important; ' +
            '   opacity: 0.8 !important; ' +
            '}' +
            '.datepicker table tr td.disabled, ' +
            '.datepicker table tr td.disabled:hover { ' +
            '   background-color: #f1f5f9 !important; ' +
            '   color: #cbd5e1 !important; ' +
            '   cursor: not-allowed !important; ' +
            '   pointer-events: none !important; ' +
            '}' +
          '</style>').appendTo('head');
    }

    window.ticketHolidayDatePicker = {
        init: init
    };
})(window, jQuery);
