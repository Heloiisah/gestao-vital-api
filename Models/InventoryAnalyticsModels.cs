using System.Text.Json.Serialization;

namespace GestaoVital.Models;

public sealed record InventoryAnalyticsResponse(
    [property: JsonPropertyName("geradoEm")] DateTime GeneratedAt,
    [property: JsonPropertyName("diasHistorico")] int HistoryDays,
    [property: JsonPropertyName("incluiHistoricoSintetico")] bool IncludesSyntheticHistory,
    [property: JsonPropertyName("riscosValidadeAvaliaveis")] bool ExpiryRiskDataSufficient,
    [property: JsonPropertyName("consumo")] IReadOnlyList<MedicineConsumptionAnalytics> Consumption,
    [property: JsonPropertyName("anomalias")] IReadOnlyList<MovementAnomalyAnalytics> Anomalies,
    [property: JsonPropertyName("riscosDeValidade")] IReadOnlyList<ExpiryRiskAnalytics> ExpiryRisks,
    [property: JsonPropertyName("perfisDemanda")] IReadOnlyList<DemandProfileAnalytics> DemandProfiles);

public sealed record MedicineConsumptionAnalytics(
    [property: JsonPropertyName("medicamentoId")] string MedicineId,
    [property: JsonPropertyName("medicamento")] string Medicine,
    [property: JsonPropertyName("unidade")] string Unit,
    [property: JsonPropertyName("estoqueAtual")] int CurrentStock,
    [property: JsonPropertyName("estoqueMinimo")] int MinimumStock,
    [property: JsonPropertyName("estoqueUtilizavel")] int UsableStock,
    [property: JsonPropertyName("diasHistorico")] int HistoryDays,
    [property: JsonPropertyName("semanasHistorico")] int HistoryWeeks,
    [property: JsonPropertyName("mediaDiariaHistorica")] double? HistoricalDailyAverage,
    [property: JsonPropertyName("mediaSemanalHistorica")] double? HistoricalWeeklyAverage,
    [property: JsonPropertyName("mediaDiariaPrevista")] double? PredictedDailyAverage,
    [property: JsonPropertyName("mediaSemanalPrevista")] double? PredictedWeeklyAverage,
    [property: JsonPropertyName("consumoPrevisto30Dias")] double? Predicted30DayConsumption,
    [property: JsonPropertyName("diasAteEstoqueMinimo")] int? DaysUntilMinimumStock,
    [property: JsonPropertyName("riscoEstoque")] string StockRisk,
    [property: JsonPropertyName("dadosSuficientes")] bool EnoughData,
    [property: JsonPropertyName("perfilDemanda")] string? DemandProfile);

public sealed record MovementAnomalyAnalytics(
    [property: JsonPropertyName("medicamentoId")] string MedicineId,
    [property: JsonPropertyName("medicamento")] string Medicine,
    [property: JsonPropertyName("semanaIniciando")] DateOnly WeekStarting,
    [property: JsonPropertyName("unidades")] double Units,
    [property: JsonPropertyName("valorP")] double PValue,
    [property: JsonPropertyName("severidade")] string Severity);

public sealed record ExpiryRiskAnalytics(
    [property: JsonPropertyName("medicamentoId")] string MedicineId,
    [property: JsonPropertyName("medicamento")] string Medicine,
    [property: JsonPropertyName("loteId")] string LotId,
    [property: JsonPropertyName("codigoLote")] string LotCode,
    [property: JsonPropertyName("validade")] DateOnly Expiry,
    [property: JsonPropertyName("diasAteValidade")] int DaysUntilExpiry,
    [property: JsonPropertyName("quantidadeAtual")] int CurrentQuantity,
    [property: JsonPropertyName("saldoProjetadoNaValidade")] double ProjectedRemainingAtExpiry,
    [property: JsonPropertyName("severidade")] string Severity);

public sealed record DemandProfileAnalytics(
    [property: JsonPropertyName("medicamentoId")] string MedicineId,
    [property: JsonPropertyName("medicamento")] string Medicine,
    [property: JsonPropertyName("perfil")] string Profile,
    [property: JsonPropertyName("mediaSemanal")] double AverageWeeklyUnits,
    [property: JsonPropertyName("variabilidadeDemanda")] double DemandVariability,
    [property: JsonPropertyName("grupo")] int Cluster);
