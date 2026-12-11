using GestaoVital.Abstractions;
using GestaoVital.Models;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace GestaoVital.Controllers;

[ApiController]
[Authorize]
[Route("api/v1/medicamentos")]
public sealed class MedicinesController(IInventoryService inventory) : ControllerBase
{
    [HttpGet]
    public async Task<IActionResult> Get(CancellationToken cancellationToken)
    {
        var medicines = await inventory.GetMedicinesAsync(User.FindFirst("unit")?.Value ?? "Unidade central", cancellationToken);
        return Ok(medicines.Select(m => new { id=m.Id.ToString(), nome=m.Name, principioAtivo=m.Ingredient, apresentacao=m.Presentation, estoqueAtual=m.CurrentStock, estoqueMinimo=m.Minimum, unidade=m.Unit }));
    }

    [HttpPost]
    [Authorize(Policy = "farmacia")]
    public async Task<IActionResult> Create(CreateMedicine input, CancellationToken cancellationToken)
    {
        if (input.estoqueMinimo < 0 || string.IsNullOrWhiteSpace(input.nome)) return BadRequest();
        var medicine = await inventory.CreateMedicineAsync(input.nome, input.principioAtivo, input.apresentacao, input.estoqueMinimo, cancellationToken);
        return Created($"/api/v1/medicamentos/{medicine.Id}", new { id=medicine.Id.ToString(), nome=medicine.Name, principioAtivo=medicine.Ingredient, apresentacao=medicine.Presentation, estoqueAtual=medicine.CurrentStock, estoqueMinimo=medicine.Minimum, unidade=medicine.Unit });
    }
}
