using System.ComponentModel.DataAnnotations;

namespace GestaoVital.Entities;

public class Medicine
{
    public long Id { get; set; }
    public string Name { get; set; } = "";
    public string Ingredient { get; set; } = "";
    public string Presentation { get; set; } = "";
    public int Minimum { get; set; }
    public string Unit { get; set; } = "unidades";
}

public class StockLot
{
    public long Id { get; set; }
    public long MedicineId { get; set; }
    public Medicine Medicine { get; set; } = null!;
    public string Code { get; set; } = "";
    public DateOnly Expiry { get; set; }
    [ConcurrencyCheck]
    public int Quantity { get; set; }
    public string Location { get; set; } = "";
    public string Unit { get; set; } = "Unidade central";
}

public class Movement
{
    public long Id { get; set; }
    public long LotId { get; set; }
    public StockLot Lot { get; set; } = null!;
    public long UserId { get; set; }
    public AppUser User { get; set; } = null!;
    public string Type { get; set; } = "";
    public int Quantity { get; set; }
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
    public string Reason { get; set; } = "";
}

public class AppUser
{
    public long Id { get; set; }
    public string Name { get; set; } = "";
    public string Email { get; set; } = "";
    public string PasswordHash { get; set; } = "";
    public string Role { get; set; } = "farmacia";
    public string Unit { get; set; } = "Unidade central";
    public string Status { get; set; } = "ATIVO";
    public string? InviteTokenHash { get; set; }
    public DateTime? InviteExpiresAt { get; set; }
}

public class Idempotency { public string Key { get; set; } = ""; public string RequestHash { get; set; } = ""; }

public class RefreshSession
{
    public long Id { get; set; }
    public long UserId { get; set; }
    public AppUser User { get; set; } = null!;
    public string TokenHash { get; set; } = "";
    public DateTime ExpiresAt { get; set; }
    public DateTime? RevokedAt { get; set; }
}
