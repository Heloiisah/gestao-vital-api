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
        var data = _ml.Data.LoadFromEnumerable(weeklyUnits.Select(value => new Observation { Units = Math.Max(0, value) }));
        var horizon = (int)Math.Ceiling(horizonDays / 7d);
        var pipeline = _ml.Forecasting.ForecastBySsa(nameof(ForecastOutput.Forecast), nameof(Observation.Units), windowSize: 8, seriesLength: 52, trainSize: weeklyUnits.Count, horizon: horizon, confidenceLevel: 0.90f, confidenceLowerBoundColumn: nameof(ForecastOutput.Lower), confidenceUpperBoundColumn: nameof(ForecastOutput.Upper));
        var engine = pipeline.Fit(data).CreateTimeSeriesEngine<Observation, ForecastOutput>(_ml);
        var result = engine.Predict();
        var total = result.Forecast.Take(horizon).Sum();
        var lower = result.Lower.Take(horizon).Sum(); var upper = result.Upper.Take(horizon).Sum();
        var confidence = upper > lower ? Math.Clamp(1 - (upper - lower) / Math.Max(total, 1), 0, 1) : 0;
        return new ForecastResult(Math.Max(0, total), confidence, "ML.NET SSA", result.Forecast.Take(horizon).Select(value => (double)Math.Max(0, value)).ToArray());
    }
    public double? EvaluateMae(IReadOnlyList<float> series, int holdoutWeeks = 8)
    {
        if (holdoutWeeks < 1 || series.Count < holdoutWeeks + 26) return null;
        var training = series.Take(series.Count - holdoutWeeks).ToArray();
        var prediction = Forecast(training, holdoutWeeks * 7)?.WeeklyForecast;
        if (prediction is null || prediction.Count < holdoutWeeks) return null;
        return prediction.Zip(series.Skip(series.Count - holdoutWeeks), (forecast, actual) => Math.Abs(forecast - actual)).Average();
    }
    private sealed class Observation { public float Units { get; set; } }
    private sealed class ForecastOutput { [VectorType] public float[] Forecast { get; set; }=[]; [VectorType] public float[] Lower { get; set; }=[]; [VectorType] public float[] Upper { get; set; }=[]; }
}
public sealed record ForecastResult(double Units, double Confidence, string Method, IReadOnlyList<double> WeeklyForecast);
