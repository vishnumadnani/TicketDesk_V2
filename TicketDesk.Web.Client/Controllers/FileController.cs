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

using System;
using System.Configuration;
using System.Diagnostics;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Text.RegularExpressions;
using System.Threading.Tasks;
using System.Web;
using System.Web.Mvc;
using TicketDesk.IO;
using TicketDesk.Web.Client.Infrastructure.Filters;
using TicketDesk.Web.Client.Infrastructure.Helpers;

namespace TicketDesk.Web.Client.Controllers
{
    [Authorize]
    [RoutePrefix("file")]
    public class FileController : Controller
    {
        [HttpPost]
        [Route("upload")]
        public async Task<ActionResult> Upload(Guid? tempId, int? ticketId)
        {
            var demoMode = (ConfigurationManager.AppSettings["ticketdesk:DemoModeEnabled"] ?? "false").Equals("true", StringComparison.InvariantCultureIgnoreCase);
            if (demoMode)
            {
                return new EmptyResult();
            }
            try
            {
                string containerId;
                bool isPending;

                if (ticketId.HasValue && ticketId.Value > 0)
                {
                    containerId = ticketId.Value.ToString(CultureInfo.InvariantCulture);
                    isPending = false;
                }
                else if (tempId.HasValue)
                {
                    containerId = tempId.Value.ToString();
                    isPending = true;
                }
                else
                {
                    containerId = Guid.NewGuid().ToString();
                    isPending = true;
                }

                // Process EVERY file in the request
                var results = new System.Collections.Generic.List<object>();
                for (var i = 0; i < Request.Files.Count; i++)
                {
                    var file = Request.Files[i];
                    if (file == null || file.ContentLength == 0) continue;

                    var rawFileName = Path.GetFileName(file.FileName);
                    var fileExtension = Path.GetExtension(rawFileName);
                    if (string.IsNullOrWhiteSpace(fileExtension) || fileExtension.Trim() == ".")
                    {
                        Response.StatusCode = 400;
                        return new JsonCamelCaseResult { Data = new { Message = "Files without an extension cannot be uploaded. Please rename the file with its proper extension.", Success = false } };
                    }
                    var safeFileName = Regex.Replace(rawFileName, @"[^a-zA-Z0-9._-]", "_");

                    string finalFileName;
                    long originalSize = file.ContentLength;
                    long savedSize;
                    
                    // Comprehensive optimization: Images -> scaled/compressed, Office (.xlsx/.docx) -> embedded images compressed, Text (.csv/.txt/.log) -> GZip compressed
                    using (var streamToSave = FileOptimizer.OptimizeFile(file.InputStream, safeFileName, out finalFileName))
                    {
                        savedSize = streamToSave.Length;
                        await TicketDeskFileStore.SaveAttachmentAsync(streamToSave, finalFileName, containerId, isPending);
                    }
                    results.Add(new { 
                        fileName = FileOptimizer.GetOriginalFileName(finalFileName), 
                        storageFileName = finalFileName, 
                        size = savedSize, 
                        originalSize = originalSize,
                        containerId = containerId,
                        isPending = isPending
                    });
                }

                if (results.Count == 0)
                {
                    return new JsonCamelCaseResult { Data = new { Message = string.Empty, Success = true } };
                }

                dynamic first = results[0];
                return new JsonCamelCaseResult
                {
                    Data = new
                    {
                        Message = string.Empty,
                        Success = true,
                        fileName = (string)first.fileName,   // Shows original friendly name in UI
                        size = (long)first.size,
                        originalSize = (long)first.originalSize,
                        files = results
                    }
                };
            }
            catch (Exception ex)
            {
                Response.StatusCode = 500;
                return new JsonCamelCaseResult { Data = new { Message = ex.Message, Success = false } };
            }
        }

        [HttpPost]
        [Route("delete")]
        public JsonResult Delete(Guid id, string fileName)
        {
            // Try deleting as given or with .tdgz extension
            TicketDeskFileStore.DeleteAttachment(fileName, id.ToString(), true);
            if (!FileOptimizer.IsGzipCompressed(fileName))
            {
                TicketDeskFileStore.DeleteAttachment(fileName + FileOptimizer.GzipMarkerExtension, id.ToString(), true);
            }
            return new JsonCamelCaseResult { Data = new { Message = string.Empty } };
        }

        // TODO: Added By Vishnu 17-10-2026 - Stream attached files for inline preview (image, PDF, excel) and open in new tab
        [HttpGet]
        [AllowAnonymous]
        [Route("{id}/{*fileName}", Name = "GetAttachedFile")]
        [Route("pending/{id}/{*fileName}", Name = "GetPendingFile")]
        public ActionResult GetFile(string id, string fileName)
        {
            return FetchFileforDisplay(fileName, id, IsFilePending(id));
        }

