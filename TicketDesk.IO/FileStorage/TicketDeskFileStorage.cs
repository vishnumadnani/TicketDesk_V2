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
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Threading.Tasks;
using AzureBlobFileSystem;

namespace TicketDesk.IO
{
    public static class TicketDeskFileStore
    {
        private static IStorageProvider _currentProvider;

        internal static IStorageProvider Current
        {
            get
            {
                if (_currentProvider == null)
                {
                    var accout = AzureConnectionHelper.CloudStorageAccount;
                    if (accout != null)
                    {
                        _currentProvider = new AzureBlobStorageProvider(accout);
                    }
                    else
                    {
                        var dir = Path.Combine(AppDomain.CurrentDomain.GetData("DataDirectory").ToString(), "filestore");
                        _currentProvider = new FileSystemStorageProvider(dir);
                    }
                }
                return _currentProvider;
            }
        }

        public static bool MoveFile(string fileName, string oldContainerId, string newContainerId, bool wasPending, bool isPending, string baseFolder = "ticketdesk-attachments")
        {
            var oldPath = GetFilePath(fileName, oldContainerId, wasPending, baseFolder);
            var oldFolder = GetFileFolderPath(oldContainerId, wasPending, baseFolder);
            var newPath = GetFilePath(fileName, newContainerId, isPending, baseFolder);
            if (Current.FileExists(oldPath))
            {
                if (!isPending)
                {
                    Current.TryCreateFolder(GetFileFolderPath(newContainerId, false, baseFolder));//don't care about return value
                }
                var count = 1;
                var fileNameOnly = Path.GetFileNameWithoutExtension(fileName);
                var extension = Path.GetExtension(fileName);
                while (Current.FileExists(newPath))
                {
                    var tempFileName = string.Format("{0}({1}){2}", fileNameOnly, count++, extension);
                    newPath = GetFilePath(tempFileName, newContainerId, isPending, baseFolder);
                }

                Current.RenameFile(oldPath, newPath);
                return true;
            }
            return false;
        }

        public static Stream GetFile(string fileName, string containerId, bool isPending, string baseFolder = "ticketdesk-attachments")
        {
            var path = ResolveFilePath(fileName, containerId, isPending, baseFolder);
            var f = Current.GetFile(path);
            return f.OpenRead();
        }

        public static IEnumerable<TicketDeskFileInfo> ListAttachmentInfo(string containerId, bool isPending, string baseFolder = "ticketdesk-attachments")
        {
            var path = GetFileFolderPath(containerId, isPending, baseFolder);
            var files = Current.ListFiles(path);
            if (isPending)
            {
                files = files.Where(f => f.GetName().EndsWith(containerId));
            }
            return files.Select(f => new TicketDeskFileInfo
            {
                Name = TrimIdFromName(f.GetName(), containerId),
                Size = f.GetSize()
            });
        }

        public static async Task<bool> SaveAttachmentAsync(Stream inputStream, string fileName, string containerId, bool isPending, string baseFolder = "ticketdesk-attachments")
        {
            var folder = GetFileFolderPath(containerId, isPending, baseFolder);
            Current.TryCreateFolder(folder);

            var path = GetFilePath(fileName, containerId, isPending, baseFolder);
            if (Current.FileExists(path))
            {
                try
                {
                    Current.DeleteFile(path);
                }
                catch { }
            }

            IStorageFile storageFile = null;
            Stream fileStream = null;
            int retries = 3;
            while (retries > 0)
            {
                try
                {
                    if (Current is FileSystemStorageProvider fsProvider)
                    {
                        storageFile = fsProvider.CreateOrReplaceFile(path);
                    }
                    else
                    {
                        storageFile = Current.CreateFile(path);
                    }
                    fileStream = storageFile.OpenWrite();
                    break;
                }
                catch (IOException)
                {
                    retries--;
                    if (retries == 0)
                    {
                        var ext = Path.GetExtension(fileName);
                        var nameOnly = Path.GetFileNameWithoutExtension(fileName);
                        var uniqueName = string.Format("{0}_{1}{2}", nameOnly, DateTime.UtcNow.Ticks, ext);
                        path = GetFilePath(uniqueName, containerId, isPending, baseFolder);
                        storageFile = Current is FileSystemStorageProvider fsp ? fsp.CreateOrReplaceFile(path) : Current.CreateFile(path);
                        fileStream = storageFile.OpenWrite();
                        break;
                    }
                    await Task.Delay(150);
                }
            }

            using (fileStream)
            {
                await inputStream.CopyToAsync(fileStream);
            }
            return true;
        }

