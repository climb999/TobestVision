using System.Collections.Concurrent;
using System.Windows.Media.Imaging;

namespace ImageViewer.Services;

public class ThumbnailCache
{
    private readonly ConcurrentDictionary<string, BitmapSource> _cache = new();
    private readonly int _thumbnailWidth;
    private readonly int _thumbnailHeight;

    public int Count => _cache.Count;

    public ThumbnailCache(int thumbnailWidth = 100, int thumbnailHeight = 75)
    {
        _thumbnailWidth = thumbnailWidth;
        _thumbnailHeight = thumbnailHeight;
    }

    public bool TryGet(string path, out BitmapSource? thumbnail)
    {
        return _cache.TryGetValue(path, out thumbnail);
    }

    public BitmapSource? GetOrAdd(string path)
    {
        return _cache.GetOrAdd(path, p => CreateThumbnail(p));
    }

    public void Add(string path, BitmapSource thumbnail)
    {
        _cache.TryAdd(path, thumbnail);
    }

    public void Remove(string path)
    {
        _cache.TryRemove(path, out _);
    }

    public void Clear()
    {
        _cache.Clear();
    }

    private BitmapSource? CreateThumbnail(string path)
    {
        return ImageLoaderService.LoadImageAsync(path, _thumbnailWidth, _thumbnailHeight);
    }

    public void Preload(IEnumerable<string> paths, IProgress<int>? progress = null,
        CancellationToken cancellationToken = default)
    {
        var pathList = paths.ToList();
        var loaded = 0;

        foreach (var path in pathList)
        {
            cancellationToken.ThrowIfCancellationRequested();

            if (!_cache.ContainsKey(path))
            {
                var thumbnail = ImageLoaderService.LoadImageAsync(path, _thumbnailWidth, _thumbnailHeight);
                if (thumbnail != null)
                {
                    _cache.TryAdd(path, thumbnail);
                }
            }

            Interlocked.Increment(ref loaded);
            progress?.Report(loaded);
        }
    }
}