        [HttpGet]
        [Route("get-attachments-info")]
        public ActionResult GetAttachmentsInfo(int? id, Guid? tempId)
        {
            var pending = tempId.HasValue ? TicketDeskFileStore.ListAttachmentInfo(tempId.Value.ToString(), true) : new TicketDeskFileInfo[0];
            var attached = id.HasValue ? TicketDeskFileStore.ListAttachmentInfo(id.Value.ToString(CultureInfo.InvariantCulture), false) : new TicketDeskFileInfo[0];

            var files = pending.Select(f => tempId != null ? new
            {
                Name = FileOptimizer.GetOriginalFileName(f.Name),
                StorageName = f.Name,
                f.Size,
                isAttached = false,
                Type = MimeTypeMap.GetMimeType(Path.GetExtension(FileOptimizer.GetOriginalFileName(f.Name))),
                Url = Url.RouteUrl("GetPendingFile", new { Id = tempId.Value, FileName = f.Name })
            } : null)
            .Union(attached.Select(f => id != null ? new
            {
                Name = FileOptimizer.GetOriginalFileName(f.Name),
                StorageName = f.Name,
                f.Size,
                isAttached = true,
                Type = MimeTypeMap.GetMimeType(Path.GetExtension(FileOptimizer.GetOriginalFileName(f.Name))),
                Url = Url.RouteUrl("GetAttachedFile", new { Id = id.Value, FileName = f.Name })
            } : null));

            return new JsonCamelCaseResult
            {
                Data = files,
                JsonRequestBehavior = JsonRequestBehavior.AllowGet
            };
        }

        private bool IsFilePending(string containerId)
        {
            Guid tId;
            return Guid.TryParse(containerId, out tId);
        }

        private ActionResult FetchFile(string fileName, string container, bool isPending)
        {
            string actualName = ResolveActualStorageFileName(fileName, container, isPending);
            var fstream = TicketDeskFileStore.GetFile(actualName, container, isPending);
            if (fstream == null)
            {
                return HttpNotFound("File not found.");
            }
            var streamToReturn = FileOptimizer.DecompressIfNeeded(fstream, actualName);
            string originalFileName = FileOptimizer.GetOriginalFileName(actualName);

            return new FileStreamResult(streamToReturn, "application/octet-stream");
        }

        private string GetContentType(string fileName)
        {
            var ext = Path.GetExtension(fileName)?.ToLowerInvariant();
            if (ext == ".webm") return "video/webm";
            if (ext == ".mp4") return "video/mp4";
            if (ext == ".jpg" || ext == ".jpeg") return "image/jpeg";
            if (ext == ".png") return "image/png";
            return MimeMapping.GetMimeMapping(fileName);
        }

        // TODO: Added By Vishnu 17-10-2026 - Directly Display image / document download inline for preview popup & new tab
        private ActionResult FetchFileforDisplay(string fileName, string container, bool isPending)
        {
            string actualName = ResolveActualStorageFileName(fileName, container, isPending);
            var fstream = TicketDeskFileStore.GetFile(actualName, container, isPending);
            if (fstream == null)
            {
                return HttpNotFound("File not found.");
            }
            var streamToReturn = FileOptimizer.DecompressIfNeeded(fstream, actualName);
            string originalFileName = FileOptimizer.GetOriginalFileName(actualName);

            string contentType = GetContentType(originalFileName);
            Response.AddHeader("Content-Disposition", "inline; filename=\"" + Url.Encode(originalFileName) + "\"");
            return new FileStreamResult(streamToReturn, contentType);
        }

        private string ResolveActualStorageFileName(string fileName, string container, bool isPending)
        {
            try
            {
                // If requested directly or with marker
                var attachments = TicketDeskFileStore.ListAttachmentInfo(container, isPending);
                var match = attachments.FirstOrDefault(a => 
                    a.Name.Equals(fileName, StringComparison.OrdinalIgnoreCase) || 
                    FileOptimizer.GetOriginalFileName(a.Name).Equals(fileName, StringComparison.OrdinalIgnoreCase));
                
                if (match != null) return match.Name;
            }
            catch { }
            return fileName;
        }

        // --- MEDIA (SCREENSHOTS / SCREEN RECORDINGS) METHODS ---
        private const string MediaBaseFolder = "ticketdesk-mediaAttachments";

