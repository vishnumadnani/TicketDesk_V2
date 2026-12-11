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
    window.ticketFileUploader = (function () {
        var activate = function (config) {
            if (typeof Dropzone === 'undefined') return;
            Dropzone.autoDiscover = false;

            var $zone = $("div#attachmentsDropZone");
            if (!$zone.length) return;

            // Destroy any previous instance on this element
            if ($zone[0].dropzone) {
                try {
                    // remove handlers first so destroy() does NOT fire removedfile (server deletes)
                    $zone[0].dropzone.off();
                    $zone[0].dropzone.destroy();
                } catch (e) { }
                $zone[0].dropzone = null;
            }
            // clear stale preview cards left from previous instance
            $("#dz-preview").empty();
            var loadToken = ($zone.data('dzLoadToken') || 0) + 1;
            $zone.data('dzLoadToken', loadToken);

            var customPreviewTemplate =
                '<div class="dz-preview dz-file-preview custom-file-preview-card">' +
                '<div class="file-card-left">' +
                '<div class="file-card-icon">' +
                '<svg width="24" height="24" viewBox="0 0 24 24" fill="none" stroke="#344054" stroke-width="1.8" stroke-linecap="round" stroke-linejoin="round">' +
                '<path d="M14 2H6a2 2 0 0 0-2 2v16a2 2 0 0 0 2 2h12a2 2 0 0 0 2-2V8z"></path>' +
                '<polyline points="14 2 14 8 20 8"></polyline>' +
                '<line x1="16" y1="13" x2="8" y2="13"></line>' +
                '<line x1="12" y1="17" x2="8" y2="17"></line>' +
                '</svg>' +
                '</div>' +
                '<div class="file-card-info">' +
                '<div class="file-card-name" data-dz-name></div>' +
                '<div class="file-card-size" data-dz-size></div>' +
                '</div>' +
                '</div>' +
                '<div class="file-card-right">' +
                '<button type="button" class="btn-remove-attachment" data-dz-remove title="Delete file">' +
                '<svg width="20" height="20" viewBox="0 0 24 24" fill="none" stroke="#EF4444" stroke-width="1.8" stroke-linecap="round" stroke-linejoin="round">' +
                '<path d="M3 6h18"></path>' +
                '<path d="M19 6v14c0 1-1 2-2 2H7c-1 0-2-1-2-2V6"></path>' +
                '<path d="M8 6V4c0-1 1-2 2-2h4c1 0 2 1 2 2v2"></path>' +
                '<line x1="10" y1="11" x2="10" y2="17"></line>' +
                '<line x1="14" y1="11" x2="14" y2="17"></line>' +
                '</svg>' +
                '</button>' +
                '</div>' +
                '</div>';

            $zone.dropzone({
                url: config.dropzoneUploadUrl,
                autoProcessQueue: true,
                parallelUploads: 3,
                filesizeBase: 1024,
                maxFilesize: 30, // MB - must match requestLimits in Web.config
                dictFileTooBig: 'File is too big ({{filesize}} MB). Max allowed: {{maxFilesize}} MB.',
                addRemoveLinks: false,
                createImageThumbnails: false,
                previewsContainer: "#dz-preview",
                previewTemplate: customPreviewTemplate,
                init: function () {
                    var self = this;
                    $.get(config.getAttachmentsUrl, { tempId: $('input[name="tempId"]').val(), id: config.ticketId, _: Date.now() }, function (data) {
                        // ignore responses from an older activate() call
                        if ($zone.data('dzLoadToken') !== loadToken) return;
                        if (data && data.length) {
                            var shown = {};
                            $("#dz-preview [data-dz-name]").each(function () { shown[$(this).text()] = true; });
                            $.each(data, function (index, file) {
                                if (shown[file.name]) return;
                                shown[file.name] = true;
                                var existingFile = {
                                    name: file.name,
                                    storageName: file.storageName || file.name,
                                    size: file.size,
                                    isAttached: file.isAttached
                                };
                                self.emit("addedfile", existingFile);
                                self.emit("complete", existingFile);
                                if (existingFile.size) {
                                    var sizeFormatted = self.filesize(existingFile.size);
                                    $(existingFile.previewElement).find('[data-dz-size]').html(sizeFormatted);
                                }
                            });
                        }
                    });
                },
                success: function (file, response) {
                    if (file && file.previewElement) {
                        if (response && response.size) {
                            file.size = response.size;
                            var sizeFormatted = this.filesize(response.size);
                            if (response.originalSize && response.originalSize > response.size) {
                                sizeFormatted += ' <span style="color:#12B76A">(compressed from ' +
                                    this.filesize(response.originalSize).replace(/<[^>]*>/g, '') + ')</span>';
                            }
                            $(file.previewElement).find('[data-dz-size]').html(sizeFormatted);
                        } else {
                            var $sz = $(file.previewElement).find('[data-dz-size]');
                            if ($sz.length) {
                                $sz.text($sz.text().replace(/<[^>]*>/g, '').trim());
                            }
                        }
                        if (response && response.fileName) {
                            file.name = response.fileName;
                            $(file.previewElement).find('[data-dz-name]').text(response.fileName);
                        }
                    }
                },
                complete: function (file) {
                },
                error: function (file, message, xhr) {
                    if (!file || !file.previewElement) return;
                    var msg = (message && message.message) || message || 'Upload failed';
                    if (xhr && xhr.status === 404) msg = 'File too large for server';
                    $(file.previewElement).css('border-color', '#EF4444')
                        .find('[data-dz-size]').html('<span style="color:#EF4444">' + $('<div>').text(msg).html() + '</span>');
                },
                sending: function (file, xhr, formData) {
                    formData.append('tempId', $('input[name="tempId"]').val());
                },
                removedfile: function (file) {
                    var deleteTarget = file.storageName || file.name;
                    if (file.isAttached) {
                        // file is attached to a saved ticket, collect files to delete in hidden input
                        var elem = $('input[name="deleteFiles"]');
                        var val = elem.val() ? elem.val().split(',') : [];
                        val.push(deleteTarget);
                        elem.val(val.join(','));
                        killPreview();
                    } else {
                        // file is pending, delete from server immediately
                        $.ajax({
                            type: 'POST',
                            url: config.deleteFileUrl,
                            data: {
                                "id": $('input[name="tempId"]').val(),
                                "fileName": deleteTarget
                            },
                            success: killPreview,
                            dataType: 'json'
                        });
                    }
                    function killPreview() {
                        var ref;
                        return (ref = file.previewElement) != null ? ref.parentNode.removeChild(file.previewElement) : void 0;
                    }
                }
            });
        };
        return {
            activate: activate
        };
    })();
})(window);
