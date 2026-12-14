using System;
using System.Threading.Tasks;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Input;
using Avalonia.Interactivity;
using Avalonia.Threading;
using CalendarPlus.ViewModels;

namespace CalendarPlus.Views;

public partial class MainWindow : Window
{
    private bool _isScrolling;   // идёт анимация колеса
    private bool _isLoading;     // идёт предзагрузка
    private double _lastOffsetY; // для определения направления
    private const double Threshold = 350; // зона предзагрузки

    public MainWindow()
    {
        InitializeComponent();

        MainScrollViewer.AddHandler(
            InputElement.PointerWheelChangedEvent,
            OnMouseWheel,
            RoutingStrategies.Tunnel);

        MainScrollViewer.AddHandler(
            ScrollViewer.ScrollChangedEvent,
            OnScrollChanged);
    }

    private double MonthHeight()
    {
        var count = (DataContext as MainWindowViewModel)?.Months.Count ?? 1;
        var h = MainScrollViewer.Extent.Height;
        return h > 0 ? h / Math.Max(1, count) : 250;
    }

    private async void OnMouseWheel(object? sender, PointerWheelEventArgs e)
    {
        e.Handled = true;
        if (_isScrolling || _isLoading) return;
        _isScrolling = true;

        try
        {
            if (DataContext is not MainWindowViewModel vm) return;
            var sv = MainScrollViewer;
            var cur = sv.Offset.Y;
            var h = MonthHeight();

            if (e.Delta.Y > 0)
            {
                vm.PreviousMonthCommand.Execute(null);
                sv.Offset = new Vector(sv.Offset.X, cur + h);
                await SmoothScrollToAsync(sv, cur, 400);
            }
            else if (e.Delta.Y < 0)
            {
                vm.NextMonthCommand.Execute(null);
                await SmoothScrollToAsync(sv, cur + h, 400);
            }

            _lastOffsetY = sv.Offset.Y;
        }
        finally { _isScrolling = false; }
    }

    private async Task SmoothScrollToAsync(ScrollViewer sv, double targetY, int durationMs)
    {
        var start = sv.Offset.Y;
        var startTime = DateTime.Now;

        while (true)
        {
            var elapsed = (DateTime.Now - startTime).TotalMilliseconds;
            var progress = Math.Min(elapsed / durationMs, 1.0);
            var eased = progress < 0.5
                ? 4 * progress * progress * progress
                : 1 - Math.Pow(-2 * progress + 2, 3) / 2;
            var currentY = start + (targetY - start) * eased;
            sv.Offset = new Vector(sv.Offset.X, currentY);
            if (progress >= 1.0) break;
            await Task.Delay(16);
        }
    }

    private void OnScrollChanged(object? sender, ScrollChangedEventArgs e)
    {
        var sv = MainScrollViewer;
        var cur = sv.Offset.Y;

        var goingDown = cur > _lastOffsetY + 1;
        var goingUp = cur < _lastOffsetY - 1;
        _lastOffsetY = cur;

        if (_isScrolling || _isLoading) return;
        if (DataContext is not MainWindowViewModel vm) return;

        var h = MonthHeight();

        if (goingDown && sv.Extent.Height - cur - sv.Viewport.Height < Threshold)
        {
            _isLoading = true;
            vm.NextMonthCommand.Execute(null);
            _isLoading = false;
        }
        else if (goingUp && cur < Threshold)
        {
            _isLoading = true;
            vm.PreviousMonthCommand.Execute(null);
            sv.Offset = new Vector(sv.Offset.X, cur + h);
            _lastOffsetY = sv.Offset.Y;
            _isLoading = false;
        }
    }
}