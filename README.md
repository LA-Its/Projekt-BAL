# MaxTemp

MaxTemp is a desktop application for viewing a temperature-monitoring chart.

The application uses Avalonia and targets Linux, Windows, and macOS.

## Run

Install the .NET 10 SDK, then from the repository root run:

```sh
dotnet run --project MaxTemp.Avalonia/MaxTemp.Avalonia.csproj
```

To build the whole project:

```sh
dotnet build MaxTemp.sln --configuration Release
```

In VS Code, use **Run → Start Debugging** to launch with the debugger, or choose the `build`, `run`, and `watch` tasks from **Terminal → Run Task**.

The main window loads the bundled CSV at startup, plots all timestamped readings, and provides a statistics card for each sensor. Sensor toggles control which lines appear in the graph. Use the **Von** and **Bis** date pickers and click **Anwenden** to show an inclusive date range; **Zurücksetzen** restores the full dataset. The chart rescales its axes to the filtered readings and pads the Y-axis so points at the minimum and maximum are not clipped. Interactive graph resizing is not implemented.

## Reading temperature data

`TemperatureData` loads the bundled `temps.csv` by default, or accepts an explicit CSV path. Readings are grouped by sensor and ordered by timestamp:

```csharp
var data = new TemperatureData();
float firstS1Temperature = data.ReadingsBySensor["S1"][new DateTime(2024, 1, 1, 0, 0, 0)];
```

Timestamps use the CSV format `yyyy-MM-dd HH:mm:ss`; temperatures use invariant decimal parsing, regardless of the machine's locale. Invalid rows and duplicate timestamps for the same sensor are reported with their line number.

Get the minimum and maximum readings, plus each sensor's steepest consecutive rise and decline, with:

```csharp
var statistics = data.GetStatisticsBySensor()["S1"];
TemperatureReading minimum = statistics.Minimum;
TemperatureReading maximum = statistics.Maximum;
TemperatureChange? sharpestRise = statistics.SharpestRise;
TemperatureChange? sharpestDecline = statistics.SharpestDecline;
```

Each extreme includes its timestamp. A change includes its starting and ending readings, total temperature change, and rate in °C per hour. Rates compare consecutive readings and account for elapsed time; a rise is positive and a decline is negative. Rise or decline is `null` if that sensor has no such change. Use `GetStatistics("S1")` to calculate one sensor only.

See [CONTRIBUTING.md](CONTRIBUTING.md) for the team workflow.
