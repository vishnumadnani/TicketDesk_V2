// TicketDesk - Attribution notice
// Contributor(s):
//
//      Stephen Redd (https://github.com/stephenredd)
//
// This file is distributed under the terms of the Microsoft Public 
// License (Ms-PL). See http://opensource.org/licenses/MS-PL
// for the complete terms of use. 
//
// For any distribution that contains code from this file, this notice of 
// attribution must remain intact, and a copy of the license must be 
// provided to the recipient.

(function (window, $) { // <--- આખા કોડને $ સ્કોપ આપ્યો

    if ($ && $.fn) {
        $.fn.clickable = function () {
            return this.each(function () {
                var $row = $(this);
                $row.css('cursor', 'pointer');
                $row.off('click').on('click', function (e) {
                    // If the user clicked directly on an actual link, button, or input, do nothing
                    if ($(e.target).is('a, button, input, select, i')) {
                        return;
                    }

                    // Find the first link inside the row
                    var $link = $row.find("td a").first();
                    if ($link.length > 0) {
                        var href = $link.attr('href');

                        // Smart Check: If the link uses MVC AJAX (unobtrusive), trigger click
                        if ($link.attr('data-ajax') === 'true') {
                            $link.trigger('click');
                        } else if (href) {
                            // Otherwise, perform a clean browser redirect
                            window.location = href;
                        }
                    }
                });
            });
        };
    }

    window.ticketCenter = function () {

        var makeClicky = function () {
            if ($ && typeof $.fn.clickable === 'function') {
                $(".clickable").clickable();
            } else if ($) {
                // સેફ્ટી બેકઅપ
                $(".clickable").css('cursor', 'pointer').off('click').on('click', function (e) {
                    if ($(e.target).is('a')) { return; }
                    var url = $(this).find("td a").attr("href");
                    if (url) { window.location = url; }
                });
            }
        };

        var completeChangeList = function () {
            $('#ticketList').fadeIn(100);
            makeClicky();
            filters.setupFilterForm();
        };

        var paging = function () {
            var beginChangePage = function (args) {
                $('#ticketList').fadeOut(100);
            };

            return { beginChangePage: beginChangePage }
        }();

        var filters = function () {
            var beginChangeFilter = function (args) {
                $('#ticketList').fadeOut(100);
            };

            var setupFilterForm = function () {
                $('.filterBar select').addClass('form-control');
                $('.pagination').addClass('pagination-sm');
                $("#filterSubmitButton").hide();
                $('.postback').off('change.postback').on('change.postback', function () {
                    if (typeof window.submitFilterFormAjax === 'function') {
                        window.submitFilterFormAjax();
                    } else {
                        var form = document.getElementById('filterForm');
                        if (form) { form.submit(); }
                    }
                });
                if (typeof window.initLiveDateRangePicker === 'function') {
                    window.initLiveDateRangePicker();
                }
            };

            return {
                beginChangeFilter: beginChangeFilter,
                setupFilterForm: setupFilterForm
            }
        }();

        var sorts = function () {
            var shiftstatus = false;

            var setShiftStatus = function (e) {
                if (e) {
                    shiftstatus = e.shiftKey;
                }
            };

            var beginChangeSort = function (event, args) {
                if (shiftstatus) {
                    args.url = args.url + "&isMultiSort=true";
                }
                $('#ticketList').fadeOut(100); // <--- હવે આ લાઈન પર એરર નહીં આવે!
            };

            return {
                setShiftStatus: setShiftStatus,
                beginChangeSort: beginChangeSort,
            }
        }();


        return {
            makeClicky: makeClicky,
            completeChangeList: completeChangeList,
            paging: paging,
            sorts: sorts,
            filters: filters
        };
    }();
})(window, window.jQuery || jQuery); // <--- jQuery ને અંદર પાસ કર્યું જેથી $ હંમેશા એક્ટિવ રહે




//(function (window) {
//    window.ticketCenter = function() {
//        var makeClicky = function() {
//            $(".clickable").clickable();
//        };

//        var completeChangeList = function() {
//            $('#ticketList').fadeIn(100);
//            makeClicky();
//            filters.setupFilterForm();
//        };

//        var paging = function() {
//            var beginChangePage = function(args) {

//                $('#ticketList').fadeOut(100);
//            };

//            return { beginChangePage: beginChangePage }
//        }();

//        var filters = function() {
//            var beginChangeFilter = function(args) {

//                $('#ticketList').fadeOut(100);
//            };

//            var setupFilterForm = function() {
//                $('.filterBar select').addClass('form-control');
//                $('.pagination').addClass('pagination-sm');
//                $("#filterSubmitButton").hide();
//                $('select.postback').change(function() {
//                    $('#filterSubmitButton').trigger('click');
//                });
//            };

//            return {
//                beginChangeFilter: beginChangeFilter,
//                setupFilterForm: setupFilterForm
//            }
//        }();

//        var sorts = function() {
//            var shiftstatus = false;

//            var setShiftStatus = function(e) {
//                if (e) {
//                    shiftstatus = e.shiftKey;
//                }
//            };

//            var beginChangeSort = function(event, args) {

//                if (shiftstatus) {
//                    args.url = args.url + "&isMultiSort=true";
//                }
//                $('#ticketList').fadeOut(100);
//            };

//            return {
//                setShiftStatus: setShiftStatus,
//                beginChangeSort: beginChangeSort,
//            }
//        }();


//        return {
//            makeClicky: makeClicky,
//            completeChangeList: completeChangeList,
//            paging: paging,
//            sorts: sorts,
//            filters: filters
//        };
//    }();
//})(window);













