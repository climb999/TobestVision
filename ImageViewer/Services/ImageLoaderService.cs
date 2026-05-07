using System.IO;
using System.Windows.Media;
using System.Windows.Media.Imaging;

namespace ImageViewer.Services;

public static class ImageLoaderService
{
    private static readonly string[] SupportedExtensions = { ".jpg", ".jpeg", ".png", ".bmp", ".gif", ".tiff", ".tif", ".webp" };

    public static bool IsSupported(string filePath)
    {
        var ext = Path.GetExtension(filePath).ToLowerInvariant();
        return SupportedExtensions.Contains(ext);
    }

    public static BitmapSource? LoadImageAsync(string filePath, int? maxWidth = null, int? maxHeight = null)
    {
        return LoadImage(filePath, maxWidth, maxHeight);
    }

    public static BitmapSource? LoadImage(string filePath, int? maxWidth = null, int? maxHeight = null)
    {
        try
        {
            if (!File.Exists(filePath))
                return null;

            var ext = Path.GetExtension(filePath).ToLowerInvariant();

            // TIFF files need special handling for CMYK and indexed color formats
            if (ext == ".tiff" || ext == ".tif")
            {
                return LoadTiffImage(filePath, maxWidth, maxHeight);
            }

            return LoadStandardImage(filePath, maxWidth, maxHeight);
        }
        catch
        {
            return null;
        }
    }

    private static BitmapSource? LoadTiffImage(string filePath, int? maxWidth, int? maxHeight)
    {
        using var stream = new FileStream(filePath, FileMode.Open, FileAccess.Read);
        var decoder = BitmapDecoder.Create(stream, BitmapCreateOptions.PreservePixelFormat, BitmapCacheOption.OnLoad);
        if (decoder.Frames.Count == 0)
            return null;

        var frame = decoder.Frames[0];
        BitmapSource result = frame;

        // Convert CMYK and indexed color formats to Bgr32 for proper display
        if (NeedsColorConversion(frame.Format))
        {
            result = new FormatConvertedBitmap(frame, PixelFormats.Gray8, null, 0);
        }

        // Scale for thumbnails using TransformedBitmap (can't use DecodePixelWidth with BitmapDecoder)
        if (maxWidth.HasValue || maxHeight.HasValue)
        {
            double scaleX = 1, scaleY = 1;
            if (maxWidth.HasValue && result.PixelWidth > maxWidth.Value)
                scaleX = maxWidth.Value / (double)result.PixelWidth;
            if (maxHeight.HasValue && result.PixelHeight > maxHeight.Value)
                scaleY = maxHeight.Value / (double)result.PixelHeight;
            var scale = Math.Min(scaleX, scaleY);
            if (scale < 1)
            {
                result = new TransformedBitmap(result, new ScaleTransform(scale, scale));
            }
        }

        result.Freeze();
        return result;
    }

    private static bool NeedsColorConversion(PixelFormat format)
    {
        return format == PixelFormats.Cmyk32 ||
               format == PixelFormats.Indexed1 ||
               format == PixelFormats.Indexed2 ||
               format == PixelFormats.Indexed4 ||
               format == PixelFormats.Indexed8;
    }

    private static BitmapSource? LoadStandardImage(string filePath, int? maxWidth, int? maxHeight)
    {
        var bitmap = new BitmapImage();

        using var stream = new FileStream(filePath, FileMode.Open, FileAccess.Read);
        bitmap.BeginInit();
        bitmap.CacheOption = BitmapCacheOption.OnLoad;

        if (maxWidth.HasValue)
            bitmap.DecodePixelWidth = maxWidth.Value;
        if (maxHeight.HasValue)
            bitmap.DecodePixelHeight = maxHeight.Value;

        bitmap.StreamSource = stream;
        bitmap.EndInit();
        bitmap.Freeze();

        return bitmap;
    }

    public static BitmapSource? LoadFullImageAsync(string filePath)
    {
        return LoadImage(filePath);
    }

    public static List<string> GetImageFilesAsync(string folderPath)
    {
        try
        {
            return Directory.EnumerateFiles(folderPath, "*.*", SearchOption.TopDirectoryOnly)
                .Where(IsSupported)
                .OrderBy(f => f)
                .ToList();
        }
        catch
        {
            return new List<string>();
        }
    }
}