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
    
    // Membership entities
    public DbSet<Membership> Memberships => Set<Membership>();
    public DbSet<MembershipHistory> MembershipHistories => Set<MembershipHistory>();
    public DbSet<PolicyDecision> PolicyDecisions => Set<PolicyDecision>();
    public DbSet<MembershipOverride> MembershipOverrides => Set<MembershipOverride>();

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
        
        // === Membership ===
        modelBuilder.Entity<Membership>(entity =>
        {
            entity.HasKey(e => e.Id);
            
            entity.Property(e => e.Plan)
                .IsRequired()
                .HasMaxLength(50);
            
            entity.Property(e => e.Status)
                .HasConversion<string>()
                .HasMaxLength(20);
            
            entity.Property(e => e.CurrentTier)
                .HasConversion<string>()
                .HasMaxLength(20);
            
            entity.Property(e => e.ContextualScore)
                .HasPrecision(5, 2);
            
            entity.Property(e => e.ScoreConfidence)
                .HasPrecision(5, 4);
            
            entity.Property(e => e.ScoreSource)
                .HasMaxLength(20);
            
            // Índices
            entity.HasIndex(e => e.SubscriberId)
                .IsUnique();
            
            entity.HasIndex(e => e.CurrentTier);
            entity.HasIndex(e => e.Status);
            entity.HasIndex(e => e.NextReviewAt);
            
            // Relacionamento 1:1 com Subscriber
            entity.HasOne(e => e.Subscriber)
                .WithMany()
                .HasForeignKey(e => e.SubscriberId)
                .OnDelete(DeleteBehavior.Restrict);
            
            // Relacionamento 1:N com histórico
            entity.HasMany(e => e.History)
                .WithOne(h => h.Membership)
                .HasForeignKey(h => h.MembershipId)
                .OnDelete(DeleteBehavior.Cascade);
            
            // Relacionamento 1:N com decisões
            entity.HasMany(e => e.Decisions)
                .WithOne(d => d.Membership)
                .HasForeignKey(d => d.MembershipId)
                .OnDelete(DeleteBehavior.Cascade);
            
            // Relacionamento 1:N com overrides
            entity.HasMany(e => e.Overrides)
                .WithOne(o => o.Membership)
                .HasForeignKey(o => o.MembershipId)
                .OnDelete(DeleteBehavior.Cascade);
        });
        
        // === MembershipHistory ===
        modelBuilder.Entity<MembershipHistory>(entity =>
        {
            entity.HasKey(e => e.Id);
            
            entity.Property(e => e.FromTier)
                .HasConversion<string>()
                .HasMaxLength(20);
            
            entity.Property(e => e.ToTier)
                .HasConversion<string>()
                .HasMaxLength(20);
            
            entity.Property(e => e.FromStatus)
                .HasConversion<string>()
                .HasMaxLength(20);
            
            entity.Property(e => e.ToStatus)
                .HasConversion<string>()
                .HasMaxLength(20);
            
            entity.Property(e => e.Reason)
                .IsRequired()
                .HasMaxLength(500);
            
            entity.Property(e => e.Source)
                .IsRequired()
                .HasMaxLength(50);
            
            entity.Property(e => e.AdminId)
                .HasMaxLength(100);
            
            entity.HasIndex(e => e.MembershipId);
            entity.HasIndex(e => e.ChangedAt);
        });
        
        // === PolicyDecision ===
        modelBuilder.Entity<PolicyDecision>(entity =>
        {
            entity.HasKey(e => e.Id);
            
            entity.Property(e => e.PolicyVersion)
                .IsRequired()
                .HasMaxLength(20);
            
            entity.Property(e => e.DecidedTier)
                .HasConversion<string>()
                .HasMaxLength(20);
            
            entity.Property(e => e.Reason)
                .IsRequired()
                .HasMaxLength(500);
            
            entity.Property(e => e.InputSnapshot)
                .HasColumnType("nvarchar(max)");
            
            entity.Property(e => e.OutputSnapshot)
                .HasColumnType("nvarchar(max)");
            
            entity.HasIndex(e => e.MembershipId);
            entity.HasIndex(e => e.DecidedAt);
            entity.HasIndex(e => e.PolicyVersion);
        });
        
        // === MembershipOverride ===
        modelBuilder.Entity<MembershipOverride>(entity =>
        {
            entity.HasKey(e => e.Id);
            
            entity.Property(e => e.OverrideTier)
                .HasConversion<string>()
                .HasMaxLength(20);
            
            entity.Property(e => e.Reason)
                .IsRequired()
                .HasMaxLength(500);
            
            entity.Property(e => e.AdminId)
                .IsRequired()
                .HasMaxLength(100);
            
            entity.Property(e => e.AdminName)
                .IsRequired()
                .HasMaxLength(200);
            
            entity.Property(e => e.RevokedBy)
                .HasMaxLength(100);
            
            entity.HasIndex(e => e.MembershipId);
            entity.HasIndex(e => e.AppliedAt);
            entity.HasIndex(e => e.ExpiresAt);
            entity.HasIndex(e => e.IsRevoked);
        });
    }
}
