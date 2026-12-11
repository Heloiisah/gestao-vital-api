using GestaoVital.Abstractions;
using GestaoVital.Entities;
using GestaoVital.Models;
using GestaoVital.Persistence;
using Microsoft.EntityFrameworkCore;
using Microsoft.ML;
using Microsoft.ML.Data;
using Microsoft.ML.Transforms.TimeSeries;

namespace GestaoVital.Forecasting;

public sealed class InventoryAnalyticsService(
    HospitalDbContext db,
    SsaConsumptionForecaster forecaster) : IInventoryAnalyticsService
{
    private const int ForecastHorizonDays = 365;
    private const int MinimumWeeksForForecast = 26;
    private readonly MLContext _ml = new(seed: 71);

    public async Task<InventoryAnalyticsResponse> AnalyzeAsync(string unit, CancellationToken cancellationToken = default)
    {
        var now = DateTime.UtcNow;
        var today = DateOnly.FromDateTime(now);
        var cutoff = now.AddDays(-365);
        var medicines = await db.Medicines.AsNoTracking().OrderBy(m => m.Name).ToListAsync(cancellationToken);
        var lots = await db.Lots.AsNoTracking().Where(l => l.Unit == unit).ToListAsync(cancellationToken);
        var movements = await db.Movements.AsNoTracking()
            .Where(m => m.Lot.Unit == unit && m.Type == "SAIDA" && m.CreatedAt >= cutoff && m.CreatedAt <= now)
            .Select(m => new MovementPoint(m.Lot.MedicineId, m.CreatedAt, m.Quantity, m.Reason))
            .ToListAsync(cancellationToken);

        var histories = medicines.ToDictionary(
            medicine => medicine.Id,
            medicine => BuildHistory(movements.Where(m => m.MedicineId == medicine.Id).ToList(), today));
        var lotsByMedicine = lots.GroupBy(l => l.MedicineId).ToDictionary(g => g.Key, g => g.OrderBy(l => l.Expiry).ThenBy(l => l.Id).ToList());
        var forecasts = new Dictionary<long, ForecastResult?>();
        var consumption = new List<MedicineConsumptionAnalytics>(medicines.Count);

        foreach (var medicine in medicines)
        {
            cancellationToken.ThrowIfCancellationRequested();
            var history = histories[medicine.Id];
            var medicineLots = lotsByMedicine.GetValueOrDefault(medicine.Id) ?? [];
            var currentStock = medicineLots.Sum(l => l.Quantity);
            var usableStock = medicineLots.Where(l => l.Expiry >= today).Sum(l => l.Quantity);
            var forecast = history.WeeklyUnits.Count >= MinimumWeeksForForecast
                ? forecaster.Forecast(history.WeeklyUnits, ForecastHorizonDays)
                : null;
            forecasts[medicine.Id] = forecast;

            var predictedWeeks = forecast?.WeeklyForecast ?? [];
            var shortTermWeekly = predictedWeeks.Take(Math.Min(4, predictedWeeks.Count)).ToArray();
            double? weeklyAverage = shortTermWeekly.Length == 0 ? null : shortTermWeekly.Average();
            double? dailyAverage = weeklyAverage is null ? null : weeklyAverage / 7d;
            double? predicted30Days = forecast is null ? null : ForecastForDays(predictedWeeks, 30);
            int? daysUntilMinimum = forecast is null ? null : FindDaysUntilMinimum(usableStock, medicine.Minimum, predictedWeeks);
            var stockRisk = GetStockRisk(usableStock, medicine.Minimum, daysUntilMinimum, forecast is not null);

            consumption.Add(new MedicineConsumptionAnalytics(
                medicine.Id.ToString(), medicine.Name, medicine.Unit, currentStock, medicine.Minimum, usableStock,
                history.Days, history.WeeklyUnits.Count,
                history.Days > 0 ? history.TotalUnits / (double)history.Days : null,
                history.Days >= 7 ? history.TotalUnits / (history.Days / 7d) : null,
                dailyAverage, weeklyAverage, predicted30Days, daysUntilMinimum, stockRisk,
                forecast is not null, null));
        }

        var profiles = BuildDemandProfiles(medicines, histories);
        var profileByMedicine = profiles.ToDictionary(p => p.MedicineId, p => p.Profile);
        for (var index = 0; index < consumption.Count; index++)
        {
            var item = consumption[index];
            consumption[index] = item with { DemandProfile = profileByMedicine.GetValueOrDefault(item.MedicineId) };
        }

        var anomalies = BuildAnomalies(medicines, histories, today);
        var expiryRisks = BuildExpiryRisks(medicines, lotsByMedicine, forecasts, today);
        var expiryLotsToEvaluate = lots.Where(l => l.Quantity > 0 && l.Expiry >= today && l.Expiry <= today.AddDays(ForecastHorizonDays));
        var expiryRiskDataSufficient = expiryLotsToEvaluate.All(l => forecasts.GetValueOrDefault(l.MedicineId) is not null);
        var historyStart = movements.Count == 0 ? today : DateOnly.FromDateTime(movements.Min(m => m.CreatedAt));
        var historyDays = Math.Max(0, today.DayNumber - historyStart.DayNumber + 1);
        return new InventoryAnalyticsResponse(
            now,
            historyDays,
            movements.Any(m => m.Reason.StartsWith("SINTETICO_TREINAMENTO_FORECAST", StringComparison.OrdinalIgnoreCase)),
            expiryRiskDataSufficient,
            consumption,
            anomalies,
            expiryRisks,
            profiles);
    }

    private List<DemandProfileAnalytics> BuildDemandProfiles(
        IReadOnlyList<Medicine> medicines,
        IReadOnlyDictionary<long, WeeklyHistory> histories)
    {
        var candidates = medicines
            .Select(medicine => new DemandFeatures(
                medicine.Id,
                medicine.Name,
                histories[medicine.Id].WeeklyUnits,
                histories[medicine.Id].WeeklyUnits.Count >= MinimumWeeksForForecast
                    ? histories[medicine.Id].WeeklyUnits.Average()
                    : 0,
                CoefficientOfVariation(histories[medicine.Id].WeeklyUnits)))
            .Where(item => item.WeeklyUnits.Count >= MinimumWeeksForForecast)
            .ToList();

        if (candidates.Count < 3) return [];

        var k = Math.Min(3, candidates.Count);
        var data = _ml.Data.LoadFromEnumerable(candidates.Select(item => new ClusterInput
        {
            WeeklyAverage = (float)item.Average,
            Variability = (float)item.Variability,
            RecentAverage = item.WeeklyUnits.TakeLast(8).DefaultIfEmpty(0).Average()
        }));
        var pipeline = _ml.Transforms.Concatenate("Features", nameof(ClusterInput.WeeklyAverage), nameof(ClusterInput.Variability), nameof(ClusterInput.RecentAverage))
            .Append(_ml.Transforms.NormalizeMeanVariance("Features"))
            .Append(_ml.Clustering.Trainers.KMeans("Features", numberOfClusters: k));
        var model = pipeline.Fit(data);
        var labels = _ml.Data.CreateEnumerable<ClusterOutput>(model.Transform(data), reuseRowObject: false)
            .Select(item => (int)item.PredictedLabel)
            .ToArray();
        var clusterDemand = candidates.Select((candidate, index) => new { Candidate = candidate, Cluster = labels[index] })
            .GroupBy(item => item.Cluster)
            .ToDictionary(group => group.Key, group => group.Average(item => item.Candidate.Average));
        var namedClusters = clusterDemand.OrderByDescending(item => item.Value)
            .Select((item, index) => (item.Key, Name: $"Perfil {index + 1}"))
            .ToDictionary(item => item.Key, item => item.Name);

        return candidates.Select((candidate, index) => new DemandProfileAnalytics(
            candidate.MedicineId.ToString(), candidate.Name, namedClusters[labels[index]],
            candidate.Average, candidate.Variability, labels[index]))
            .ToList();
    }

    private List<MovementAnomalyAnalytics> BuildAnomalies(
        IReadOnlyList<Medicine> medicines,
        IReadOnlyDictionary<long, WeeklyHistory> histories,
        DateOnly today)
    {
        var from = today.AddDays(-90);
        var result = new List<MovementAnomalyAnalytics>();
        foreach (var medicine in medicines)
        {
            var history = histories[medicine.Id];
            var values = history.WeeklyUnits;
            if (values.Count < MinimumWeeksForForecast) continue;

            var rows = values.Select(value => new TimeSeriesInput { Units = value }).ToArray();
            var empty = _ml.Data.LoadFromEnumerable(Array.Empty<TimeSeriesInput>());
            var trainingWindow = Math.Max(8, Math.Min(24, values.Count - 2));
            var pValueWindow = Math.Max(2, Math.Min(12, values.Count - trainingWindow));
            var detector = _ml.Transforms.DetectSpikeBySsa(
                nameof(SpikeOutput.Prediction), nameof(TimeSeriesInput.Units),
                confidence: 98d,
                pvalueHistoryLength: pValueWindow,
                trainingWindowSize: trainingWindow,
                seasonalityWindowSize: Math.Min(8, Math.Max(2, values.Count / 3)),
                side: AnomalySide.Positive);
            var model = detector.Fit(empty);
            var source = _ml.Data.LoadFromEnumerable(rows);
            var predictions = _ml.Data.CreateEnumerable<SpikeOutput>(model.Transform(source), reuseRowObject: false).ToArray();

            for (var index = 0; index < predictions.Length; index++)
            {
                var prediction = predictions[index].Prediction;
                if (prediction.Length < 3 || prediction[0] == 0) continue;
                var week = history.FirstWeek.AddDays(index * 7);
                if (week < from) continue;
                var pValue = Math.Clamp(prediction[2], 0d, 1d);
                result.Add(new MovementAnomalyAnalytics(
                    medicine.Id.ToString(), medicine.Name, week, values[index], pValue,
                    pValue <= 0.01 ? "ALTO" : "MODERADO"));
            }
        }

        return result.OrderByDescending(item => item.WeekStarting).ThenBy(item => item.Medicine).Take(30).ToList();
    }

    private static List<ExpiryRiskAnalytics> BuildExpiryRisks(
        IReadOnlyList<Medicine> medicines,
        IReadOnlyDictionary<long, List<StockLot>> lotsByMedicine,
        IReadOnlyDictionary<long, ForecastResult?> forecasts,
        DateOnly today)
    {
        var result = new List<ExpiryRiskAnalytics>();
        foreach (var medicine in medicines)
        {
            var lots = lotsByMedicine.GetValueOrDefault(medicine.Id) ?? [];
            var forecast = forecasts.GetValueOrDefault(medicine.Id);
            if (forecast is null) continue;

            var availableLots = lots.Where(l => l.Quantity > 0 && l.Expiry >= today)
                .OrderBy(l => l.Expiry).ThenBy(l => l.Id).ToList();
            var earlierLotStock = 0d;
            foreach (var lot in availableLots)
            {
                var daysUntilExpiry = lot.Expiry.DayNumber - today.DayNumber;
                if (daysUntilExpiry > ForecastHorizonDays)
                {
                    earlierLotStock += lot.Quantity;
                    continue;
                }

                var projectedDemand = ForecastForDays(forecast.WeeklyForecast, daysUntilExpiry);
                var demandAfterEarlierLots = Math.Max(0, projectedDemand - earlierLotStock);
                var projectedRemaining = Math.Max(0, lot.Quantity - demandAfterEarlierLots);
                if (projectedRemaining > 0)
                {
                    var remainingRatio = projectedRemaining / lot.Quantity;
                    result.Add(new ExpiryRiskAnalytics(
                        medicine.Id.ToString(), medicine.Name, lot.Id.ToString(), lot.Code, lot.Expiry,
                        daysUntilExpiry, lot.Quantity, Math.Round(projectedRemaining, 1),
                        daysUntilExpiry <= 30 || remainingRatio >= 0.5 ? "ALTO" : "MODERADO"));
                }
                earlierLotStock += lot.Quantity;
            }
        }

        return result.OrderBy(item => item.Expiry).ThenByDescending(item => item.ProjectedRemainingAtExpiry).Take(50).ToList();
    }

    private static WeeklyHistory BuildHistory(IReadOnlyList<MovementPoint> movements, DateOnly today)
    {
        if (movements.Count == 0) return new WeeklyHistory(today, [], 0, 0);
        var firstDate = DateOnly.FromDateTime(movements.Min(m => m.CreatedAt));
        var firstWeek = MondayOf(firstDate);
        var lastWeek = MondayOf(today);
        var earliestIncludedWeek = lastWeek.AddDays(-7 * 51);
        if (firstWeek < earliestIncludedWeek) firstWeek = earliestIncludedWeek;
        var weeks = (int)((lastWeek.DayNumber - firstWeek.DayNumber) / 7) + 1;
        var totals = movements
            .GroupBy(m => MondayOf(DateOnly.FromDateTime(m.CreatedAt)))
            .ToDictionary(group => group.Key, group => (float)group.Sum(item => item.Quantity));
        var values = Enumerable.Range(0, weeks)
            .Select(index => totals.GetValueOrDefault(firstWeek.AddDays(index * 7)))
            .ToArray();
        var totalUnits = movements.Sum(m => m.Quantity);
        var days = Math.Max(1, today.DayNumber - firstDate.DayNumber + 1);
        return new WeeklyHistory(firstWeek, values, days, totalUnits);
    }

    private static int? FindDaysUntilMinimum(int stock, int minimum, IReadOnlyList<double> weeklyForecast)
    {
        if (stock <= minimum) return 0;
        var remaining = (double)stock;
        for (var index = 0; index < weeklyForecast.Count; index++)
        {
            var demand = Math.Max(0, weeklyForecast[index]);
            if (demand <= 0) continue;
            if (remaining - demand <= minimum)
            {
                var fraction = Math.Clamp((remaining - minimum) / demand, 0, 1);
                return (int)Math.Round(index * 7 + fraction * 7, MidpointRounding.AwayFromZero);
            }
            remaining -= demand;
        }
        return null;
    }

    private static string GetStockRisk(int stock, int minimum, int? daysUntilMinimum, bool enoughData)
    {
        if (stock <= minimum) return "CRITICO";
        if (!enoughData) return "SEM_HISTORICO";
        if (daysUntilMinimum is <= 14) return "ALTO";
        if (daysUntilMinimum is <= 30) return "MODERADO";
        return "BAIXO";
    }

    private static double ForecastForDays(IReadOnlyList<double> weeklyForecast, int days)
    {
        if (days <= 0 || weeklyForecast.Count == 0) return 0;
        var fullWeeks = Math.Min(days / 7, weeklyForecast.Count);
        var total = weeklyForecast.Take(fullWeeks).Sum(value => Math.Max(0, value));
        var remainingDays = days % 7;
        if (remainingDays > 0 && fullWeeks < weeklyForecast.Count)
            total += Math.Max(0, weeklyForecast[fullWeeks]) * remainingDays / 7d;
        return total;
    }

    private static double CoefficientOfVariation(IReadOnlyList<float> values)
    {
        if (values.Count < 2) return 0;
        var mean = values.Average();
        if (mean <= 0) return 0;
        var variance = values.Sum(value => Math.Pow(value - mean, 2)) / values.Count;
        return Math.Sqrt(variance) / mean;
    }

    private static DateOnly MondayOf(DateOnly date) => date.AddDays(-(((int)date.DayOfWeek + 6) % 7));

    private sealed record MovementPoint(long MedicineId, DateTime CreatedAt, int Quantity, string Reason);
    private sealed record WeeklyHistory(DateOnly FirstWeek, IReadOnlyList<float> WeeklyUnits, int Days, int TotalUnits);
    private sealed record DemandFeatures(long MedicineId, string Name, IReadOnlyList<float> WeeklyUnits, double Average, double Variability);
    private sealed class TimeSeriesInput { public float Units { get; set; } }
    private sealed class SpikeOutput { [VectorType(3)] public double[] Prediction { get; set; } = []; }
    private sealed class ClusterInput
    {
        public float WeeklyAverage { get; set; }
        public float Variability { get; set; }
        public float RecentAverage { get; set; }
    }
    private sealed class ClusterOutput { [ColumnName("PredictedLabel")] public uint PredictedLabel { get; set; } }
}
