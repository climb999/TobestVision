using System.Collections.ObjectModel;
using System.Windows;
using System.Windows.Controls;
using ImageViewer.Models;

namespace ImageViewer.Controls;

public partial class ThumbnailStrip : UserControl
{
    public static readonly DependencyProperty ThumbnailsProperty =
        DependencyProperty.Register(nameof(Thumbnails), typeof(ObservableCollection<ImageItem>), typeof(ThumbnailStrip),
            new PropertyMetadata(null, OnThumbnailsChanged));

    public ObservableCollection<ImageItem>? Thumbnails
    {
        get => (ObservableCollection<ImageItem>?)GetValue(ThumbnailsProperty);
        set => SetValue(ThumbnailsProperty, value);
    }

    public event EventHandler<ImageItem?>? ImageSelected;

    public ThumbnailStrip()
    {
        InitializeComponent();
        Thumbnails = new ObservableCollection<ImageItem>();
        ThumbnailList.SelectionChanged += OnSelectionChanged;
    }

    private static void OnThumbnailsChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
    {
        var control = (ThumbnailStrip)d;
        control.UpdateEmptyHint();
    }

    private void OnSelectionChanged(object sender, SelectionChangedEventArgs e)
    {
        if (ThumbnailList.SelectedItem is ImageItem item)
        {
            ImageSelected?.Invoke(this, item);
        }
    }

    private void UpdateEmptyHint()
    {
        EmptyHint.Visibility = Thumbnails == null || Thumbnails.Count == 0 ? Visibility.Visible : Visibility.Collapsed;
    }

    public void ScrollToSelected()
    {
        if (ThumbnailList.SelectedItem != null)
        {
            ThumbnailList.ScrollIntoView(ThumbnailList.SelectedItem);
        }
    }

    public void Clear()
    {
        Thumbnails?.Clear();
        UpdateEmptyHint();
    }

    public void SetProgress(int current, int total)
    {
        if (total > 0)
        {
            LoadingProgress.Value = (int)((double)current / total * 100);
        }
    }

    public void SetLoading(bool isLoading)
    {
        LoadingProgress.Visibility = isLoading ? Visibility.Visible : Visibility.Collapsed;
    }
}