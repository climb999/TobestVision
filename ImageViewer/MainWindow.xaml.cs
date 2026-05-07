using System.Collections.ObjectModel;
using System.ComponentModel;
using System.Runtime.CompilerServices;
using System.Windows;
using System.Windows.Input;
using System.Windows.Media.Imaging;
using ImageViewer.Controls;
using ImageViewer.Models;
using ImageViewer.Services;

namespace ImageViewer;

public partial class MainWindow : Window, INotifyPropertyChanged
{
    private readonly ThumbnailCache _thumbnailCache = new(100, 75);
    private CancellationTokenSource? _loadCancellation;
    private int _currentIndex = -1;

    private ObservableCollection<ImageItem> _thumbnails = new();
    private ImageItem? _selectedImage;
    private BitmapSource? _currentImage;
    private string? _currentFolderPath;
    private bool _isLoadingImage;
    private string _imageInfo = "";
    private string _imageCountInfo = "";

    public ObservableCollection<ImageItem> Thumbnails => _thumbnails;

    public ImageItem? SelectedImage
    {
        get => _selectedImage;
        set { _selectedImage = value; OnPropertyChanged(); UpdateCurrentImage(); }
    }

    public BitmapSource? CurrentImage
    {
        get => _currentImage;
        set { _currentImage = value; OnPropertyChanged(); }
    }

    public string? CurrentFolderPath
    {
        get => _currentFolderPath;
        set { _currentFolderPath = value; OnPropertyChanged(); }
    }

    public bool IsLoadingImage
    {
        get => _isLoadingImage;
        set { _isLoadingImage = value; OnPropertyChanged(); }
    }

    public string ImageInfo
    {
        get => _imageInfo;
        set { _imageInfo = value; OnPropertyChanged(); }
    }

    public string ImageCountInfo
    {
        get => _imageCountInfo;
        set { _imageCountInfo = value; OnPropertyChanged(); }
    }

    public bool HasFolderLoaded => !string.IsNullOrEmpty(CurrentFolderPath) && Thumbnails.Count > 0;
    public bool HasSelectedImage => SelectedImage != null;

    public ICommand OpenFolderCommand { get; }
    public ICommand PreviousImageCommand { get; }
    public ICommand NextImageCommand { get; }

    public MainWindow()
    {
        InitializeComponent();
        DataContext = this;

        OpenFolderCommand = new RelayCommand(OpenFolder);
        PreviousImageCommand = new RelayCommand(PreviousImage, CanNavigateImages);
        NextImageCommand = new RelayCommand(NextImage, CanNavigateImages);

        KeyDown += OnKeyDown;
        Loaded += OnLoaded;
    }

    private void OnLoaded(object sender, RoutedEventArgs e)
    {
        ImageControl.Focus();
    }

    private void OnKeyDown(object sender, KeyEventArgs e)
    {
        switch (e.Key)
        {
            case Key.O when Keyboard.Modifiers == ModifierKeys.Control:
                OpenFolder();
                e.Handled = true;
                break;
            case Key.Left:
                PreviousImage();
                e.Handled = true;
                break;
            case Key.Right:
                NextImage();
                e.Handled = true;
                break;
            case Key.Home:
                SelectFirstImage();
                e.Handled = true;
                break;
            case Key.End:
                SelectLastImage();
                e.Handled = true;
                break;
            case Key.R when Keyboard.Modifiers == ModifierKeys.Control:
                ImageControl.ResetView();
                e.Handled = true;
                break;
            case Key.F:
                ImageControl.FitToScreen();
                e.Handled = true;
                break;
            case Key.Add:
            case Key.OemPlus:
                ImageControl.ZoomIn();
                e.Handled = true;
                break;
            case Key.Subtract:
            case Key.OemMinus:
                ImageControl.ZoomOut();
                e.Handled = true;
                break;
        }
    }

    private void OpenFolder()
    {
        var dialog = new Microsoft.Win32.OpenFolderDialog
        {
            Title = "选择图片文件夹",
            Multiselect = false
        };

        if (dialog.ShowDialog() == true)
        {
            LoadFolder(dialog.FolderName);
        }
    }

