using FastPixBff.Entities;
using Microsoft.EntityFrameworkCore;

namespace FastPixBff.Data;

/// <summary>
/// DbContext principal da aplicação FastPixBff.
/// </summary>
public class FastPixDbContext : DbContext
{
    public FastPixDbContext(DbContextOptions<FastPixDbContext> options) : base(options)
    {
    }

    public DbSet<ApiClient> ApiClients => Set<ApiClient>();
    public DbSet<Subscriber> Subscribers => Set<Subscriber>();
    public DbSet<Charge> Charges => Set<Charge>();
    public DbSet<ChargeStatusHistory> ChargeStatusHistory => Set<ChargeStatusHistory>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        base.OnModelCreating(modelBuilder);

        // === ApiClient ===
        modelBuilder.Entity<ApiClient>(entity =>
        {
            entity.HasKey(e => e.Id);

            entity.Property(e => e.ClientId)
                .IsRequired()
                .HasMaxLength(50);

            entity.Property(e => e.Name)
                .IsRequired()
                .HasMaxLength(100);

            entity.Property(e => e.SecretHash)
                .IsRequired()
                .HasMaxLength(128);

            entity.Property(e => e.Scopes)
                .HasMaxLength(500);

            entity.HasIndex(e => e.ClientId)
                .IsUnique();
        });

        // === Subscriber (LGPD compliant) ===
        modelBuilder.Entity<Subscriber>(entity =>
        {
            entity.HasKey(e => e.Id);

            entity.Property(e => e.Name)
                .IsRequired()
                .HasMaxLength(200);

            entity.Property(e => e.CpfCnpj)
                .IsRequired()
                .HasMaxLength(18);

            entity.Property(e => e.CpfCnpjHash)
                .IsRequired()
                .HasMaxLength(64);

            entity.Property(e => e.Email)
                .HasMaxLength(254);

            entity.Property(e => e.MobilePhone)
                .HasMaxLength(20);

            entity.Property(e => e.AsaasCustomerId)
                .HasMaxLength(50);

            entity.Property(e => e.ConsentIpAddress)
                .HasMaxLength(45); // IPv6

            // Índice único em CpfCnpjHash (para buscas seguras)
            entity.HasIndex(e => e.CpfCnpjHash)
                .IsUnique();

            // Índice em AsaasCustomerId
            entity.HasIndex(e => e.AsaasCustomerId);

            // Relacionamento 1:N com Charges
            entity.HasMany(e => e.Charges)
                .WithOne(c => c.Subscriber)
                .HasForeignKey(c => c.SubscriberId)
                .OnDelete(DeleteBehavior.Restrict); // Não deletar subscriber se tiver charges
        });

        // === Charge ===
        modelBuilder.Entity<Charge>(entity =>
        {
            entity.HasKey(e => e.Id);

            entity.Property(e => e.AsaasPaymentId)
                .HasMaxLength(50);

            entity.Property(e => e.Amount)
                .HasPrecision(18, 2);

            entity.Property(e => e.Status)
                .HasConversion<string>()
                .HasMaxLength(20);

            entity.Property(e => e.PixPayload)
                .HasMaxLength(2000);

            entity.Property(e => e.PixEncodedImage)
                .HasColumnType("nvarchar(max)");

            entity.Property(e => e.ExternalReference)
                .HasMaxLength(100);

            entity.Property(e => e.Description)
                .HasMaxLength(500);

            entity.Property(e => e.CreatedByClientId)
                .HasMaxLength(50);

            entity.Property(e => e.OriginIpAddress)
                .HasMaxLength(45);

            // Índices
            entity.HasIndex(e => e.AsaasPaymentId);
            entity.HasIndex(e => e.ExternalReference);
            entity.HasIndex(e => e.Status);
            entity.HasIndex(e => e.CreatedAt);

            // Relacionamento com histórico
            entity.HasMany(e => e.StatusHistory)
                .WithOne(h => h.Charge)
                .HasForeignKey(h => h.ChargeId)
                .OnDelete(DeleteBehavior.Cascade);
        });

        // === ChargeStatusHistory ===
        modelBuilder.Entity<ChargeStatusHistory>(entity =>
        {
            entity.HasKey(e => e.Id);

            entity.Property(e => e.FromStatus)
                .HasConversion<string>()
                .HasMaxLength(20);

            entity.Property(e => e.ToStatus)
                .HasConversion<string>()
                .HasMaxLength(20);

            entity.Property(e => e.Source)
                .HasMaxLength(20);

            entity.HasIndex(e => e.ChargeId);
            entity.HasIndex(e => e.ChangedAt);
        });
    }
}
