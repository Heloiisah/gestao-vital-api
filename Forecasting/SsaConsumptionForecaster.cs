using Microsoft.ML;
using Microsoft.ML.Transforms.TimeSeries;
using Microsoft.ML.Data;

namespace GestaoVital.Forecasting;

public sealed class SsaConsumptionForecaster
{
    private readonly MLContext _ml = new(seed: 71);
    public ForecastResult? Forecast(IReadOnlyList<float> weeklyUnits, int horizonDays)
    {
        if (weeklyUnits.Count < 26) return null;
        var series = weeklyUnits.Select(value => float.IsFinite(value) ? Math.Max(0, value) : 0).ToArray();
        var data = _ml.Data.LoadFromEnumerable(series.Select(value => new Observation { Units = value }));
        var horizon = (int)Math.Ceiling(horizonDays / 7d);
        var windowSize = Math.Min(8, series.Length / 3);
        var seriesLength = Math.Min(52, series.Length);
        var pipeline = _ml.Forecasting.ForecastBySsa(nameof(ForecastOutput.Forecast), nameof(Observation.Units), windowSize: windowSize, seriesLength: seriesLength, trainSize: series.Length, horizon: horizon, confidenceLevel: 0.90f, confidenceLowerBoundColumn: nameof(ForecastOutput.Lower), confidenceUpperBoundColumn: nameof(ForecastOutput.Upper));
        var engine = pipeline.Fit(data).CreateTimeSeriesEngine<Observation, ForecastOutput>(_ml);
        var result = engine.Predict();
        var sorted = series.Order().ToArray();
        var percentile95 = sorted[Math.Clamp((int)Math.Ceiling(sorted.Length * 0.95) - 1, 0, sorted.Length - 1)];
        var maximumWeeklyUnits = Math.Max(1d, Math.Max(percentile95 * 2d, series.Average() * 4d));
        var rawForecast = result.Forecast.Take(horizon).Select(value => (double)value).ToArray();
        if (rawForecast.Length != horizon) return null;
        var adjusted = rawForecast.Any(value => !double.IsFinite(value) || value < 0 || value > maximumWeeklyUnits);
        var weeklyForecast = rawForecast
            .Select(value => double.IsFinite(value) ? Math.Clamp(value, 0, maximumWeeklyUnits) : maximumWeeklyUnits)
            .ToArray();
        var total = weeklyForecast.Sum();
        var lower = SumBound(result.Lower, horizon, maximumWeeklyUnits);
        var upper = SumBound(result.Upper, horizon, maximumWeeklyUnits);
        var confidence = adjusted ? 0 : upper > lower ? Math.Clamp(1 - (upper - lower) / Math.Max(total, 1), 0, 1) : 0;
        return new ForecastResult(total, confidence, adjusted ? "ML.NET SSA com limite histórico" : "ML.NET SSA", weeklyForecast);
    }
    public double? EvaluateMae(IReadOnlyList<float> series, int holdoutWeeks = 8)
    {
        if (holdoutWeeks < 1 || series.Count < holdoutWeeks + 26) return null;
        var training = series.Take(series.Count - holdoutWeeks).ToArray();
        var prediction = Forecast(training, holdoutWeeks * 7)?.WeeklyForecast;
        if (prediction is null || prediction.Count < holdoutWeeks) return null;
        return prediction.Zip(series.Skip(series.Count - holdoutWeeks), (forecast, actual) => Math.Abs(forecast - actual)).Average();
    }
    private static double SumBound(IReadOnlyList<float> values, int horizon, double maximumWeeklyUnits) =>
        values.Take(horizon).Sum(value => float.IsFinite(value) ? Math.Clamp(value, 0, maximumWeeklyUnits) : maximumWeeklyUnits);

    private sealed class Observation { public float Units { get; set; } }
    private sealed class ForecastOutput { [VectorType] public float[] Forecast { get; set; }=[]; [VectorType] public float[] Lower { get; set; }=[]; [VectorType] public float[] Upper { get; set; }=[]; }
}
public sealed record ForecastResult(double Units, double Confidence, string Method, IReadOnlyList<double> WeeklyForecast);
