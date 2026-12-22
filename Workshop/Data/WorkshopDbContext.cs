using Microsoft.EntityFrameworkCore;

namespace MinistryLab.Data;

public sealed class WorkshopDbContext(DbContextOptions<WorkshopDbContext> options) : DbContext(options)
{
    public DbSet<DepartmentEntity> Departments => Set<DepartmentEntity>();
    public DbSet<PersonEntity> People => Set<PersonEntity>();
    public DbSet<BudgetEntity> Budgets => Set<BudgetEntity>();
    public DbSet<RequestEntity> Requests => Set<RequestEntity>();
    public DbSet<RequestHistoryEntity> RequestHistory => Set<RequestHistoryEntity>();
    public DbSet<PaymentEntity> Payments => Set<PaymentEntity>();
    public DbSet<BudgetTransferEntity> BudgetTransfers => Set<BudgetTransferEntity>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.Entity<DepartmentEntity>(entity =>
        {
            entity.ToTable("Department");
            entity.HasKey(x => x.DepartmentId);
            entity.Property(x => x.Name).HasMaxLength(100).IsRequired();
            entity.HasIndex(x => x.Name).IsUnique();
        });

        modelBuilder.Entity<PersonEntity>(entity =>
        {
            entity.ToTable("Person");
            entity.HasKey(x => x.PersonId);
            entity.Property(x => x.Name).HasMaxLength(150).IsRequired();
            entity.Property(x => x.Role).HasColumnType("varchar(20)").IsRequired();
            entity.HasOne(x => x.Department).WithMany(x => x.People)
                .HasForeignKey(x => x.DepartmentId).OnDelete(DeleteBehavior.NoAction);
        });

        modelBuilder.Entity<BudgetEntity>(entity =>
        {
            entity.ToTable("Budget");
            entity.HasKey(x => x.BudgetId);
            entity.Property(x => x.Allocation).HasPrecision(11, 2);
            entity.HasIndex(x => new { x.DepartmentId, x.FiscalYear }).IsUnique();
            entity.HasAlternateKey(x => new { x.BudgetId, x.FiscalYear });
            entity.HasOne(x => x.Department).WithMany(x => x.Budgets)
                .HasForeignKey(x => x.DepartmentId).OnDelete(DeleteBehavior.NoAction);
        });

        modelBuilder.Entity<RequestEntity>(entity =>
        {
            entity.ToTable("Request");
            entity.HasKey(x => x.RequestId);
            entity.Property(x => x.Title).HasMaxLength(100).IsRequired();
            entity.Property(x => x.Purpose).HasMaxLength(1500).IsRequired();
            entity.Property(x => x.Category).HasColumnType("varchar(20)").IsRequired();
            entity.Property(x => x.Amount).HasPrecision(11, 2);
            entity.Property(x => x.Status).HasColumnType("varchar(10)").HasDefaultValue("Pending").IsRequired();
            entity.HasAlternateKey(x => new { x.RequestId, x.BudgetId });
            entity.HasIndex(x => new { x.BudgetId, x.Status, x.SubmittedAt });
            entity.HasOne(x => x.Budget).WithMany(x => x.Requests)
                .HasForeignKey(x => x.BudgetId).OnDelete(DeleteBehavior.NoAction);
            entity.HasOne(x => x.Owner).WithMany(x => x.SubmittedRequests)
                .HasForeignKey(x => x.OwnerPersonId).OnDelete(DeleteBehavior.NoAction);
            entity.HasOne(x => x.PaidBy).WithMany(x => x.PaidRequests)
                .HasForeignKey(x => x.PaidByPersonId).OnDelete(DeleteBehavior.NoAction);
        });

        modelBuilder.Entity<RequestHistoryEntity>(entity =>
        {
            entity.ToTable("RequestHistory");
            entity.HasKey(x => x.HistoryId);
            entity.Property(x => x.Status).HasColumnType("varchar(10)").IsRequired();
            entity.Property(x => x.Comment).HasMaxLength(600).HasDefaultValue("").IsRequired();
            entity.HasIndex(x => new { x.RequestId, x.HappenedAt });
            entity.HasOne(x => x.Request).WithMany(x => x.History)
                .HasForeignKey(x => x.RequestId).OnDelete(DeleteBehavior.NoAction);
            entity.HasOne(x => x.Actor).WithMany(x => x.HistoryEntries)
                .HasForeignKey(x => x.ActorPersonId).OnDelete(DeleteBehavior.NoAction);
        });

        modelBuilder.Entity<PaymentEntity>(entity =>
        {
            entity.ToTable("Payment");
            entity.HasKey(x => x.PaymentId);
            entity.Property(x => x.Description).HasMaxLength(250).IsRequired();
            entity.Property(x => x.Amount).HasPrecision(11, 2);
            entity.HasIndex(x => x.RequestId).IsUnique().HasFilter("[RequestId] IS NOT NULL");
            entity.HasIndex(x => new { x.BudgetId, x.TransactionDate });
            entity.HasOne(x => x.Budget).WithMany(x => x.Payments)
                .HasForeignKey(x => x.BudgetId).OnDelete(DeleteBehavior.NoAction);
            entity.HasOne(x => x.Request).WithOne(x => x.Payment)
                .HasForeignKey<PaymentEntity>(x => new { x.RequestId, x.BudgetId })
                .HasPrincipalKey<RequestEntity>(x => new { x.RequestId, x.BudgetId })
                .OnDelete(DeleteBehavior.NoAction);
        });