        // TODO: Added By Vishnu Date: 08-10-2026
        [HttpPost]
        [AllowAnonymous]
        [Route("uploadMedia")]
        public async Task<ActionResult> UploadMedia(Guid? tempId, int? ticketId)
        {
            var demoMode = (ConfigurationManager.AppSettings["ticketdesk:DemoModeEnabled"] ?? "false").Equals("true", StringComparison.InvariantCultureIgnoreCase);
            if (demoMode) return new EmptyResult();

            try
            {
                string containerId;
                bool isPending;

                if (ticketId.HasValue && ticketId.Value > 0)
                {
                    containerId = ticketId.Value.ToString(CultureInfo.InvariantCulture);
                    isPending = false;
                }
                else if (tempId.HasValue)
                {
                    containerId = tempId.Value.ToString();
                    isPending = true;
                }
                else
                {
                    containerId = Guid.NewGuid().ToString();
                    isPending = true;
                }

                var results = new System.Collections.Generic.List<object>();
                for (var i = 0; i < Request.Files.Count; i++)
                {
                    var file = Request.Files[i];
                    if (file == null || file.ContentLength == 0) continue;

                    var rawFileName = Path.GetFileName(file.FileName);
                    var safeFileName = Regex.Replace(rawFileName, @"[^a-zA-Z0-9._-]", "_");

                    string finalFileName;
                    long originalSize = file.ContentLength;
                    long savedSize;
                    
                    using (var streamToSave = FileOptimizer.OptimizeFile(file.InputStream, safeFileName, out finalFileName))
                    {
                        savedSize = streamToSave.Length;
                        await TicketDeskFileStore.SaveAttachmentAsync(streamToSave, finalFileName, containerId, isPending, MediaBaseFolder);
                    }
                    results.Add(new { 
                        fileName = FileOptimizer.GetOriginalFileName(finalFileName), 
                        storageFileName = finalFileName, 
                        size = savedSize, 
                        originalSize = originalSize,
                        containerId = containerId,
                        isPending = isPending
                    });
                }

                if (results.Count == 0) return new JsonCamelCaseResult { Data = new { Message = string.Empty, Success = true } };

                dynamic first = results[0];
                return new JsonCamelCaseResult
                {
                    Data = new
                    {
                        Message = string.Empty,
                        Success = true,
                        fileName = (string)first.fileName,
                        size = (long)first.size,
                        originalSize = (long)first.originalSize,
                        files = results
                    }
                };
            }
            catch (Exception ex)
            {
                Response.StatusCode = 200;
                return new JsonCamelCaseResult { Data = new { Message = ex.Message, Success = false } };
            }
        }

        // TODO: Added By Vishnu Date: 08-10-2026
        [HttpPost]
        [AllowAnonymous]
        [Route("deleteMedia")]
        public JsonResult DeleteMedia(Guid id, string fileName)
        {
            TicketDeskFileStore.DeleteAttachment(fileName, id.ToString(), true, MediaBaseFolder);
            if (!FileOptimizer.IsGzipCompressed(fileName))
            {
                TicketDeskFileStore.DeleteAttachment(fileName + FileOptimizer.GzipMarkerExtension, id.ToString(), true, MediaBaseFolder);
            }
            return new JsonCamelCaseResult { Data = new { Message = string.Empty } };
        }

        // TODO: Added By Vishnu Date: 08-10-2026
        [HttpGet]
        [AllowAnonymous]
        [Route("media/{id}/{*fileName}", Name = "GetAttachedMedia")]
        [Route("media/pending/{id}/{*fileName}", Name = "GetPendingMedia")]
        public ActionResult GetMediaFile(string id, string fileName)
        {
            bool isPending = IsFilePending(id);
            try
            {
                // Resolve actual name in Media folder
                var attachments = TicketDeskFileStore.ListAttachmentInfo(id, isPending, MediaBaseFolder);
                var match = attachments.FirstOrDefault(a => 
                    a.Name.Equals(fileName, StringComparison.OrdinalIgnoreCase) || 
                    FileOptimizer.GetOriginalFileName(a.Name).Equals(fileName, StringComparison.OrdinalIgnoreCase));
                
                string actualName = match != null ? match.Name : fileName;
                
                var fstream = TicketDeskFileStore.GetFile(actualName, id, isPending, MediaBaseFolder);
                var streamToReturn = FileOptimizer.DecompressIfNeeded(fstream, actualName);
                string originalFileName = FileOptimizer.GetOriginalFileName(actualName);

                string contentType = GetContentType(originalFileName);
                Response.AddHeader("Content-Disposition", "inline; filename=\"" + Url.Encode(originalFileName) + "\"");
                return new FileStreamResult(streamToReturn, contentType);
            }
            catch
            {
                return new HttpNotFoundResult();
            }
        }
    }
}