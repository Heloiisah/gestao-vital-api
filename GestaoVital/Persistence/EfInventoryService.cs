using GestaoVital.Abstractions;
using GestaoVital.Entities;
using Microsoft.EntityFrameworkCore;

namespace GestaoVital.Persistence;

public sealed class EfInventoryService(HospitalDbContext db) : IInventoryService
{
    public async Task<IReadOnlyList<MedicineCatalogItem>> GetMedicinesAsync(string unit, CancellationToken cancellationToken = default) => await db.Medicines.AsNoTracking()
        .Select(m => new MedicineCatalogItem(m.Id, m.Name, m.Ingredient, m.Presentation,
            db.Lots.Where(l => l.MedicineId == m.Id && l.Unit == unit).Sum(l => (int?)l.Quantity) ?? 0, m.Minimum, m.Unit))
        .ToListAsync(cancellationToken);

    public async Task<MedicineCatalogItem> CreateMedicineAsync(string name, string ingredient, string presentation, int minimum, CancellationToken cancellationToken = default)
    {
        var medicine = new Medicine { Name = name.Trim(), Ingredient = ingredient.Trim(), Presentation = presentation.Trim(), Minimum = minimum };
        db.Medicines.Add(medicine);
        await db.SaveChangesAsync(cancellationToken);
        return new MedicineCatalogItem(medicine.Id, medicine.Name, medicine.Ingredient, medicine.Presentation, 0, medicine.Minimum, medicine.Unit);
    }
}