        public static bool DeleteAttachment(string fileName, string containerId, bool isPending, string baseFolder = "ticketdesk-attachments")
        {
            var path = ResolveFilePath(fileName, containerId, isPending, baseFolder);

            TryDeleteFile(path);

            // Also check and delete alternate .tdgz or uncompressed file
            if (!fileName.EndsWith(".tdgz", StringComparison.OrdinalIgnoreCase))
            {
                var gzPath = ResolveFilePath(fileName + ".tdgz", containerId, isPending, baseFolder);
                TryDeleteFile(gzPath);
            }
            else
            {
                var rawPath = ResolveFilePath(fileName.Substring(0, fileName.Length - 5), containerId, isPending, baseFolder);
                TryDeleteFile(rawPath);
            }
            return true;
        }

        private static void TryDeleteFile(string path)
        {
            if (!Current.FileExists(path)) return;

            int retries = 5;
            while (retries > 0)
            {
                try
                {
                    Current.DeleteFile(path);
                    return;
                }
                catch (IOException)
                {
                    retries--;
                    if (retries == 1)
                    {
                        GC.Collect();
                        GC.WaitForPendingFinalizers();
                    }
                    else if (retries == 0)
                    {
                        return;
                    }
                    System.Threading.Thread.Sleep(100);
                }
                catch (Exception)
                {
                    return;
                }
            }
        }

        public static bool FileExists(string fileName, string containerId, bool isPending, string baseFolder = "ticketdesk-attachments")
        {
            var path = ResolveFilePath(fileName, containerId, isPending, baseFolder);
            return Current.FileExists(path);
        }

        private static string ResolveFilePath(string fileName, string containerId, bool isPending, string baseFolder)
        {
            var path = GetFilePath(fileName, containerId, isPending, baseFolder);
            if (!Current.FileExists(path))
            {
                var decoded = System.Net.WebUtility.UrlDecode(fileName);
                if (!string.Equals(decoded, fileName, StringComparison.Ordinal))
                {
                    var decodedPath = GetFilePath(decoded, containerId, isPending, baseFolder);
                    if (Current.FileExists(decodedPath))
                    {
                        return decodedPath;
                    }
                }

                // Check .tdgz variant
                if (!fileName.EndsWith(".tdgz", StringComparison.OrdinalIgnoreCase))
                {
                    var gzPath = GetFilePath(fileName + ".tdgz", containerId, isPending, baseFolder);
                    if (Current.FileExists(gzPath))
                    {
                        return gzPath;
                    }
                }
                else
                {
                    var rawName = fileName.Substring(0, fileName.Length - 5);
                    var rawPath = GetFilePath(rawName, containerId, isPending, baseFolder);
                    if (Current.FileExists(rawPath))
                    {
                        return rawPath;
                    }
                }
            }
            return path;
        }

        private static string GetFilePath(string fileName, string containerId, bool isPending, string baseFolder)
        {
            if (isPending)
            {
                fileName = string.Format("{0}.{1}", fileName, containerId);
            }
            var path = GetFileFolderPath(containerId, isPending, baseFolder);
            return Current.Combine(path, fileName);
        }

        private static string TrimIdFromName(string fileName, string containerId)
        {
            return fileName.EndsWith(containerId) ? fileName.Substring(0, fileName.Length - (containerId.Length + 1)) : fileName;
        }

        private static string GetFileFolderPath(string containerId, bool isPending, string baseFolder)
        {
            var path = Current.Combine(baseFolder, isPending ? "pending" : containerId);
            return path;
        }
    }
}