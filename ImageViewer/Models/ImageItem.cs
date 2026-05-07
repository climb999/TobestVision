using System.ComponentModel;
using System.IO;
using System.Windows.Media.Imaging;

namespace ImageViewer.Models;

public class ImageItem : INotifyPropertyChanged
{
    private BitmapSource? _thumbnail;
    private BitmapSource? _fullImage;
    private bool _isLoading;
    private bool _isSelected;

    public string FilePath { get; }
    public string FileName { get; }
    public long FileSize { get; }

    public BitmapSource? Thumbnail
    {
        get => _thumbnail;
        set { _thumbnail = value; OnPropertyChanged(nameof(Thumbnail)); }
    }

    public BitmapSource? FullImage
    {
        get => _fullImage;
        set { _fullImage = value; OnPropertyChanged(nameof(FullImage)); }
    }

    public bool IsLoading
    {
        get => _isLoading;
        set { _isLoading = value; OnPropertyChanged(nameof(IsLoading)); }
    }

    public bool IsSelected
    {
        get => _isSelected;
        set { _isSelected = value; OnPropertyChanged(nameof(IsSelected)); }
    }

    public ImageItem(string filePath)
    {
        FilePath = filePath;
        FileName = Path.GetFileName(filePath);

        try
        {
            FileSize = new FileInfo(filePath).Length;
        }
        catch
        {
            FileSize = 0;
        }
    }

    public event PropertyChangedEventHandler? PropertyChanged;

    protected virtual void OnPropertyChanged(string propertyName)
    {
        PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(propertyName));
    }
}