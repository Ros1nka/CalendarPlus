using Avalonia;
using Avalonia.Controls;
using Avalonia.Interactivity;
using Avalonia.Threading;
using CalendarPlus.ViewModels;

namespace CalendarPlus.Views;

public partial class MainWindow : Window
{
    // Отслеживаем последнюю точку срабатывания триггера
    private double _lastTriggerOffsetBottom = -1;
    private double _lastTriggerOffsetTop = double.MaxValue;
    
    // Флаг, чтобы прокрутка к текущему месяцу сработала один раз
    private bool _initialScrollDone = false;

    public MainWindow()
    {
        InitializeComponent();
        MainScrollViewer.ScrollChanged += MainScrollViewer_ScrollChanged;
        
        // После первого рендера прокручиваем к текущему месяцу
        Dispatcher.UIThread.Post(ScrollToCurrentMonth, DispatcherPriority.Render);
    }

    private void ScrollToCurrentMonth()
    {
        if (_initialScrollDone) return;
        
        // Находим контейнер первого месяца и измеряем его высоту
        var itemsControl = MainScrollViewer.Content as ItemsControl;
        var firstMonthContainer = itemsControl?.ContainerFromIndex(0) as Control;
        
        if (firstMonthContainer != null)
        {
            double monthHeight = firstMonthContainer.Bounds.Height;
            // Прокручиваем на 2 месяца вниз (текущий — третий, индекс 4)
            MainScrollViewer.Offset = new Vector(0, monthHeight * 4);
            _initialScrollDone = true;
        }
        else
        {
            // Если контейнер ещё не создан, пробуем позже
            Dispatcher.UIThread.Post(ScrollToCurrentMonth, DispatcherPriority.Render);
        }
    }

    private void MainScrollViewer_ScrollChanged(object? sender, ScrollChangedEventArgs e)
    {
        if (MainScrollViewer == null || DataContext is not MainWindowViewModel vm) return;

        double offset = MainScrollViewer.Offset.Y;
        double extent = MainScrollViewer.Extent.Height;
        double viewport = MainScrollViewer.Viewport.Height;
        
        // Порог = высота видимой области. 
        // Триггер срабатывает, когда пользователь пересекает эту точку.
        double threshold = viewport;

        // === ПОДГРУЗКА ВНИЗ (NextMonth) ===
        // Точка срабатывания: когда до конца контента остаётся меньше viewport
        double triggerPointBottom = extent - threshold;
        
        // Срабатывает только при ПЕРЕСЕЧЕНИИ порога снизу вверх
        // (раньше были выше порога, теперь ниже)
        if (offset + viewport >= triggerPointBottom && _lastTriggerOffsetBottom < triggerPointBottom)
        {
            _lastTriggerOffsetBottom = triggerPointBottom;
            vm.NextMonthCommand.Execute(null);
        }
        // Сбрасываем, если отскроллили далеко вверх (на целый viewport выше порога)
        else if (offset + viewport < triggerPointBottom - viewport)
        {
            _lastTriggerOffsetBottom = -1;
        }

        // === ПОДГРУЗКА ВВЕРХ (PreviousMonth) ===
        double triggerPointTop = threshold;
        
        // Срабатывает только при ПЕРЕСЕЧЕНИИ порога сверху вниз
        if (offset <= triggerPointTop && _lastTriggerOffsetTop > triggerPointTop)
        {
            _lastTriggerOffsetTop = triggerPointTop;
            vm.PreviousMonthCommand.Execute(null);
            
            // Компенсация прыжка: после Insert(0) контент сдвигается вниз.
            // Нужно прибавить к Offset высоту нового месяца, чтобы визуально остаться на месте.
            Dispatcher.UIThread.Post(() =>
            {
                var itemsControl = MainScrollViewer.Content as ItemsControl;
                var newMonthContainer = itemsControl?.ContainerFromIndex(0) as Control;
                if (newMonthContainer != null)
                {
                    double addedHeight = newMonthContainer.Bounds.Height;
                    MainScrollViewer.Offset = new Vector(0, offset + addedHeight);
                }
            }, DispatcherPriority.Render);
        }
        // Сбрасываем, если отскроллили далеко вниз
        else if (offset > triggerPointTop + viewport)
        {
            _lastTriggerOffsetTop = double.MaxValue;
        }
    }
}