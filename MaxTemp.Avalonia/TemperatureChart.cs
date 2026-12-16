using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Media;

namespace MaxTemp.Avalonia;

public sealed class TemperatureChart : Control
{
    private static readonly IReadOnlyDictionary<string, IBrush> SensorBrushes =
        new Dictionary<string, IBrush>
        {
            ["S1"] = Brush.Parse("#2563EB"),
            ["S2"] = Brush.Parse("#16A34A"),
            ["S3"] = Brush.Parse("#D97706"),
            ["S4"] = Brush.Parse("#DC2626"),
            ["SD"] = Brush.Parse("#7C3AED"),
            ["SB"] = Brush.Parse("#0891B2")
        };

    private static readonly IBrush AxisBrush = Brush.Parse("#64748B");
    private static readonly IPen GridPen = new Pen(Brush.Parse("#E2E8F0"), 1);
    private static readonly IPen AxisPen = new Pen(Brush.Parse("#94A3B8"), 1);

    private IReadOnlyDictionary<string, SortedDictionary<DateTime, float>> _readings =
        new Dictionary<string, SortedDictionary<DateTime, float>>();

    private IReadOnlyDictionary<string, SortedDictionary<DateTime, float>> _visibleReadings =
        new Dictionary<string, SortedDictionary<DateTime, float>>();

    private HashSet<string> _visibleSensors = new(StringComparer.Ordinal);
    private DateTime? _startDate;
    private DateTime? _endDate;

    public void SetReadings(
        IReadOnlyDictionary<string, SortedDictionary<DateTime, float>> readings,
        IEnumerable<string> visibleSensors)
    {
        _readings = readings;
        _visibleSensors = new HashSet<string>(visibleSensors, StringComparer.Ordinal);
        UpdateVisibleReadings();
    }

    public void SetVisibleSensors(IEnumerable<string> visibleSensors)
    {
        _visibleSensors = new HashSet<string>(visibleSensors, StringComparer.Ordinal);
        InvalidateVisual();
    }

    public void SetTimeRange(DateTime? startDate, DateTime? endDate)
    {
        var normalizedStart = startDate?.Date;
        var normalizedEnd = endDate?.Date;
        if (normalizedStart > normalizedEnd)
        {
            throw new ArgumentException("The start date must be on or before the end date.");
        }

        _startDate = normalizedStart;
        _endDate = normalizedEnd;
        UpdateVisibleReadings();
    }

    public override void Render(DrawingContext context)
    {
        base.Render(context);

        if (Bounds.Width <= 0 || Bounds.Height <= 0)
        {
            return;
        }

        var displayedReadings = _visibleReadings
            .Where(item => _visibleSensors.Contains(item.Key))
            .ToArray();
        if (displayedReadings.Length == 0)
        {
            DrawText(
                context,
                "Keine Messwerte für die ausgewählten Sensoren im Zeitraum.",
                new Point(12, 12),
                14);
            return;
        }

        var (startTime, endTime, minimum, maximum) = GetDataBounds(displayedReadings);
        if (startTime == endTime)
        {
            endTime = startTime.AddSeconds(1);
        }

        var yAxisBounds = GetYAxisBounds(minimum, maximum);
        minimum = yAxisBounds.Minimum;
        maximum = yAxisBounds.Maximum;
        var step = yAxisBounds.Step;

        var plot = new Rect(64, 12, Math.Max(0, Bounds.Width - 82), Math.Max(0, Bounds.Height - 54));
        if (plot.Width <= 0 || plot.Height <= 0)
        {
            return;
        }

        DrawAxes(context, plot, startTime, endTime, minimum, maximum, step);
        using (context.PushClip(plot))
        {
            foreach (var (sensor, readings) in displayedReadings)
            {
                if (readings.Count == 0)
                {
                    continue;
                }

                DrawSeries(context, plot, sensor, readings, startTime, endTime, minimum, maximum);
            }
        }
    }

    private void UpdateVisibleReadings()
    {
        var filtered = new Dictionary<string, SortedDictionary<DateTime, float>>(_readings.Count);

        foreach (var (sensor, readings) in _readings)
        {
            var selected = new SortedDictionary<DateTime, float>();
            foreach (var (timestamp, temperature) in readings)
            {
                if ((!_startDate.HasValue || timestamp.Date >= _startDate.Value) &&
                    (!_endDate.HasValue || timestamp.Date <= _endDate.Value))
                {
                    selected.Add(timestamp, temperature);
                }
            }

            if (selected.Count > 0)
            {
                filtered.Add(sensor, selected);
            }
        }

        _visibleReadings = filtered;
        InvalidateVisual();
    }

    private (DateTime Start, DateTime End, double Minimum, double Maximum) GetDataBounds(
        IEnumerable<KeyValuePair<string, SortedDictionary<DateTime, float>>> displayedReadings)
    {
        DateTime? start = null;
        DateTime? end = null;
        var minimum = double.PositiveInfinity;
        var maximum = double.NegativeInfinity;

        foreach (var (_, readings) in displayedReadings)
        {
            if (readings.Count == 0)
            {
                continue;
            }

            var first = readings.First();
            var last = readings.Last();
            start = !start.HasValue || first.Key < start.Value ? first.Key : start;
            end = !end.HasValue || last.Key > end.Value ? last.Key : end;

            foreach (var temperature in readings.Values)
            {
                minimum = Math.Min(minimum, temperature);
                maximum = Math.Max(maximum, temperature);
            }
        }

        var axisStart = _startDate ?? start;
        var axisEnd = _endDate.HasValue
            ? GetEndOfDay(_endDate.Value)
            : end;

        return axisStart.HasValue && axisEnd.HasValue
            ? (axisStart.Value, axisEnd.Value, minimum, maximum)
            : (DateTime.MinValue, DateTime.MinValue, 0, 1);
    }

