using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.Primitives;
using Avalonia.Input;
using Avalonia.Interactivity;
using Avalonia.Media;

namespace MaxTemp.Avalonia;

public partial class MainWindow : Window
{
    private static readonly IReadOnlyDictionary<string, (IBrush Line, IBrush Background)> SensorColors =
        new Dictionary<string, (IBrush Line, IBrush Background)>
        {
            ["S1"] = (Brush.Parse("#2563EB"), Brush.Parse("#DBEAFE")),
            ["S2"] = (Brush.Parse("#16A34A"), Brush.Parse("#DCFCE7")),
            ["S3"] = (Brush.Parse("#D97706"), Brush.Parse("#FEF3C7")),
            ["S4"] = (Brush.Parse("#DC2626"), Brush.Parse("#FEE2E2")),
            ["SD"] = (Brush.Parse("#7C3AED"), Brush.Parse("#EDE9FE")),
            ["SB"] = (Brush.Parse("#0891B2"), Brush.Parse("#CFFAFE"))
        };

    private readonly TemperatureData _temperatureData;

    public MainWindow()
    {
        InitializeComponent();

        _temperatureData = new TemperatureData();
        var statistics = _temperatureData.GetStatisticsBySensor();
        var firstDate = _temperatureData.ReadingsBySensor.Values.Min(readings => readings.Keys.First()).Date;
        var lastDate = _temperatureData.ReadingsBySensor.Values.Max(readings => readings.Keys.Last()).Date;
        startDatePicker.SelectedDate = new DateTimeOffset(firstDate, TimeSpan.Zero);
        endDatePicker.SelectedDate = new DateTimeOffset(lastDate, TimeSpan.Zero);
        UpdateDateLabels(firstDate, lastDate);
        startDatePicker.SelectedDateChanged += DatePicker_SelectedDateChanged;
        endDatePicker.SelectedDateChanged += DatePicker_SelectedDateChanged;

        foreach (var sensor in _temperatureData.ReadingsBySensor.Keys)
        {
            AddSensorToggle(sensor);
            statisticsPanels.Children.Add(CreateStatisticsPanel(statistics[sensor]));
        }

        temperatureChart.SetReadings(_temperatureData.ReadingsBySensor, GetVisibleSensors());
        timeFilterStatus.Text = $"Angezeigter Zeitraum: {firstDate:dd.MM.yyyy} – {lastDate:dd.MM.yyyy} (einschließlich)";
    }

    private void AddSensorToggle(string sensor)
    {
        var color = GetSensorColors(sensor);
        var toggle = new ToggleButton
        {
            Content = sensor,
            Tag = sensor,
            IsChecked = sensor is "S1" or "S2",
            Margin = new Thickness(0, 0, 8, 8),
            Padding = new Thickness(14, 8),
            Background = color.Background,
            BorderBrush = color.Line,
            Foreground = Brush.Parse("#1E293B"),
            FontWeight = FontWeight.SemiBold,
            Cursor = new Cursor(StandardCursorType.Hand)
        };

        toggle.IsCheckedChanged += SensorToggle_IsCheckedChanged;
        sensorToggles.Children.Add(toggle);
    }

    private void SensorToggle_IsCheckedChanged(object? sender, RoutedEventArgs e)
    {
        temperatureChart.SetVisibleSensors(GetVisibleSensors());
    }

    private void ApplyTimeFilter_Click(object? sender, RoutedEventArgs e) =>
        ApplySelectedTimeFilter();

    private void DatePicker_SelectedDateChanged(object? sender, DatePickerSelectedValueChangedEventArgs e) =>
        ApplySelectedTimeFilter();

    private void ApplySelectedTimeFilter()
    {
        if (startDatePicker.SelectedDate is not { } selectedStart ||
            endDatePicker.SelectedDate is not { } selectedEnd)
        {
            timeFilterStatus.Text = "Bitte Start- und Enddatum auswählen.";
            return;
        }

        var startDate = selectedStart.Date;
        var endDate = selectedEnd.Date;
        if (startDate > endDate)
        {
            timeFilterStatus.Text = "Das Startdatum muss vor oder am Enddatum liegen.";
            return;
        }

        temperatureChart.SetTimeRange(startDate, endDate);
        UpdateDateLabels(startDate, endDate);
        timeFilterStatus.Text = $"Angezeigter Zeitraum: {startDate:dd.MM.yyyy} – {endDate:dd.MM.yyyy} (einschließlich)";
    }

