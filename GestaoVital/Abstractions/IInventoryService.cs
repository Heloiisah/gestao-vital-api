using GestaoVital.Entities;

namespace GestaoVital.Abstractions;

public interface IInventoryService
{
    Task<IReadOnlyList<MedicineCatalogItem>> GetMedicinesAsync(string unit, CancellationToken cancellationToken = default);
    Task<MedicineCatalogItem> CreateMedicineAsync(string name, string ingredient, string presentation, int minimum, CancellationToken cancellationToken = default);
}

public sealed record MedicineCatalogItem(long Id, string Name, string Ingredient, string Presentation, int CurrentStock, int Minimum, string Unit);
