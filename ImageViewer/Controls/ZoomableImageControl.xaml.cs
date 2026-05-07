using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using System.Windows.Threading;

namespace ImageViewer.Controls;

public partial class ZoomableImageControl : UserControl
{
    private Point _lastMousePosition;
    private bool _isDragging;
    private DispatcherTimer? _zoomInfoTimer;
    private bool _needsFitToScreen;

    private const double MinScale = 0.1;
    private const double MaxScale = 20.0;
    private const double ZoomStep = 0.15;

    public static readonly DependencyProperty ImageSourceProperty =
        DependencyProperty.Register(nameof(ImageSource), typeof(BitmapSource), typeof(ZoomableImageControl),
            new PropertyMetadata(null, OnImageSourceChanged));

    public BitmapSource? ImageSource
    {
        get => (BitmapSource?)GetValue(ImageSourceProperty);
        set => SetValue(ImageSourceProperty, value);
    }

    public static readonly DependencyProperty IsLoadingProperty =
        DependencyProperty.Register(nameof(IsLoading), typeof(bool), typeof(ZoomableImageControl),
            new PropertyMetadata(false, OnIsLoadingChanged));

    public bool IsLoading
    {
        get => (bool)GetValue(IsLoadingProperty);
        set => SetValue(IsLoadingProperty, value);
    }

    public ZoomableImageControl()
    {
        InitializeComponent();
        InitializeZoomInfoTimer();

        MouseWheel += OnMouseWheel;
        MouseLeftButtonDown += OnMouseLeftButtonDown;
        MouseLeftButtonUp += OnMouseLeftButtonUp;
        MouseMove += OnMouseMove;
        MouseDoubleClick += OnMouseDoubleClick;

        ManipulationStarting += (s, e) => { e.ManipulationContainer = ImageContainer; e.Handled = true; };
        ManipulationDelta += OnManipulationDelta;

        ImageContainer.SizeChanged += OnContainerSizeChanged;
    }

    private void InitializeZoomInfoTimer()
    {
        _zoomInfoTimer = new DispatcherTimer
        {
            Interval = TimeSpan.FromSeconds(2)
        };
        _zoomInfoTimer.Tick += (s, e) =>
        {
            ZoomInfoBorder.Visibility = Visibility.Collapsed;
            _zoomInfoTimer.Stop();
        };
    }

    private static void OnImageSourceChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
    {
        var control = (ZoomableImageControl)d;
        control.MainImage.Source = (BitmapSource?)e.NewValue;
        control.FitToScreen();
        control.UpdateHintVisibility();
    }

    private static void OnIsLoadingChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
    {
        var control = (ZoomableImageControl)d;
        control.LoadingOverlay.Visibility = control.IsLoading ? Visibility.Visible : Visibility.Collapsed;
    }

    private void UpdateHintVisibility()
    {
        HintText.Visibility = ImageSource == null ? Visibility.Visible : Visibility.Collapsed;
    }

    private void OnContainerSizeChanged(object sender, SizeChangedEventArgs e)
    {
        if (_needsFitToScreen && ImageSource != null)
        {
            FitToScreen();
            _needsFitToScreen = false;
        }
    }

    private void OnMouseWheel(object sender, MouseWheelEventArgs e)
    {
        if (ImageSource == null) return;

        e.Handled = true;

        var oldScale = ScaleTransform.ScaleX;
        var delta = e.Delta > 0 ? ZoomStep : -ZoomStep;
        var newScale = oldScale * (1 + delta);
        newScale = Math.Clamp(newScale, MinScale, MaxScale);

        var mousePos = e.GetPosition(ImageContainer);
        var containerSize = ImageContainer.RenderSize;

        // With RenderTransformOrigin="0.5,0.5", the image center in container coords:
        var centerX = containerSize.Width / 2 + TranslateTransform.X;
        var centerY = containerSize.Height / 2 + TranslateTransform.Y;

        // Image point offset from center
        var imageOffsetX = (mousePos.X - centerX) / oldScale;
        var imageOffsetY = (mousePos.Y - centerY) / oldScale;

        ScaleTransform.ScaleX = newScale;
        ScaleTransform.ScaleY = newScale;

        // Keep the same image point under the mouse
        TranslateTransform.X = mousePos.X - imageOffsetX * newScale - containerSize.Width / 2;
        TranslateTransform.Y = mousePos.Y - imageOffsetY * newScale - containerSize.Height / 2;

        ConstrainTranslation();
        ShowZoomInfo();
    }

    private void OnMouseLeftButtonDown(object sender, MouseButtonEventArgs e)
    {
        if (ImageSource == null) return;

        _isDragging = true;
        _lastMousePosition = e.GetPosition(ImageContainer);
        Cursor = Cursors.Hand;
        MainImage.CaptureMouse();
        e.Handled = true;
    }

