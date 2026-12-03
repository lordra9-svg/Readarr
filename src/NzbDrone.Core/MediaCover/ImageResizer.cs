using System;
using System.IO;
using NzbDrone.Common.Disk;
using NzbDrone.Common.EnvironmentInfo;
using SkiaSharp;

namespace NzbDrone.Core.MediaCover
{
    public interface IImageResizer
    {
        void Resize(string source, string destination, int height);
    }

    public class ImageResizer : IImageResizer
    {
        private const int JpegQuality = 92;

        private readonly IDiskProvider _diskProvider;
        private readonly bool _enabled;

        public ImageResizer(IDiskProvider diskProvider, IPlatformInfo platformInfo)
        {
            _diskProvider = diskProvider;
            _enabled = true;
        }

        public void Resize(string source, string destination, int height)
        {
            if (!_enabled)
            {
                return;
            }

            try
            {
                // SkiaSharp has no GIF encoder. Leaving the original in place is
                // preferable to writing a GIF extension over a different format.
                if (Path.GetExtension(destination).Equals(".gif", StringComparison.OrdinalIgnoreCase))
                {
                    _diskProvider.CopyFile(source, destination, true);
                    return;
                }

                using var sourceBitmap = SKBitmap.Decode(source)
                    ?? throw new InvalidOperationException($"Unable to decode image '{source}'");

                var width = Math.Max(1, (int)Math.Round(sourceBitmap.Width * (double)height / sourceBitmap.Height));

                using var sourceImage = SKImage.FromBitmap(sourceBitmap);
                using var surface = SKSurface.Create(new SKImageInfo(width, height, SKColorType.Rgba8888, SKAlphaType.Premul));
                using var paint = new SKPaint { IsAntialias = true };

                surface.Canvas.Clear(SKColors.Transparent);
                surface.Canvas.DrawImage(
                    sourceImage,
                    new SKRect(0, 0, width, height),
                    new SKSamplingOptions(SKFilterMode.Linear, SKMipmapMode.Linear),
                    paint);

                using var resizedImage = surface.Snapshot();
                using var data = resizedImage.Encode(GetImageFormat(destination), JpegQuality)
                    ?? throw new InvalidOperationException($"Unable to encode image '{destination}'");

                using var stream = File.Create(destination);
                data.SaveTo(stream);
            }
            catch
            {
                if (_diskProvider.FileExists(destination))
                {
                    _diskProvider.DeleteFile(destination);
                }

                throw;
            }
        }

        private static SKEncodedImageFormat GetImageFormat(string path)
        {
            return Path.GetExtension(path).ToLowerInvariant() switch
            {
                ".png" => SKEncodedImageFormat.Png,
                ".webp" => SKEncodedImageFormat.Webp,
                ".bmp" => SKEncodedImageFormat.Bmp,
                _ => SKEncodedImageFormat.Jpeg
            };
        }
    }
}
