using GestaoVital.Models;

namespace GestaoVital.Abstractions;

public interface IInventoryAnalyticsService
{
    Task<InventoryAnalyticsResponse> AnalyzeAsync(string unit, CancellationToken cancellationToken = default);
}
