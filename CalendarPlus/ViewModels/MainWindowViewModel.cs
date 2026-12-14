using System;
using System.Collections.ObjectModel;
using System.Linq;
using System.Threading.Tasks;
using Avalonia;
using Avalonia.Controls;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using CalendarPlus.Models;

namespace CalendarPlus.ViewModels;

public partial class MainWindowViewModel : ViewModelBase
{
    [ObservableProperty] private ObservableCollection<MonthData> _months = [];
    [ObservableProperty] private DateCell? _selectedDateCell;
    [ObservableProperty] private DateTime _currentDate = DateTime.Now;
    [ObservableProperty] private bool _isPanelVisible;

    public string CloseBtnText  { get; } = "ЗАКРЫТЬ";
    public string NewBtnText  { get; } = "НОВЫЙ";

    public MainWindowViewModel()
    {
        LoadInitialMonths();
    }

    private void LoadInitialMonths()
    {
        Months.Clear();
        
        DateTime startDate = CurrentDate.AddMonths(-3);

        for (int i = 0; i < 7; i++)
        {
            DateTime targetDate = startDate.AddMonths(i);
            
            Months.Add(MonthData.Create(targetDate.Year, targetDate.Month));
            Months.Last().Opacity = 1.0;
        }
    }

    [RelayCommand]
    private void PreviousMonth()
    {
        // Берем самый первый месяц и отнимаем 1 месяц
        var newMonthDate = Months.First().Date.AddMonths(-1);
        
        Months.Insert(0, MonthData.Create(newMonthDate.Year, newMonthDate.Month));
        
        // Оптимизация: Удаляем последний месяц, чтобы коллекция не росла бесконечно (держим 3 месяца)
        if (Months.Count > 12)
        {
            Months.RemoveAt(Months.Count - 1);
        }
    }

    [RelayCommand]
    private async void NextMonth()
    {
        // Берем последний месяц и прибавляем 1 месяц.
        var newMonthDate = Months.Last().Date.AddMonths(1);
        var newMonth = MonthData.Create(newMonthDate.Year, newMonthDate.Month);
        
        // Добавляем полностью прозрачным
        Months.Add(newMonth);
        
        // Даем UI время отрисовать элемент, затем плавно показываем за 1 сек
        await Task.Delay(50);
        // newMonth.Opacity = 1.0;
        // newMonth.Margin = 0.0;
        
        // Оптимизация: Удаляем первый месяц, чтобы коллекция не росла бесконечно
        if (Months.Count > 24)
        {
            Months.RemoveAt(0);
        }
    }

    [RelayCommand]
    private void SelectDay(DateCell clickedCell)
    {
        // Если ячейка уже выбрана, ничего не делаем
        if (SelectedDateCell == clickedCell) return;

        // Снимаем выделение только с предыдущей выбранной ячейки (O(1) вместо O(N))
        if (SelectedDateCell != null)
        {
            SelectedDateCell.IsSelected = false;
        }

        // Выделяем новую и сохраняем для отображения в панели деталей
        clickedCell.IsSelected = true;
        SelectedDateCell = clickedCell;
        IsPanelVisible = true;
    }

    [RelayCommand]
    private void ClosePanel()
    {
        IsPanelVisible = false;
    }

    public string? SelectedDateText => SelectedDateCell != null
        ? $"Выбрано: {SelectedDateCell.Day} {SelectedDateCell.Date:MMMM yyyy}"
        : "Диапазон не выбран";
    
    [RelayCommand]
    private void NewEventPanel()
    {
        
    }
}