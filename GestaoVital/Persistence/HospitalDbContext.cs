using GestaoVital.Entities;
using Microsoft.EntityFrameworkCore;

namespace GestaoVital.Persistence;

public class HospitalDbContext(DbContextOptions<HospitalDbContext> options) : DbContext(options)
{
    public DbSet<Medicine> Medicines => Set<Medicine>();
    public DbSet<StockLot> Lots => Set<StockLot>();
    public DbSet<Movement> Movements => Set<Movement>();
    public DbSet<AppUser> Users => Set<AppUser>();
    public DbSet<Idempotency> Idempotencies => Set<Idempotency>();
    public DbSet<RefreshSession> RefreshSessions => Set<RefreshSession>();

    protected override void OnModelCreating(ModelBuilder b)
    {
        b.Entity<Medicine>().ToTable("medicamento").HasKey(x => x.Id);
        b.Entity<StockLot>().ToTable("estoque").HasKey(x => x.Id);
        b.Entity<StockLot>().Property(x => x.Unit).HasMaxLength(100).HasDefaultValue("Unidade central");
        b.Entity<StockLot>().HasIndex(x => new { x.Unit, x.MedicineId });
        b.Entity<StockLot>().HasOne(x => x.Medicine).WithMany().HasForeignKey(x => x.MedicineId);
        b.Entity<Movement>().ToTable("movimentacao").HasKey(x => x.Id);
        b.Entity<Movement>().HasOne(x => x.Lot).WithMany().HasForeignKey(x => x.LotId);
        b.Entity<Movement>().HasOne(x => x.User).WithMany().HasForeignKey(x => x.UserId);
        b.Entity<AppUser>().ToTable("usuario").HasKey(x => x.Id);
        b.Entity<AppUser>().HasIndex(x => x.Email).IsUnique();
        b.Entity<AppUser>().Property(x => x.InviteTokenHash).HasMaxLength(64);
        b.Entity<Idempotency>().ToTable("idempotencia").HasKey(x => x.Key);
        b.Entity<Idempotency>().Property(x => x.Key).HasMaxLength(128);
        b.Entity<Idempotency>().Property(x => x.RequestHash).HasMaxLength(64);
        b.Entity<RefreshSession>().ToTable("refresh_session").HasKey(x => x.Id);
        b.Entity<RefreshSession>().HasIndex(x => x.TokenHash).IsUnique();
        b.Entity<RefreshSession>().HasOne(x => x.User).WithMany().HasForeignKey(x => x.UserId);
    }
}
