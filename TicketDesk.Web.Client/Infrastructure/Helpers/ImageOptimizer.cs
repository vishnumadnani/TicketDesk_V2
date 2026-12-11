using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Imaging;
using System.IO;
using System.Linq;

namespace TicketDesk.Web.Client.Infrastructure.Helpers
{
    public static class ImageOptimizer
    {
        private static readonly string[] CompressibleExtensions = { ".jpg", ".jpeg", ".png", ".bmp" };
        private const int MaxDimension = 1920;          // Max width/height to constrain oversized 4K/camera images
        private const long JpegQuality = 80L;            // Sweet spot: 80% quality delivers crystal clear text & screenshots with ~80% size savings
        private const long MinSizeToCompress = 100 * 1024; // Only compress images larger than 100 KB

        /// <summary>
        /// Analyzes and smartly compresses an image if size savings are possible, keeping screenshot text crisp.
        /// If compression cannot be performed, original stream is returned safely.
        /// </summary>
        public static Stream OptimizeImage(Stream inputStream, string fileName, out string resultFileName)
        {
            resultFileName = fileName;

            if (inputStream == null)
            {
                return inputStream;
            }

            var extension = Path.GetExtension(fileName)?.ToLowerInvariant();
            if (string.IsNullOrEmpty(extension) || !CompressibleExtensions.Contains(extension))
            {
                return inputStream;
            }

            long streamLength = 0;
            try
            {
                if (inputStream.CanSeek)
                {
                    streamLength = inputStream.Length;
                    inputStream.Position = 0;
                }
            }
            catch
            {
                // Unseekable streams continue
            }

            // Skip tiny files (< 100 KB) as compression yields negligible gains
            if (streamLength > 0 && streamLength <= MinSizeToCompress)
            {
                return inputStream;
            }

            try
            {
                using (var originalImage = Image.FromStream(inputStream, true, true))
                {
                    int originalWidth = originalImage.Width;
                    int originalHeight = originalImage.Height;

                    int targetWidth = originalWidth;
                    int targetHeight = originalHeight;

                    // Calculate proportional aspect ratio scaling if beyond bounds
                    if (originalWidth > MaxDimension || originalHeight > MaxDimension)
                    {
                        double ratio = Math.Min((double)MaxDimension / originalWidth, (double)MaxDimension / originalHeight);
                        targetWidth = Math.Max(1, (int)(originalWidth * ratio));
                        targetHeight = Math.Max(1, (int)(originalHeight * ratio));
                    }

                    // Render with high quality bicubic interpolation
                    using (var canvas = new Bitmap(targetWidth, targetHeight, PixelFormat.Format24bppRgb))
                    {
                        using (var graphics = Graphics.FromImage(canvas))
                        {
                            graphics.CompositingQuality = CompositingQuality.HighQuality;
                            graphics.InterpolationMode = InterpolationMode.HighQualityBicubic;
                            graphics.SmoothingMode = SmoothingMode.HighQuality;
                            graphics.PixelOffsetMode = PixelOffsetMode.HighQuality;

                            // White background in case the image had transparent layers
                            graphics.Clear(Color.White);
                            graphics.DrawImage(originalImage, 0, 0, targetWidth, targetHeight);
                        }

                        var outputStream = new MemoryStream();
                        var jpegCodec = GetEncoder(ImageFormat.Jpeg);
                        var encoderParams = new EncoderParameters(1);
                        encoderParams.Param[0] = new EncoderParameter(Encoder.Quality, JpegQuality);

                        canvas.Save(outputStream, jpegCodec, encoderParams);
                        outputStream.Position = 0;

                        // Only replace if the compressed version is actually smaller than original
                        if (streamLength == 0 || outputStream.Length < streamLength)
                        {
                            if (extension != ".jpg" && extension != ".jpeg")
                            {
                                resultFileName = Path.ChangeExtension(fileName, ".jpg");
                            }
                            return outputStream;
                        }
                        else
                        {
                            outputStream.Dispose();
                        }
                    }
                }
            }
            catch
            {
                // In case of unsupported color profiles or corrupt chunks, fallback gracefully to original
            }

            try
            {
                if (inputStream.CanSeek) inputStream.Position = 0;
            }
            catch { }

            return inputStream;
        }

        private static ImageCodecInfo GetEncoder(ImageFormat format)
        {
            return ImageCodecInfo.GetImageEncoders()
                .FirstOrDefault(codec => codec.FormatID == format.Guid);
        }
    }
}
