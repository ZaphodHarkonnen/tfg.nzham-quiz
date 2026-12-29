using System.ComponentModel;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Media.Imaging;
using Avalonia.Styling;
using nzart_quiz.ViewModels;

namespace nzart_quiz.Views;

/// <summary>
/// Shows a question's figure using the rendering that matches the window's light
/// or dark theme, and re-picks it when the theme changes. Shared by the quiz and
/// the practice exam so the theme plumbing lives in one place.
/// </summary>
public partial class ThemedFigure : UserControl
{
    private FigurePresenter? _presenter;
    private TopLevel? _topLevel;

    public ThemedFigure()
    {
        InitializeComponent();
        DataContextChanged += OnDataContextChanged;
        AttachedToVisualTree += OnAttachedToVisualTree;
        DetachedFromVisualTree += OnDetachedFromVisualTree;
    }

    private void OnAttachedToVisualTree(object? sender, VisualTreeAttachmentEventArgs e)
    {
        _topLevel = TopLevel.GetTopLevel(this);
        if (_topLevel is not null)
            _topLevel.ActualThemeVariantChanged += OnThemeChanged;
    }

    private void OnDetachedFromVisualTree(object? sender, VisualTreeAttachmentEventArgs e)
    {
        if (_topLevel is not null)
            _topLevel.ActualThemeVariantChanged -= OnThemeChanged;
        _topLevel = null;
    }

    private void OnThemeChanged(object? sender, EventArgs e) => UpdateImage();

    private void OnDataContextChanged(object? sender, EventArgs e)
    {
        if (_presenter is not null)
            _presenter.PropertyChanged -= OnPresenterPropertyChanged;

        _presenter = DataContext as FigurePresenter;

        if (_presenter is not null)
        {
            _presenter.PropertyChanged += OnPresenterPropertyChanged;
            UpdateImage();
        }
    }

    private void OnPresenterPropertyChanged(object? sender, PropertyChangedEventArgs e)
    {
        if (e.PropertyName is nameof(FigurePresenter.LightImageBytes) or nameof(FigurePresenter.DarkImageBytes))
            UpdateImage();
    }

    /// <summary>
    /// Shows the current figure using the rendering that matches the theme in use,
    /// so the diagram reads cleanly on both light and dark backgrounds.
    /// </summary>
    private void UpdateImage()
    {
        var dark = _topLevel?.ActualThemeVariant == ThemeVariant.Dark;
        var bytes = dark ? _presenter?.DarkImageBytes : _presenter?.LightImageBytes;
        if (bytes is null || bytes.Length == 0)
        {
            FigureImage.Source = null;
            return;
        }

        using var memory = new MemoryStream(bytes);
        FigureImage.Source = new Bitmap(memory);
    }
}