    private void LoadFolder(string folderPath)
    {
        _loadCancellation?.Cancel();
        _loadCancellation = new CancellationTokenSource();

        Thumbnails.Clear();
        SelectedImage = null;
        CurrentImage = null;
        _thumbnailCache.Clear();
        _currentIndex = -1;

        CurrentFolderPath = folderPath;
        OnPropertyChanged(nameof(HasFolderLoaded));

        var imageFiles = ImageLoaderService.GetImageFilesAsync(folderPath);
        if (imageFiles.Count == 0)
        {
            MessageBox.Show("文件夹中没有支持的图片文件", "提示", MessageBoxButton.OK, MessageBoxImage.Information);
            return;
        }

        foreach (var file in imageFiles)
        {
            Thumbnails.Add(new ImageItem(file));
        }

        ImageCountInfo = $"共 {Thumbnails.Count} 张图片";
        OnPropertyChanged(nameof(HasFolderLoaded));

        // 设置缩略图栏的数据源
        ThumbnailStripControl.Thumbnails = Thumbnails;

        IsLoadingImage = true;
        var progress = new Progress<int>(count =>
        {
            ThumbnailStripControl.SetProgress(count, imageFiles.Count);
            if (count <= Thumbnails.Count)
            {
                var item = Thumbnails[count - 1];
                if (_thumbnailCache.TryGet(item.FilePath, out var thumb))
                {
                    item.Thumbnail = thumb;
                }
            }
        });

        ThumbnailStripControl.SetLoading(true);

        try
        {
            _thumbnailCache.Preload(imageFiles, progress, _loadCancellation.Token);
        }
        catch (OperationCanceledException)
        {
        }

        ThumbnailStripControl.SetLoading(false);
        IsLoadingImage = false;

        if (Thumbnails.Count > 0)
        {
            SelectFirstImage();
        }
    }

    private void OnImageSelected(object sender, ImageItem? item)
    {
        if (item != null)
        {
            _currentIndex = Thumbnails.IndexOf(item);
            SelectedImage = item;
        }
    }

    private void UpdateCurrentImage()
    {
        if (SelectedImage == null)
        {
            CurrentImage = null;
            ImageInfo = "";
            OnPropertyChanged(nameof(HasSelectedImage));
            return;
        }

        OnPropertyChanged(nameof(HasSelectedImage));

        IsLoadingImage = true;

        try
        {
            var image = ImageLoaderService.LoadFullImageAsync(SelectedImage.FilePath);
            CurrentImage = image;

            if (image != null)
            {
                ImageInfo = $"{image.PixelWidth} × {image.PixelHeight}";
            }
            else
            {
                ImageInfo = "无法加载";
            }
        }
        catch
        {
            CurrentImage = null;
            ImageInfo = "加载失败";
        }

        IsLoadingImage = false;
        ImageControl.ResetView();
    }

    private bool CanNavigateImages()
    {
        return Thumbnails.Count > 0;
    }

    private void PreviousImage()
    {
        if (Thumbnails.Count == 0) return;

        _currentIndex--;
        if (_currentIndex < 0)
            _currentIndex = Thumbnails.Count - 1;

        SelectedImage = Thumbnails[_currentIndex];
        ThumbnailStripControl.ThumbnailList.SelectedItem = SelectedImage;
        ThumbnailStripControl.ScrollToSelected();
    }

    private void NextImage()
    {
        if (Thumbnails.Count == 0) return;

        _currentIndex++;
        if (_currentIndex >= Thumbnails.Count)
            _currentIndex = 0;

        SelectedImage = Thumbnails[_currentIndex];
        ThumbnailStripControl.ThumbnailList.SelectedItem = SelectedImage;
        ThumbnailStripControl.ScrollToSelected();
    }

    private void SelectFirstImage()
    {
        if (Thumbnails.Count == 0) return;
        _currentIndex = 0;
        SelectedImage = Thumbnails[0];
        ThumbnailStripControl.ThumbnailList.SelectedItem = SelectedImage;
        ThumbnailStripControl.ScrollToSelected();
    }

    private void SelectLastImage()
    {
        if (Thumbnails.Count == 0) return;
        _currentIndex = Thumbnails.Count - 1;
        SelectedImage = Thumbnails[_currentIndex];
        ThumbnailStripControl.ThumbnailList.SelectedItem = SelectedImage;
        ThumbnailStripControl.ScrollToSelected();
    }

    public event PropertyChangedEventHandler? PropertyChanged;

    protected void OnPropertyChanged([CallerMemberName] string? propertyName = null)
    {
        PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(propertyName));
    }
}

public class RelayCommand : ICommand
{
    private readonly Action _execute;
    private readonly Func<bool>? _canExecute;

    public RelayCommand(Action execute, Func<bool>? canExecute = null)
    {
        _execute = execute;
        _canExecute = canExecute;
    }

    public bool CanExecute(object? parameter)
    {
        return _canExecute?.Invoke() ?? true;
    }

    public void Execute(object? parameter)
    {
        _execute();
    }

    public event EventHandler? CanExecuteChanged
    {
        add => CommandManager.RequerySuggested += value;
        remove => CommandManager.RequerySuggested -= value;
    }
}