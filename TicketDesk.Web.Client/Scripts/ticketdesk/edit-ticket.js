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

(function (window) {
    window.editTicket = (function () {
        var config;
        var activate = function (tdConfig) {
            config = tdConfig;
            configureDetails();
            loadActivityButtons();

        };

        var beginActivity = function () {
            var isAdmin = $('#IsUserAdmin').val() === 'true' || (config && config.isTdAdmin);
            var assignedToDropdown = $('#AssignedTo');
            if (assignedToDropdown.length && !isAdmin) {
                var selectedUser = assignedToDropdown.val();
                if (selectedUser && selectedUser.trim() !== '') {
                    var dueDateVal = $('#DueDateAsString').val();
                    if (!dueDateVal || dueDateVal.trim() === '') {
                        Swal.fire({
                            icon: 'error',
                            title: 'Validation Error',
                            text: 'Approx Completed date is required when assigning a ticket.'
                        });
                        return false; // Cancel form submission
                    }
                }
            }

            $('#activityPanel').parent().animate({ opacity: 0.5 }, 200);
        };

        var cancelActivity = function (e) {
            e.preventDefault();
            if (window.dismissAllModalDropdowns) {
                window.dismissAllModalDropdowns();
            }
            $('#activityPanel').empty().parent().animate({ opacity: 1 }, 200);
        };

        var completeActivity = function (data) {
            if (window.dismissAllModalDropdowns) {
                window.dismissAllModalDropdowns();
            }
            if (data.length > 0) {
                if (typeof data === 'string' && (data.indexOf('AccessDenied') !== -1 || data.indexOf('Access Denied') !== -1 || data.indexOf('PermissionDenied') !== -1 || data.indexOf('child-access-denied') !== -1)) {
                    $('#ticketModal').modal('hide');
                    $('#activityPanel').empty().parent().stop(true, true).css('opacity', 1);
                    Swal.fire({
                        icon: 'error',
                        title: 'Access Denied',
                        text: 'You do not have rights / permission to perform this action.'
                    });
                    return;
                }

                // If response contains form validation or model state errors
                var $tempDiv = $('<div>').html(data);
                var $errors = $tempDiv.find('.field-validation-error, .validation-summary-errors li, .alert-danger li');
                if ($errors.length > 0) {
                    var errorMsg = $errors.first().text().trim();
                    if (!errorMsg || errorMsg === '') {
                        errorMsg = 'Please check required fields and correct errors.';
                    }
                    // Update modal body content with updated form & validation markup
                    $('#ticketModalBody').empty().append(data);
                    $('#ticketModal').modal('show');
                    
                    Swal.fire({
                        icon: 'error',
                        title: 'Action Error',
                        text: errorMsg,
                        confirmButtonColor: 'var(--theme-color, #3b82f6)'
                    });
                    $('#activityPanel').parent().stop(true, true).css('opacity', 1);
                } else {
                    $('#ticketModal').modal('hide');
                    Swal.fire({
                        toast: true,
                        position: 'top-end',
                        icon: 'success',
                        title: 'Action completed successfully!',
                        showConfirmButton: false,
                        timer: 1500
                    });
                    setTimeout(function () {
                        location.reload();
                    }, 500);
                }
            } else {
                $('#ticketModal').modal('hide');
                location.reload();
            }
        };

        var failActivity = function (xhr) {
            $('#activityPanel').stop(true, true).css('opacity', 1);
            var errorMsg = 'An error occurred while performing this action.';
            if (xhr && xhr.responseJSON && xhr.responseJSON.message) {
                errorMsg = xhr.responseJSON.message;
            } else if (xhr && xhr.responseText && xhr.responseText.length < 300) {
                errorMsg = $(xhr.responseText).text() || xhr.responseText;
            }
            Swal.fire({
                icon: 'error',
                title: 'Error',
                text: errorMsg,
                confirmButtonColor: 'var(--theme-color, #3b82f6)'
            });
        };
        var configureDetails = function () {

            var detailsLastHeight = 0;
            var detailsMinHeight = 200;

            setupDetails();
            configureWatchButton();
            //#region internal details configuration functions
            function setupDetails() {
                $("#detailTextExpander").each(function (idx, elem) {
                    $(elem).hide();
                    $(elem).data('expanded', false);
                });

                $("#detailsText").each(function () {
                    if ((this.scrollHeight > this.clientHeight)) {
                        detailsLastHeight = this.scrollHeight;
                        $("#detailTextExpander")
                            .show()
                            .on("click", expandDetails)
                            .children("#expandersymbol")
                            .on("click", function (event) {
                                $(event.target).parent().trigger('click');
                            });
                    }
                });
            }



            function toggleExpanderState(jqElem, newHeight, overflow, addClass, remClass) {
                jqElem.siblings("#detailsText")
                    .animate({ height: newHeight }, 300, function () {
                        $(this).css('overflow', overflow)
                            .siblings("#detailTextExpander")
                            .children("#expandersymbol")
                            .addClass(addClass)
                            .removeClass(remClass);
                    });
            }

            function expandDetails(event) {
                var jqElem = $(event.target);
                var expState = jqElem.data("expanded"); //jqElem.attr("data-expanded");
                if (expState) {
                    toggleExpanderState(jqElem, detailsMinHeight, "auto", "fa-chevron-down", "fa-chevron-up");
                } else {
                    toggleExpanderState(jqElem, detailsLastHeight, "visible", "fa-chevron-up", "fa-chevron-down");
                }
                jqElem.data("expanded", !expState);
            }

            //#endregion

        };
        var configureCommentEditor = function () {

            $.validator.setDefaults({
                ignore: ""
            });
            if (config.isEditorDefaultHtml) {
                jelem = $('#wmd-input-activity');
                jelem.summernote({
                    height: 200,
                    lang: window.currentCulture,
                    toolbar: [
                        ['style', ['style']],
                        ['font', ['bold', 'italic']],
                        ['fontname', ['fontname']],
                        ['fontsize', ['fontsize']],
                        ['color', ['color']],
                        ['para', ['ul', 'ol', 'paragraph']],
                        ['insert', ['link', 'picture', 'hr']],
                        ['view', ['fullscreen']],
                        ['help', ['help']]
                    ]
                });
                if (jelem.length > 0) {

                    if (jelem.data('is-required')) {
                        jelem.attr('data-val', "true").attr('data-val-required', "");



                        $.validator.unobtrusive.parseElement(jelem.get(0));
                    }
                }

            } else {

                var jelem = $('#wmd-input-activity');
                if (jelem.length > 0) {

                    if (jelem.data('is-required')) {
                        jelem.attr('data-val', "true").attr('data-val-required', "");
                        $.validator.unobtrusive.parseElement(jelem.get(0));
                    }

                    var converter1 = Markdown.getSanitizingConverter();

                    converter1.hooks.chain("preBlockGamut", function (text, rbg) {
                        return text.replace(/^ {0,3}""" *\n((?:.*?\n)+?) {0,3}""" *$/gm, function (whole, inner) {
                            return "<blockquote>" + rbg(inner) + "</blockquote>\n";
                        });
                    });

                    converter1.hooks.chain("postSpanGamut", function (text) {
                        return text.replace(/\n/g, " <br>\n");
                    });

                    var editor1 = new Markdown.Editor(converter1, "-activity");

                    editor1.run();
                }
            }
        };

        var configureWatchButton = function () {
            setWatchButton(config.isSubscribed);
            $('#watch').on('click', function (e) {
                $.ajax({
                    type: 'POST',
                    url: config.changeTicketSubscription,
                    dataType: 'json'
                }).done(function (data) {
                    config.isSubscribed = data.isSubscribed;
                    loadDetails();
                });
            });
        }



        // ReSharper disable once UnusedParameter
        var failActivity = function (data) {
            $('#activityPanel').animate({ opacity: 1 }, 200);
        };

        var loadActivityButtons = function () {
            $.get(config.activityButtonsUrl, function (data) {
                $('#activityButtonsPanel').empty().append(data);
            });
        };

        var loadActivity = function (activityName) {
            $('#activityPanel').parent().animate({ opacity: 0.5 }, 200);
            $.get(config.loadActivityUrl, { "activity": activityName, "tempId": $('#tempId').val() }, renderActivityPanel)
                .fail(function () {
                    $('#activityPanel').parent().stop(true, true).css('opacity', 1);
                    if (typeof Swal !== 'undefined') {
                        Swal.fire({
                            icon: 'error',
                            title: 'Access Denied',
                            text: 'You do not have rights / permission to perform this action.'
                        });
                    } else {
                        alert('You do not have rights / permission to perform this action.');
                    }
                });
        };

        // Loads the "New Sub-Ticket" form into the ticketModal popup body and shows the modal.
        var loadNewSubTicketForm = function () {
            $('#ticketModalBody').empty().html('<div class="text-center" style="padding:40px;"><i class="fa fa-spinner fa-spin fa-2x"></i></div>');
            $('#ticketModal').modal('show');
            $.get(config.newSubTicketUrl, function (data) {
                $('#ticketModalBody').empty().append(data);

                if ($('#ticketModalBody div#attachmentsDropZone').length) {
                    window.ticketFileUploader.activate(config.uploaderConfig);
                }
                if ($('#ticketModalBody #ticketTags').length) {
                    window.ticketTags.activate(config.tagsConfig);
                }
                if ($('#ticketModalBody #wmd-button-bar-ticketDetails').length) {
                    window.ticketDetails.activate({ isHtml: false });
                } else if ($('#ticketModalBody #wmd-input-ticketDetails').length) {
                    window.ticketDetails.activate({ isHtml: true });
                }
                if ($('#ticketModalBody #wmd-input-activity').length) {
                    configureCommentEditor();
                }
                $.get('/ticket-activity/get-disabled-holidays', function (disabledDates) {
                    $('#ticketModalBody #DueDateAsString').datepicker({
                        autoclose: true,
                        clearBtn: true,
                        todayBtn: "linked",
                        startDate: '0d',
                        format: "dd/mm/yyyy",
                        daysOfWeekDisabled: [0],
                        datesDisabled: disabledDates || []
                    });
                });
                $('#ticketModalBody #TargetDateAsString').datepicker({ autoclose: true, clearBtn: true, todayBtn: "linked", startDate: '0d', format: "dd/mm/yyyy" });
                $('#ticketModalBody #ReceivedDateAsString').datepicker({ autoclose: true, clearBtn: true, todayBtn: "linked", format: "dd/mm/yyyy" });
                $('#ticketModalBody #ResolutionDateAsString').datepicker({ autoclose: true, clearBtn: true, todayBtn: "linked", startDate: '0d', format: "dd/mm/yyyy" });

            });


        };
        var loadAttachmentsPanel = function () {
            $('#attachmentsPanel').animate({ opacity: 0.5 }, 200);
            $.get(config.attachmentsPanelUrl, renderAttachmentsPanel);
        }
        var loadDetails = function () {
            $('#ticketDetailPanel').parent().animate({ opacity: 0.5 }, 200);
            $.get(config.loadDetailsUrl, renderDetailsPanel);
        };

        var loadEventPanel = function () {
            $('#eventPanel').parent().animate({ opacity: 0.5 }, 200);
            $.get(config.eventPanelUrl, renderEventPanel);
        };

        var renderActivityPanel = function (data) {
            if (typeof data === 'string' && (data.indexOf('AccessDenied') !== -1 || data.indexOf('Access Denied') !== -1 || data.indexOf('PermissionDenied') !== -1 || data.indexOf('child-access-denied') !== -1)) {
                $('#activityPanel').parent().stop(true, true).css('opacity', 1);
                if (typeof Swal !== 'undefined') {
                    Swal.fire({
                        icon: 'error',
                        title: 'Access Denied',
                        text: 'You do not have rights / permission to perform this action.'
                    });
                } else {
                    alert('You do not have rights / permission to perform this action.');
                }
                return;
            }

            $('#activityPanel').empty().append(data).parent().animate({ opacity: 1 }, 200);
            $('#activityPanel #activityBody').addClass('panel-body');


            if ($('div#attachmentsDropZone').length) {
                window.ticketFileUploader.activate(config.uploaderConfig);
            }
            if ($('#ticketTags').length) {
                window.ticketTags.activate(config.tagsConfig);
            }
            if ($('#wmd-input-ticketDetails').length) {
                window.ticketDetails.activate(config.detailsConfig);
            }
            if ($('#wmd-input-activity').length) {
                configureCommentEditor();
            }
            if (window.ticketHolidayDatePicker) {
                window.ticketHolidayDatePicker.init("#DueDateAsString");
            }
            $("#TargetDateAsString").datepicker({ autoclose: true, clearBtn: true, todayBtn: "linked", startDate: '0d', format: "dd/mm/yyyy" });
            $("#ReceivedDateAsString").datepicker({ autoclose: true, clearBtn: true, todayBtn: "linked", format: "dd/mm/yyyy" });
            $("#ResolutionDateAsString").datepicker({ autoclose: true, clearBtn: true, todayBtn: "linked", startDate: '0d', format: "dd/mm/yyyy" });
        };

        var renderDetailsPanel = function (data) {
            $('#ticketDetailPanel').empty().append(data).parent().animate({ opacity: 1 }, 200);
            configureDetails();
        };

        var renderEventPanel = function (data) {
            $('#eventPanel').empty().append(data).parent().animate({ opacity: 1 }, 200);
            if (typeof window.scrollActivityToBottom === 'function') {
                setTimeout(function () { window.scrollActivityToBottom(true); }, 50);
            }
        };

        var renderAttachmentsPanel = function (data) {
            $('#attachmentsPanel').empty().append(data).animate({ opacity: 1 }, 200);
        }

        var setWatchButton = function (isSubscribed) {
            var icon = $('#watch > i');
            var iconClass = isSubscribed ? 'fa-eye-slash' : 'fa-eye';
            icon.removeClass('fa-eye fa-eye-slash').addClass(iconClass);
            $('#watch>span').text(window.i18n.formatWatch(isSubscribed));
            $('#watch').attr('title', window.i18n.formatWatchTitle(isSubscribed));
            $('#watch[data-toggle="tooltip"]').tooltip();
            config.isSubscribed = isSubscribed;
        }

        return {
            activate: activate,
            loadDetails: loadDetails,
            loadActivity: loadActivity,
            loadNewSubTicketForm: loadNewSubTicketForm,
            cancelActivity: cancelActivity,
            beginActivity: beginActivity,
            completeActivity: completeActivity,
            failActivity: failActivity
        };
    })();
})(window);
