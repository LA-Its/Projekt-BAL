using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;

namespace MaxTemp.Avalonia;

public sealed class TemperatureData
{
    private const string TimestampFormat = "yyyy-MM-dd HH:mm:ss";

    public TemperatureData()
        : this(Path.Combine(AppContext.BaseDirectory, "temps.csv"))
    {
    }

    public TemperatureData(string csvPath)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(csvPath);

        var readingsBySensor = new Dictionary<string, SortedDictionary<DateTime, float>>();
        var lineNumber = 0;

        foreach (var line in File.ReadLines(csvPath))
        {
            lineNumber++;
            if (string.IsNullOrWhiteSpace(line))
            {
                continue;
            }

            var columns = line.Split(',');
            if (columns.Length != 3)
            {
                throw InvalidRow(lineNumber, "Expected exactly three comma-separated columns.");
            }

            var sensor = columns[0].Trim();
            if (sensor.Length == 0)
            {
                throw InvalidRow(lineNumber, "Sensor name cannot be empty.");
            }

            if (!DateTime.TryParseExact(
                    columns[1].Trim(),
                    TimestampFormat,
                    CultureInfo.InvariantCulture,
                    DateTimeStyles.None,
                    out var timestamp))
            {
                throw InvalidRow(lineNumber, $"Invalid timestamp '{columns[1]}'. Expected {TimestampFormat}.");
            }

            if (!float.TryParse(
                    columns[2].Trim(),
                    NumberStyles.Float,
                    CultureInfo.InvariantCulture,
                    out var temperature) ||
                !float.IsFinite(temperature))
            {
                throw InvalidRow(lineNumber, $"Invalid temperature '{columns[2]}'.");
            }

            if (!readingsBySensor.TryGetValue(sensor, out var readings))
            {
                readings = new SortedDictionary<DateTime, float>();
                readingsBySensor.Add(sensor, readings);
            }

            if (!readings.TryAdd(timestamp, temperature))
            {
                throw InvalidRow(lineNumber, $"Sensor '{sensor}' has a duplicate timestamp '{columns[1]}'.");
            }
        }

        ReadingsBySensor = readingsBySensor;
    }

    public Dictionary<string, SortedDictionary<DateTime, float>> ReadingsBySensor { get; }

    public Dictionary<string, TemperatureStatistics> GetStatisticsBySensor()
    {
        var statistics = new Dictionary<string, TemperatureStatistics>(ReadingsBySensor.Count);
        foreach (var (sensor, readings) in ReadingsBySensor)
        {
            statistics.Add(sensor, CalculateStatistics(sensor, readings));
        }

        return statistics;
    }

    public TemperatureStatistics GetStatistics(string sensor)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(sensor);

        if (!ReadingsBySensor.TryGetValue(sensor, out var readings))
        {
            throw new KeyNotFoundException($"Sensor '{sensor}' was not found.");
        }

        return CalculateStatistics(sensor, readings);
    }

    private static TemperatureStatistics CalculateStatistics(
        string sensor,
        SortedDictionary<DateTime, float> readings)
    {
        using var iterator = readings.GetEnumerator();
        if (!iterator.MoveNext())
        {
            throw new InvalidDataException($"Sensor '{sensor}' has no temperature readings.");
        }

        var minimum = new TemperatureReading(iterator.Current.Key, iterator.Current.Value);
        var maximum = minimum;
        var previous = minimum;
        TemperatureChange? sharpestRise = null;
        TemperatureChange? sharpestDecline = null;

        while (iterator.MoveNext())
        {
            var current = new TemperatureReading(iterator.Current.Key, iterator.Current.Value);

            if (current.TemperatureCelsius < minimum.TemperatureCelsius)
            {
                minimum = current;
            }

            if (current.TemperatureCelsius > maximum.TemperatureCelsius)
            {
                maximum = current;
            }

            var change = current.TemperatureCelsius - previous.TemperatureCelsius;
            if (change != 0)
            {
                var rate = change / (current.Timestamp - previous.Timestamp).TotalHours;
                var temperatureChange = new TemperatureChange(previous, current, change, rate);

                if (rate > 0 &&
                    (sharpestRise is null || rate > sharpestRise.RateCelsiusPerHour))
                {
                    sharpestRise = temperatureChange;
                }

                if (rate < 0 &&
                    (sharpestDecline is null || rate < sharpestDecline.RateCelsiusPerHour))
                {
                    sharpestDecline = temperatureChange;
                }
            }

            previous = current;
        }

        return new TemperatureStatistics(sensor, minimum, maximum, sharpestRise, sharpestDecline);
    }

    private static InvalidDataException InvalidRow(int lineNumber, string message) =>
        new($"Invalid temperature CSV at line {lineNumber}: {message}");
}

public readonly record struct TemperatureReading(DateTime Timestamp, float TemperatureCelsius);

public sealed record TemperatureChange(
    TemperatureReading From,
    TemperatureReading To,
    float ChangeCelsius,
    double RateCelsiusPerHour);

public sealed record TemperatureStatistics(
    string Sensor,
    TemperatureReading Minimum,
    TemperatureReading Maximum,
    TemperatureChange? SharpestRise,
    TemperatureChange? SharpestDecline);