    private void OnMouseLeftButtonUp(object sender, MouseButtonEventArgs e)
    {
        _isDragging = false;
        Cursor = Cursors.Arrow;
        MainImage.ReleaseMouseCapture();
    }

    private void OnMouseMove(object sender, MouseEventArgs e)
    {
        if (!_isDragging || ImageSource == null) return;

        var currentPos = e.GetPosition(ImageContainer);
        var delta = currentPos - _lastMousePosition;

        TranslateTransform.X += delta.X;
        TranslateTransform.Y += delta.Y;

        _lastMousePosition = currentPos;
        ConstrainTranslation();
    }

    private void OnMouseDoubleClick(object sender, MouseButtonEventArgs e)
    {
        if (ImageSource == null) return;

        // 检查当前缩放是否为 100%
        var isAtActualSize = Math.Abs(ScaleTransform.ScaleX - 1.0) < 0.001;

        if (isAtActualSize)
        {
            // 如果已经是实际大小，则适应屏幕
            FitToScreen();
        }
        else
        {
            // 否则设置为实际大小 (100%)
            ScaleTransform.ScaleX = 1.0;
            ScaleTransform.ScaleY = 1.0;
            TranslateTransform.X = 0;
            TranslateTransform.Y = 0;
            ShowZoomInfo();
        }
    }

    private void OnManipulationDelta(object sender, ManipulationDeltaEventArgs e)
    {
        if (ImageSource == null) return;

        var delta = e.DeltaManipulation;

        var newScale = ScaleTransform.ScaleX * delta.Scale.X;
        newScale = Math.Clamp(newScale, MinScale, MaxScale);
        ScaleTransform.ScaleX = newScale;
        ScaleTransform.ScaleY = newScale;

        TranslateTransform.X += delta.Translation.X;
        TranslateTransform.Y += delta.Translation.Y;

        ConstrainTranslation();
        ShowZoomInfo();
        e.Handled = true;
    }

    private void ConstrainTranslation()
    {
        if (ImageSource == null) return;

        var containerSize = ImageContainer.RenderSize;
        if (containerSize.Width == 0 || containerSize.Height == 0) return;

        var scaledWidth = ImageSource.PixelWidth * ScaleTransform.ScaleX;
        var scaledHeight = ImageSource.PixelHeight * ScaleTransform.ScaleY;

        if (scaledWidth <= containerSize.Width)
        {
            TranslateTransform.X = 0;
        }
        else
        {
            var maxPanX = (scaledWidth - containerSize.Width) / 2;
            TranslateTransform.X = Math.Clamp(TranslateTransform.X, -maxPanX, maxPanX);
        }

        if (scaledHeight <= containerSize.Height)
        {
            TranslateTransform.Y = 0;
        }
        else
        {
            var maxPanY = (scaledHeight - containerSize.Height) / 2;
            TranslateTransform.Y = Math.Clamp(TranslateTransform.Y, -maxPanY, maxPanY);
        }
    }

    private void ShowZoomInfo()
    {
        var percentage = (int)(ScaleTransform.ScaleX * 100);
        ZoomInfoText.Text = $"{percentage}%";
        ZoomInfoBorder.Visibility = Visibility.Visible;

        _zoomInfoTimer?.Stop();
        _zoomInfoTimer?.Start();
    }

    public void ResetView()
    {
        FitToScreen();
    }

    public void FitToScreen()
    {
        if (ImageSource == null) return;

        var containerSize = ImageContainer.RenderSize;
        if (containerSize.Width == 0 || containerSize.Height == 0)
        {
            _needsFitToScreen = true;
            return;
        }

        var scaleX = containerSize.Width / ImageSource.PixelWidth;
        var scaleY = containerSize.Height / ImageSource.PixelHeight;
        var fitScale = Math.Min(scaleX, scaleY);

        ScaleTransform.ScaleX = fitScale;
        ScaleTransform.ScaleY = fitScale;
        TranslateTransform.X = 0;
        TranslateTransform.Y = 0;
        ShowZoomInfo();
    }

    public void ZoomIn()
    {
        var newScale = ScaleTransform.ScaleX * (1 + ZoomStep);
        newScale = Math.Clamp(newScale, MinScale, MaxScale);
        ScaleTransform.ScaleX = newScale;
        ScaleTransform.ScaleY = newScale;
        ConstrainTranslation();
        ShowZoomInfo();
    }

    public void ZoomOut()
    {
        var newScale = ScaleTransform.ScaleX * (1 - ZoomStep);
        newScale = Math.Clamp(newScale, MinScale, MaxScale);
        ScaleTransform.ScaleX = newScale;
        ScaleTransform.ScaleY = newScale;
        ConstrainTranslation();
        ShowZoomInfo();
    }
}