        modelBuilder.Entity<BudgetTransferEntity>(entity =>
        {
            entity.ToTable("BudgetTransfer");
            entity.HasKey(x => x.TransferId);
            entity.Property(x => x.Amount).HasPrecision(11, 2);
            entity.Property(x => x.Reason).HasMaxLength(500).IsRequired();
            entity.HasIndex(x => new { x.FiscalYear, x.OccurredAt });
            entity.HasOne(x => x.SourceBudget).WithMany(x => x.OutgoingTransfers)
                .HasForeignKey(x => new { x.SourceBudgetId, x.FiscalYear })
                .HasPrincipalKey(x => new { x.BudgetId, x.FiscalYear }).OnDelete(DeleteBehavior.NoAction);
            entity.HasOne(x => x.DestinationBudget).WithMany(x => x.IncomingTransfers)
                .HasForeignKey(x => new { x.DestinationBudgetId, x.FiscalYear })
                .HasPrincipalKey(x => new { x.BudgetId, x.FiscalYear }).OnDelete(DeleteBehavior.NoAction);
        });
    }
}

public sealed class DepartmentEntity
{
    public int DepartmentId { get; set; }
    public string Name { get; set; } = "";
    public ICollection<PersonEntity> People { get; } = new List<PersonEntity>();
    public ICollection<BudgetEntity> Budgets { get; } = new List<BudgetEntity>();
}

public sealed class PersonEntity
{
    public int PersonId { get; set; }
    public int DepartmentId { get; set; }
    public string Name { get; set; } = "";
    public string Role { get; set; } = "";
    public DepartmentEntity Department { get; set; } = null!;
    public ICollection<RequestEntity> SubmittedRequests { get; } = new List<RequestEntity>();
    public ICollection<RequestEntity> PaidRequests { get; } = new List<RequestEntity>();
    public ICollection<RequestHistoryEntity> HistoryEntries { get; } = new List<RequestHistoryEntity>();
}

public sealed class BudgetEntity
{
    public int BudgetId { get; set; }
    public int DepartmentId { get; set; }
    public short FiscalYear { get; set; }
    public decimal Allocation { get; set; }
    public DepartmentEntity Department { get; set; } = null!;
    public ICollection<RequestEntity> Requests { get; } = new List<RequestEntity>();
    public ICollection<PaymentEntity> Payments { get; } = new List<PaymentEntity>();
    public ICollection<BudgetTransferEntity> OutgoingTransfers { get; } = new List<BudgetTransferEntity>();
    public ICollection<BudgetTransferEntity> IncomingTransfers { get; } = new List<BudgetTransferEntity>();
}

public sealed class RequestEntity
{
    public int RequestId { get; set; }
    public int BudgetId { get; set; }
    public int OwnerPersonId { get; set; }
    public string Title { get; set; } = "";
    public string Purpose { get; set; } = "";
    public string Category { get; set; } = "";
    public decimal Amount { get; set; }
    public DateTimeOffset SubmittedAt { get; set; }
    public string Status { get; set; } = "Pending";
    public DateTimeOffset? PaidAt { get; set; }
    public int? PaidByPersonId { get; set; }
    public BudgetEntity Budget { get; set; } = null!;
    public PersonEntity Owner { get; set; } = null!;
    public PersonEntity? PaidBy { get; set; }
    public ICollection<RequestHistoryEntity> History { get; } = new List<RequestHistoryEntity>();
    public PaymentEntity? Payment { get; set; }
}

public sealed class RequestHistoryEntity
{
    public int HistoryId { get; set; }
    public int RequestId { get; set; }
    public int ActorPersonId { get; set; }
    public string Status { get; set; } = "";
    public DateTimeOffset HappenedAt { get; set; }
    public string Comment { get; set; } = "";
    public RequestEntity Request { get; set; } = null!;
    public PersonEntity Actor { get; set; } = null!;
}

public sealed class PaymentEntity
{
    public int PaymentId { get; set; }
    public int BudgetId { get; set; }
    public DateOnly TransactionDate { get; set; }
    public string Description { get; set; } = "";
    public decimal Amount { get; set; }
    public int? RequestId { get; set; }
    public BudgetEntity Budget { get; set; } = null!;
    public RequestEntity? Request { get; set; }
}

public sealed class BudgetTransferEntity
{
    public int TransferId { get; set; }
    public short FiscalYear { get; set; }
    public int SourceBudgetId { get; set; }
    public int DestinationBudgetId { get; set; }
    public decimal Amount { get; set; }
    public string Reason { get; set; } = "";
    public DateTimeOffset OccurredAt { get; set; }
    public BudgetEntity SourceBudget { get; set; } = null!;
    public BudgetEntity DestinationBudget { get; set; } = null!;
}
