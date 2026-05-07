# 图片查看器

高性能 WPF 图片查看器，支持流畅的缩放、平移和导航。

## 功能特性

- 🖼️ **流畅缩放** - 鼠标滚轮缩放，支持从 10% 到 2000%
- 🖱️ **拖拽平移** - 按住鼠标左键拖拽移动图片
- 📑 **缩略图栏** - 底部缩略图导航，预加载所有缩略图
- ⌨️ **快捷键支持** - 丰富的键盘快捷键
- 🎨 **深色主题** - 美观的深色界面设计
- ⚡ **高性能** - GPU 加速渲染，后台异步加载

## 快捷键

| 快捷键 | 功能 |
|--------|------|
| Ctrl+O | 打开文件夹 |
| ← / → | 上一张 / 下一张 |
| Home / End | 第一张 / 最后一张 |
| Ctrl+R | 重置视图 |
| F | 适应屏幕 |
| + / - | 放大 / 缩小 |
| 滚轮 | 缩放 |
| 双击 | 重置视图 |

## 支持的格式

- JPG / JPEG
- PNG
- BMP
- GIF
- TIFF
- WebP

## 运行方式

```bash
cd ImageViewer
dotnet run
```

或编译后运行：

```bash
dotnet build
./bin/Debug/net8.0-windows/ImageViewer.exe
```

## 项目结构

```
ImageViewer/
├── Controls/           # 自定义控件
│   ├── ZoomableImageControl.xaml   # 可缩放图片控件
│   └── ThumbnailStrip.xaml         # 缩略图栏
├── Services/           # 服务层
│   ├── ImageLoaderService.cs       # 图片加载服务
│   └── ThumbnailCache.cs           # 缩略图缓存
├── Models/             # 数据模型
│   └── ImageItem.cs               # 图片项模型
├── Converters/         # 值转换器
│   └── BoolToVisibilityConverter.cs
├── MainWindow.xaml     # 主窗口
└── App.xaml            # 应用入口
```

## 性能优化

- 使用 `RenderTransform` 实现 GPU 加速的缩放平移
- 缩略图并行预加载，使用内存缓存
- 异步加载大图，避免 UI 阻塞
- 使用 `VirtualizingStackPanel` 虚拟化缩略图列表
- `BitmapCacheOption.OnLoad` 避免文件锁定