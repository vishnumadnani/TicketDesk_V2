using System;
using System.IO;
using System.IO.Compression;
using System.Linq;

namespace TicketDesk.Web.Client.Infrastructure.Helpers
{
    public static class FileOptimizer
    {
        private static readonly string[] OfficeExtensions = { ".xlsx", ".xlsm", ".docx", ".pptx" };
        private static readonly string[] CompressibleImageExtensions = { ".png", ".jpg", ".jpeg", ".bmp" };
        private static readonly string[] MediaExtensions = { ".webm", ".mp4", ".mkv", ".avi", ".mov", ".mp3", ".wav", ".ogg", ".aac" };
        private static readonly string[] GzipExtensions = { ".csv", ".txt", ".log", ".json", ".xml", ".sql" };

        public const string GzipMarkerExtension = ".tdgz";

        public static bool IsGzipCompressed(string fileName)
        {
            return fileName != null && fileName.EndsWith(GzipMarkerExtension, StringComparison.OrdinalIgnoreCase);
        }

        public static string GetOriginalFileName(string fileName)
        {
            if (IsGzipCompressed(fileName))
            {
                return fileName.Substring(0, fileName.Length - GzipMarkerExtension.Length);
            }
            return fileName;
        }

        /// <summary>
        /// Analyzes and optimizes files:
        /// 1. Images (.jpg, .png) -> Resized & compressed via ImageOptimizer
        /// 2. Office docs (.xlsx, .docx, .pptx) -> Embedded media/screenshots inside are compressed
        /// 3. Text files (.csv, .txt, .log, .json, .sql) -> Compressed via GZip stream
        /// </summary>
        public static Stream OptimizeFile(Stream inputStream, string fileName, out string resultFileName)
        {
            resultFileName = fileName;
            if (inputStream == null) return inputStream;

            var ext = Path.GetExtension(fileName)?.ToLowerInvariant();
            if (string.IsNullOrEmpty(ext)) return inputStream;

            // 1. Direct Images
            if (CompressibleImageExtensions.Contains(ext))
            {
                return ImageOptimizer.OptimizeImage(inputStream, fileName, out resultFileName);
            }

            // 2. Office files (.xlsx, .docx, .pptx) - first optimize embedded screenshots/media
            Stream currentStream = inputStream;
            if (OfficeExtensions.Contains(ext))
            {
                var optimizedOffice = OptimizeOfficePackage(inputStream);
                if (optimizedOffice != null)
                {
                    currentStream = optimizedOffice;
                }
            }

            // TODO: Added By Vishnu 07-10-2026
            // 3. Skip GZip for pre-compressed video and audio media (VLC/players need raw container)
            if (MediaExtensions.Contains(ext))
            {
                return currentStream;
            }

            // 4. Transparent Storage Compression:
            // Applies to text files (.csv, .txt, .log) AND large documents (.xlsx, .docx, etc.)
            // If GZip achieves space savings on disk, store it compressed!
            var gzipped = CompressGzip(currentStream);
            if (gzipped != null)
            {
                resultFileName = fileName + GzipMarkerExtension;
                return gzipped;
            }

            return currentStream;
        }

        /// <summary>
        /// Decompresses a stream if it was compressed with GZip.
        /// </summary>
        public static Stream DecompressIfNeeded(Stream stream, string fileName)
        {
            if (IsGzipCompressed(fileName))
            {
                try
                {
                    if (stream.CanSeek) stream.Position = 0;
                    var decompressedStream = new MemoryStream();
                    using (var gz = new GZipStream(stream, CompressionMode.Decompress, leaveOpen: true))
                    {
                        gz.CopyTo(decompressedStream);
                    }
                    try { stream.Dispose(); } catch { }
                    decompressedStream.Position = 0;
                    return decompressedStream;
                }
                catch
                {
                    if (stream.CanSeek) stream.Position = 0;
                    return stream;
                }
            }
            return stream;
        }

        private static Stream OptimizeOfficePackage(Stream inputStream)
        {
            try
            {
                if (inputStream.CanSeek) inputStream.Position = 0;

                var workingMem = new MemoryStream();
                inputStream.CopyTo(workingMem);
                workingMem.Position = 0;

                bool modified = false;

                using (var archive = new ZipArchive(workingMem, ZipArchiveMode.Update, leaveOpen: true))
                {
                    var mediaEntries = archive.Entries
                        .Where(e => (e.FullName.StartsWith("xl/media/", StringComparison.OrdinalIgnoreCase) ||
                                     e.FullName.StartsWith("word/media/", StringComparison.OrdinalIgnoreCase) ||
                                     e.FullName.StartsWith("ppt/media/", StringComparison.OrdinalIgnoreCase)) &&
                                     CompressibleImageExtensions.Contains(Path.GetExtension(e.Name)?.ToLowerInvariant()))
                        .ToList();

                    foreach (var entry in mediaEntries)
                    {
                        byte[] originalBytes;
                        using (var entryStream = entry.Open())
                        using (var ms = new MemoryStream())
                        {
                            entryStream.CopyTo(ms);
                            originalBytes = ms.ToArray();
                        }

                        if (originalBytes.Length < 100 * 1024) continue; // Skip images under 100KB

                        using (var imgInput = new MemoryStream(originalBytes))
                        {
                            string optName;
                            using (var optStream = ImageOptimizer.OptimizeImage(imgInput, entry.Name, out optName))
                            {
                                if (optStream != null && optStream != imgInput && optStream.Length < originalBytes.Length)
                                {
                                    var fullName = entry.FullName;
                                    entry.Delete();

                                    var newEntry = archive.CreateEntry(fullName, CompressionLevel.Optimal);
                                    using (var newEntryStream = newEntry.Open())
                                    {
                                        optStream.Position = 0;
                                        optStream.CopyTo(newEntryStream);
                                    }
                                    modified = true;
                                }
                            }
                        }
                    }
                }

                if (modified)
                {
                    workingMem.Position = 0;
                    return workingMem;
                }

                workingMem.Dispose();
                if (inputStream.CanSeek) inputStream.Position = 0;
                return null;
            }
            catch
            {
                if (inputStream.CanSeek) inputStream.Position = 0;
                return null;
            }
        }

        private static Stream CompressGzip(Stream inputStream)
        {
            try
            {
                if (inputStream.CanSeek) inputStream.Position = 0;

                var outStream = new MemoryStream();
                using (var gz = new GZipStream(outStream, CompressionLevel.Optimal, leaveOpen: true))
                {
                    inputStream.CopyTo(gz);
                }

                outStream.Position = 0;

                // Only keep GZip if it actually saved space
                long origLen = inputStream.CanSeek ? inputStream.Length : 0;
                if (origLen > 0 && outStream.Length >= origLen)
                {
                    outStream.Dispose();
                    if (inputStream.CanSeek) inputStream.Position = 0;
                    return null;
                }

                return outStream;
            }
            catch
            {
                if (inputStream.CanSeek) inputStream.Position = 0;
                return null;
            }
        }
    }
}