    private void ResetTimeFilter_Click(object? sender, RoutedEventArgs e)
    {
        var firstDate = _temperatureData.ReadingsBySensor.Values.Min(readings => readings.Keys.First()).Date;
        var lastDate = _temperatureData.ReadingsBySensor.Values.Max(readings => readings.Keys.Last()).Date;
        startDatePicker.SelectedDate = new DateTimeOffset(firstDate, TimeSpan.Zero);
        endDatePicker.SelectedDate = new DateTimeOffset(lastDate, TimeSpan.Zero);
        temperatureChart.SetTimeRange(null, null);
        UpdateDateLabels(firstDate, lastDate);
        timeFilterStatus.Text = $"Angezeigter Zeitraum: {firstDate:dd.MM.yyyy} – {lastDate:dd.MM.yyyy} (einschließlich)";
    }

    private void UpdateDateLabels(DateTime startDate, DateTime endDate)
    {
        startDateText.Text = startDate.ToString("dd.MM.yyyy", CultureInfo.CurrentCulture);
        endDateText.Text = endDate.ToString("dd.MM.yyyy", CultureInfo.CurrentCulture);
    }

    private IEnumerable<string> GetVisibleSensors()
    {
        foreach (var child in sensorToggles.Children)
        {
            if (child is ToggleButton { IsChecked: true, Tag: string sensor })
            {
                yield return sensor;
            }
        }
    }

    private static Control CreateStatisticsPanel(TemperatureStatistics statistics)
    {
        var colors = GetSensorColors(statistics.Sensor);
        var content = new StackPanel { Spacing = 9 };
        content.Children.Add(new TextBlock
        {
            Text = statistics.Sensor,
            FontSize = 18,
            FontWeight = FontWeight.Bold,
            Foreground = colors.Line
        });

        content.Children.Add(CreateReadingSummary("Maximum", statistics.Maximum));
        content.Children.Add(CreateReadingSummary("Minimum", statistics.Minimum));
        content.Children.Add(CreateChangeSummary("Sharpest rise", statistics.SharpestRise));
        content.Children.Add(CreateChangeSummary("Sharpest decline", statistics.SharpestDecline));

        return new Border
        {
            Width = 310,
            Margin = new Thickness(0, 0, 12, 12),
            Padding = new Thickness(16),
            Background = Brushes.White,
            BorderBrush = colors.Line,
            BorderThickness = new Thickness(1, 1, 1, 3),
            CornerRadius = new CornerRadius(8),
            Child = content
        };
    }

    private static Control CreateReadingSummary(string title, TemperatureReading reading)
    {
        var block = new StackPanel { Spacing = 2 };
        block.Children.Add(new TextBlock
        {
            Text = $"{title}: {FormatTemperature(reading.TemperatureCelsius)} °C",
            FontWeight = FontWeight.SemiBold,
            Foreground = Brush.Parse("#1E293B")
        });
        block.Children.Add(new TextBlock
        {
            Text = reading.Timestamp.ToString("dd.MM.yyyy HH:mm", CultureInfo.CurrentCulture),
            FontSize = 12,
            Foreground = Brush.Parse("#64748B")
        });
        return block;
    }

    private static Control CreateChangeSummary(string title, TemperatureChange? change)
    {
        var block = new StackPanel { Spacing = 2 };
        block.Children.Add(new TextBlock
        {
            Text = change is null
                ? $"{title}: no change"
                : $"{title}: {FormatSigned(change.ChangeCelsius)} °C ({FormatSigned(change.RateCelsiusPerHour)} °C/h)",
            FontWeight = FontWeight.SemiBold,
            Foreground = Brush.Parse("#1E293B"),
            TextWrapping = TextWrapping.Wrap
        });

        if (change is not null)
        {
            block.Children.Add(new TextBlock
            {
                Text = $"{change.From.Timestamp:dd.MM.yyyy HH:mm} → {change.To.Timestamp:dd.MM.yyyy HH:mm}",
                FontSize = 12,
                Foreground = Brush.Parse("#64748B")
            });
        }

        return block;
    }

    private static string FormatTemperature(float value) =>
        value.ToString("0.0", CultureInfo.CurrentCulture);

    private static string FormatSigned(double value) =>
        value.ToString("+0.00;-0.00;0.00", CultureInfo.CurrentCulture);

    private static (IBrush Line, IBrush Background) GetSensorColors(string sensor) =>
        SensorColors.TryGetValue(sensor, out var colors)
            ? colors
            : (Brushes.SlateGray, Brush.Parse("#E2E8F0"));
}
