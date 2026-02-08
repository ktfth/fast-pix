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
    
    // Anti-Fraud Social Module
    public DbSet<RiskProfile> RiskProfiles => Set<RiskProfile>();
    public DbSet<RiskEvaluation> RiskEvaluations => Set<RiskEvaluation>();
    public DbSet<Claim> Claims => Set<Claim>();
    public DbSet<Signal> Signals => Set<Signal>();
    public DbSet<ActiveControl> ActiveControls => Set<ActiveControl>();
    public DbSet<ProofOfReserve> ProofOfReserves => Set<ProofOfReserve>();
    public DbSet<CooldownTracker> CooldownTrackers => Set<CooldownTracker>();
    public DbSet<PrivateScore> PrivateScores => Set<PrivateScore>();
    public DbSet<PolicyVersion> PolicyVersions => Set<PolicyVersion>();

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

        // === RiskProfile ===
        modelBuilder.Entity<RiskProfile>(entity =>
        {
            entity.HasKey(e => e.Id);
            
            entity.Property(e => e.Level)
                .HasConversion<string>()
                .HasMaxLength(20);
            
            entity.Property(e => e.Description)
                .IsRequired()
                .HasMaxLength(500);
            
            entity.Property(e => e.ActiveControlsJson)
                .HasColumnType("nvarchar(max)");
            
            entity.Property(e => e.RecommendedActionsJson)
                .HasColumnType("nvarchar(max)");
            
            entity.Property(e => e.ReasonCodesInternal)
                .HasMaxLength(1000);
            
            entity.Property(e => e.ConfidenceScore)
                .HasPrecision(5, 4);
            
            entity.Property(e => e.EvaluationTraceJson)
                .HasColumnType("nvarchar(max)");
            
            entity.HasIndex(e => e.SubscriberId);
            entity.HasIndex(e => new { e.SubscriberId, e.IsExpired });
            entity.HasIndex(e => e.ExpiresAt);
            
            entity.HasOne(e => e.Subscriber)
                .WithMany()
                .HasForeignKey(e => e.SubscriberId)
                .OnDelete(DeleteBehavior.Restrict);
        });

        // === RiskEvaluation ===
        modelBuilder.Entity<RiskEvaluation>(entity =>
        {
            entity.HasKey(e => e.Id);
            
            entity.Property(e => e.ResultLevel)
                .HasConversion<string>()
                .HasMaxLength(20);
            
            entity.Property(e => e.TriggerReason)
                .HasMaxLength(100);
            
            entity.Property(e => e.InputSnapshotJson)
                .HasColumnType("nvarchar(max)");
            
            entity.Property(e => e.OutputSnapshotJson)
                .HasColumnType("nvarchar(max)");
            
            entity.Property(e => e.ReasonCodes)
                .HasMaxLength(1000);
            
            entity.Property(e => e.ConfidenceScore)
                .HasPrecision(5, 4);
            
            entity.Property(e => e.AuditHash)
                .HasMaxLength(64);
            
            entity.Property(e => e.PreviousHash)
                .HasMaxLength(64);
            
            entity.HasIndex(e => e.SubscriberId);
            entity.HasIndex(e => e.EvaluatedAt);
            
            entity.HasOne(e => e.Subscriber)
                .WithMany()
                .HasForeignKey(e => e.SubscriberId)
                .OnDelete(DeleteBehavior.Restrict);
        });

        // === Claim ===
        modelBuilder.Entity<Claim>(entity =>
        {
            entity.HasKey(e => e.Id);
            
            entity.Property(e => e.Type)
                .HasConversion<string>()
                .HasMaxLength(50);
            
            entity.Property(e => e.ValueJson)
                .HasColumnType("nvarchar(max)");
            
            entity.Property(e => e.VerificationMethod)
                .HasMaxLength(50);
            
            entity.Property(e => e.Status)
                .HasConversion<string>()
                .HasMaxLength(20);
            
            entity.HasIndex(e => e.SubscriberId);
            entity.HasIndex(e => new { e.SubscriberId, e.Type });
            
            entity.HasOne(e => e.Subscriber)
                .WithMany()
                .HasForeignKey(e => e.SubscriberId)
                .OnDelete(DeleteBehavior.Restrict);
        });

        // === Signal ===
        modelBuilder.Entity<Signal>(entity =>
        {
            entity.HasKey(e => e.Id);
            
            entity.Property(e => e.Type)
                .HasConversion<string>()
                .HasMaxLength(50);
            
            entity.Property(e => e.Source)
                .HasConversion<string>()
                .HasMaxLength(50);
            
            entity.Property(e => e.AbstractValue)
                .IsRequired()
                .HasMaxLength(200);
            
            entity.Property(e => e.MetadataJson)
                .HasColumnType("nvarchar(max)");
            
            entity.HasIndex(e => new { e.SubscriberId, e.IsExpired });
            entity.HasIndex(e => e.ExpiresAt);
            entity.HasIndex(e => new { e.SubscriberId, e.Type });
            
            entity.HasOne(e => e.Subscriber)
                .WithMany()
                .HasForeignKey(e => e.SubscriberId)
                .OnDelete(DeleteBehavior.Restrict);
        });

        // === ActiveControl ===
        modelBuilder.Entity<ActiveControl>(entity =>
        {
            entity.HasKey(e => e.Id);
            
            entity.Property(e => e.ControlId)
                .IsRequired()
                .HasMaxLength(100);
            
            entity.Property(e => e.Type)
                .HasConversion<string>()
                .HasMaxLength(50);
            
            entity.Property(e => e.ParametersJson)
                .HasColumnType("nvarchar(max)");
            
            entity.HasIndex(e => new { e.SubscriberId, e.IsActive });
            entity.HasIndex(e => e.ControlId);
            
            entity.HasOne(e => e.Subscriber)
                .WithMany()
                .HasForeignKey(e => e.SubscriberId)
                .OnDelete(DeleteBehavior.Restrict);
        });

        // === ProofOfReserve ===
        modelBuilder.Entity<ProofOfReserve>(entity =>
        {
            entity.HasKey(e => e.Id);
            
            entity.Property(e => e.BelvoLinkId)
                .IsRequired()
                .HasMaxLength(100);
            
            entity.Property(e => e.VerifiedCapacity)
                .HasConversion<string>()
                .HasMaxLength(20);
            
            entity.HasIndex(e => e.SubscriberId);
            entity.HasIndex(e => new { e.SubscriberId, e.IsValid });
            entity.HasIndex(e => e.ValidUntil);
            
            entity.HasOne(e => e.Subscriber)
                .WithMany()
                .HasForeignKey(e => e.SubscriberId)
                .OnDelete(DeleteBehavior.Restrict);
            
            entity.HasOne(e => e.Claim)
                .WithMany()
                .HasForeignKey(e => e.ClaimId)
                .OnDelete(DeleteBehavior.SetNull);
        });

        // === CooldownTracker ===
        modelBuilder.Entity<CooldownTracker>(entity =>
        {
            entity.HasKey(e => e.Id);
            
            entity.Property(e => e.ActionType)
                .IsRequired()
                .HasMaxLength(100);
            
            entity.HasIndex(e => new { e.SubscriberId, e.ActionType });
            entity.HasIndex(e => e.CooldownUntil);
            
            entity.HasOne(e => e.Subscriber)
                .WithMany()
                .HasForeignKey(e => e.SubscriberId)
                .OnDelete(DeleteBehavior.Restrict);
        });

        // === PrivateScore ===
        modelBuilder.Entity<PrivateScore>(entity =>
        {
            entity.HasKey(e => e.Id);
            
            entity.Property(e => e.FactorsJson)
                .HasColumnType("nvarchar(max)");
            
            entity.HasIndex(e => e.SubscriberId);
            entity.HasIndex(e => e.ExpiresAt);
            
            entity.HasOne(e => e.Subscriber)
                .WithMany()
                .HasForeignKey(e => e.SubscriberId)
                .OnDelete(DeleteBehavior.Restrict);
        });

        // === PolicyVersion ===
        modelBuilder.Entity<PolicyVersion>(entity =>
        {
            entity.HasKey(e => e.Version);
            
            entity.Property(e => e.ConfigurationJson)
                .HasColumnType("nvarchar(max)");
            
            entity.Property(e => e.ChangeDescription)
                .HasMaxLength(500);
            
            entity.HasIndex(e => e.IsActive);
            entity.HasIndex(e => e.EffectiveFrom);
        });
    }
}
