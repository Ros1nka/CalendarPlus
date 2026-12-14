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
    public MainWindow()
    {
        InitializeComponent();
        
        // Перехватываем событие ДО того, как ScrollViewer его обработает
        MainScrollViewer.AddHandler(
            InputElement.PointerWheelChangedEvent, 
            OnMouseWheel, 
            RoutingStrategies.Tunnel);
        
        Loaded += MainWindow_Loaded;
    }

    private async void MainWindow_Loaded(object? sender, RoutedEventArgs e)
    {
        // Скроллим вниз на 2 месяца (~600px)
        await Dispatcher.UIThread.InvokeAsync(async () =>
        {
            await Task.Delay(100); // Ждём отрисовку
            var targetOffset = 600;
            var start = MainScrollViewer.Offset.Y;
            var startTime = DateTime.Now;
            var duration = 400;

            while (true)
            {
                var elapsed = (DateTime.Now - startTime).TotalMilliseconds;
                var progress = Math.Min(elapsed / duration, 1.0);
                var eased = progress < 0.5
                    ? 4 * progress * progress * progress
                    : 1 - Math.Pow(-2 * progress + 2, 3) / 2;
                var currentOffset = start + (targetOffset - start) * eased;
                MainScrollViewer.Offset = new Vector(MainScrollViewer.Offset.X, currentOffset);
                if (progress >= 1.0) break;
                await Task.Delay(16);
            }
        });
    }

    private bool _isScrolling = false;

    private async void OnMouseWheel(object? sender, PointerWheelEventArgs e)
    {
        // 1. СРАЗУ помечаем событие как обработанное, чтобы ScrollViewer не скроллил сам
        e.Handled = true;

        // 2. Защита от частых срабатываний (пока анимация не закончилась)
        if (_isScrolling) return;
        _isScrolling = true;
        
        var scrollViewer = MainScrollViewer;
        var startOffset = scrollViewer.Offset.Y; // Фиксируем ДО изменения

        if (DataContext is MainWindowViewModel vm)
        {
            if (e.Delta.Y > 0)
            {
                vm.PreviousMonthCommand.Execute(null);
            }
            else if (e.Delta.Y < 0)
            {
                vm.NextMonthCommand.Execute(null);
            }
        }
        
        // Ждём пересчёт макета после изменения коллекции
        await Dispatcher.UIThread.InvokeAsync(() => { }, DispatcherPriority.Render);

        // Принудительно возвращаем offset на исходную позицию (если ScrollViewer прыгнул)
        scrollViewer.Offset = new Vector(scrollViewer.Offset.X, startOffset);

        // Вычисляем целевой offset
        // Delta.Y > 0 (колёсико вверх) → PreviousMonth → скроллим вверх (уменьшаем offset)
        // Delta.Y < 0 (колёсико вниз) → NextMonth → скроллим вниз (увеличиваем offset)
        var targetOffset = e.Delta.Y > 0 ? startOffset - 300 : startOffset + 300;
        
        // Анимируем
        await SmoothScrollToAsync(scrollViewer, targetOffset, 500);
        
        _isScrolling = false;
    }

    private async Task SmoothScrollToAsync(ScrollViewer scrollViewer, double targetOffset, int durationMs)
    {
        var start = scrollViewer.Offset.Y;
        var startTime = DateTime.Now;

        // Анимация прямо в UI потоке без Task.Run
        while (true)
        {
            var elapsed = (DateTime.Now - startTime).TotalMilliseconds;
            var progress = Math.Min(elapsed / durationMs, 1.0);
            var eased = progress < 0.5
                ? 4 * progress * progress * progress
                : 1 - Math.Pow(-2 * progress + 2, 3) / 2;
            var currentOffset = start + (targetOffset - start) * eased;
            scrollViewer.Offset = new Vector(scrollViewer.Offset.X, currentOffset);
            if (progress >= 1.0) break;
            await Task.Delay(16);
        }
    }
}