    private static DateTime GetEndOfDay(DateTime date) =>
        date.Date == DateTime.MaxValue.Date
            ? DateTime.MaxValue
            : date.Date.AddDays(1).AddTicks(-1);

    private static double GetAxisStep(double range)
    {
        var target = range / 5;
        var magnitude = Math.Pow(10, Math.Floor(Math.Log10(target)));
        var normalized = target / magnitude;
        var niceStep = normalized <= 1 ? 1 : normalized <= 2 ? 2 : normalized <= 5 ? 5 : 10;
        return niceStep * magnitude;
    }

    private static (double Minimum, double Maximum, double Step) GetYAxisBounds(
        double dataMinimum,
        double dataMaximum)
    {
        var dataRange = dataMaximum - dataMinimum;
        var padding = dataRange > 0
            ? dataRange * 0.05
            : Math.Max(Math.Abs(dataMinimum) * 0.05, 0.5);
        var paddedMinimum = dataMinimum - padding;
        var paddedMaximum = dataMaximum + padding;
        var step = GetAxisStep(paddedMaximum - paddedMinimum);
        var axisMinimum = Math.Floor(paddedMinimum / step) * step;
        var axisMaximum = Math.Ceiling(paddedMaximum / step) * step;

        if (axisMinimum == axisMaximum)
        {
            axisMaximum += step;
        }

        return (axisMinimum, axisMaximum, step);
    }

    private void DrawAxes(
        DrawingContext context,
        Rect plot,
        DateTime startTime,
        DateTime endTime,
        double minimum,
        double maximum,
        double step)
    {
        for (var temperature = minimum; temperature <= maximum + step / 2; temperature += step)
        {
            var y = plot.Bottom - (temperature - minimum) / (maximum - minimum) * plot.Height;
            context.DrawLine(GridPen, new Point(plot.Left, y), new Point(plot.Right, y));
            DrawText(context, temperature.ToString("0.#", CultureInfo.CurrentCulture) + " °C",
                new Point(2, y - 8), 11);
        }

        context.DrawLine(AxisPen, new Point(plot.Left, plot.Top), new Point(plot.Left, plot.Bottom));
        context.DrawLine(AxisPen, new Point(plot.Left, plot.Bottom), new Point(plot.Right, plot.Bottom));

        var span = endTime - startTime;
        var dateLabelFormat = span.TotalDays <= 2
            ? "dd.MM HH:mm"
            : "dd.MM.yyyy";
        for (var i = 0; i <= 4; i++)
        {
            var fraction = i / 4d;
            var x = plot.Left + fraction * plot.Width;
            var time = startTime + TimeSpan.FromTicks((long)(span.Ticks * fraction));
            context.DrawLine(GridPen, new Point(x, plot.Bottom), new Point(x, plot.Bottom + 4));
            var label = new FormattedText(
                time.ToString(dateLabelFormat, CultureInfo.CurrentCulture),
                CultureInfo.CurrentCulture,
                FlowDirection.LeftToRight,
                new Typeface("Inter"),
                11,
                AxisBrush);
            var labelX = i == 0
                ? x
                : i == 4
                    ? x - label.Width
                    : x - label.Width / 2;
            context.DrawText(label, new Point(labelX, plot.Bottom + 8));
        }
    }

    private void DrawSeries(
        DrawingContext context,
        Rect plot,
        string sensor,
        SortedDictionary<DateTime, float> readings,
        DateTime startTime,
        DateTime endTime,
        double minimum,
        double maximum)
    {
        var spanTicks = Math.Max(1, (endTime - startTime).Ticks);
        var geometry = new StreamGeometry();
        using (var path = geometry.Open())
        {
            var firstPoint = true;
            foreach (var (timestamp, temperature) in readings)
            {
                var x = plot.Left + (timestamp - startTime).Ticks / (double)spanTicks * plot.Width;
                var y = plot.Bottom - (temperature - minimum) / (maximum - minimum) * plot.Height;
                var point = new Point(x, y);

                if (firstPoint)
                {
                    path.BeginFigure(point, isFilled: false);
                    firstPoint = false;
                }
                else
                {
                    path.LineTo(point);
                }
            }

            if (!firstPoint)
            {
                path.EndFigure(isClosed: false);
            }
        }

        context.DrawGeometry(null, new Pen(GetSensorBrush(sensor), 2), geometry);
    }

    private void DrawText(DrawingContext context, string text, Point origin, double size)
    {
        var formattedText = new FormattedText(
            text,
            CultureInfo.CurrentCulture,
            FlowDirection.LeftToRight,
            new Typeface("Inter"),
            size,
            AxisBrush);
        context.DrawText(formattedText, origin);
    }

    private static IBrush GetSensorBrush(string sensor) =>
        SensorBrushes.TryGetValue(sensor, out var brush) ? brush : Brushes.SlateGray;
}
