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
    private bool _isScrolling;   // защита от повторных срабатываний колеса во время анимации
    private bool _isLoading;     // защита от конфликта между колесом и предзагрузкой
    private double _lastOffsetY; // запоминаем предыдущую позицию, чтобы понять, куда движется пользователь
    private const double Threshold = 350; // зона предзагрузки

    public MainWindow()
    {
        InitializeComponent();
        
        // Перехват колеса ДО ScrollViewer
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

    private async Task OnMouseWheel(object? sender, PointerWheelEventArgs e)
    {
        e.Handled = true;        // сразу, до await!
        if (_isScrolling || _isLoading) return;
        _isScrolling = true;

        try
        {
            if (DataContext is not MainWindowViewModel vm) return;
            var sv = MainScrollViewer;
            var cur = sv.Offset.Y;     // текущая позиция скролла
            var h = MonthHeight();     // высота одного месяца
            var halfMonth = MonthHeight() / 2; // прокрутка по 2 недели

            // if (e.Delta.Y > 0)
            // {
            //     // Insert(0) сдвигает контент вниз на h → без компенсации был бы прыжок.
            //     vm.PreviousMonthCommand.Execute(null);
            //     sv.Offset = new Vector(sv.Offset.X, cur + h);  // компенсация прыжка
            //     await SmoothScrollToAsync(sv, cur, 400); // плавный скролл к cur
            // }
            // else if (e.Delta.Y < 0)
            // {
            //     vm.NextMonthCommand.Execute(null);  // Add в конец — контент не сдвигается
            //     await SmoothScrollToAsync(sv, cur + h, 400); // плавно к следующему
            // }
            
            // Запоминаем высоту до изменения коллекции
            var extentBefore = sv.Extent.Height;
            


            if (e.Delta.Y > 0)
            {
                vm.PreviousMonthCommand.Execute(null);
                
            }
            else if (e.Delta.Y < 0)
            {
                vm.NextMonthCommand.Execute(null);
                
            }

            // Ждём пересчёт макета (один кадр)
            await Dispatcher.UIThread.InvokeAsync(() => { }, DispatcherPriority.Render);

            // Вычисляем реальный сдвиг контента
            var extentAfter = sv.Extent.Height;
            var shift = extentAfter - extentBefore; // сдвиг контента

            // Компенсируем сдвиг — визуально всё остаётся на месте
            var compensated = cur + shift;
            sv.Offset = new Vector(sv.Offset.X, compensated);

            // Анимируем на половину месяца от компенсированной позиции
            var target = e.Delta.Y > 0 ? compensated - halfMonth : compensated + halfMonth;
            await SmoothScrollToAsync(sv, target, 400);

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
            
            // EaseInOutCubic — плавное ускорение в начале и замедление в конце
            var eased = progress < 0.5
                ? 4 * progress * progress * progress
                : 1 - Math.Pow(-2 * progress + 2, 3) / 2;
            
            // Интерполяция между start и targetY
            var currentY = start + (targetY - start) * eased;
            sv.Offset = new Vector(sv.Offset.X, currentY);
            
            if (progress >= 1.0) break;
            await Task.Delay(16); // ~60 FPS
        }
    }

    // предзагрузка месяцев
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

        // Вниз: доскроллили почти до конца
        if (goingDown && sv.Extent.Height - cur - sv.Viewport.Height < Threshold)
        {
            _isLoading = true;
            vm.NextMonthCommand.Execute(null); // Add — прыжка нет
            _isLoading = false;
        }
        // Вверх: доскроллили почти до начала
        else if (goingUp && cur < Threshold)
        {
            _isLoading = true;
            vm.PreviousMonthCommand.Execute(null);
            sv.Offset = new Vector(sv.Offset.X, cur + h); // синхронная компенсация прыжка
            _lastOffsetY = sv.Offset.Y;
            _isLoading = false;
        }
    }
}