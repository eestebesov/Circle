using Circle.Core.Models;
using Microsoft.EntityFrameworkCore;

namespace Circle.Core.Data;

public class CircleDbContext : DbContext
{
    public CircleDbContext(DbContextOptions<CircleDbContext> options) : base(options) { }

    public DbSet<CircleGroup> Groups => Set<CircleGroup>();
    public DbSet<GroupMember> Members => Set<GroupMember>();
    public DbSet<LocalDevice> Devices => Set<LocalDevice>();
    public DbSet<ScheduleEvent> ScheduleEvents => Set<ScheduleEvent>();
    public DbSet<WakeUpConfirmation> WakeUpConfirmations => Set<WakeUpConfirmation>();
    public DbSet<ChatMessage> ChatMessages => Set<ChatMessage>();
    public DbSet<FinanceCategory> FinanceCategories => Set<FinanceCategory>();
    public DbSet<FinanceRecord> FinanceRecords => Set<FinanceRecord>();
    public DbSet<ReceiptQueueItem> ReceiptQueue => Set<ReceiptQueueItem>();
    public DbSet<ShoppingListItem> ShoppingList => Set<ShoppingListItem>();
    public DbSet<ChoreItem> Chores => Set<ChoreItem>();
    public DbSet<SosAlert> SosAlerts => Set<SosAlert>();
    public DbSet<ForwardOutboxEntry> ForwardOutbox => Set<ForwardOutboxEntry>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.Entity<CircleGroup>(e =>
        {
            e.HasKey(x => x.Id);
            e.HasMany(x => x.Members).WithOne(x => x.Group).HasForeignKey(x => x.GroupId);
        });

        modelBuilder.Entity<GroupMember>(e => e.HasKey(x => x.Id));
        modelBuilder.Entity<LocalDevice>(e => e.HasKey(x => x.Id));
        modelBuilder.Entity<ScheduleEvent>(e => e.HasKey(x => x.Id));
        modelBuilder.Entity<WakeUpConfirmation>(e => e.HasKey(x => x.Id));
        modelBuilder.Entity<ChatMessage>(e => e.HasKey(x => x.Id));
        modelBuilder.Entity<FinanceCategory>(e => e.HasKey(x => x.Id));
        modelBuilder.Entity<FinanceRecord>(e => e.HasKey(x => x.Id));
        modelBuilder.Entity<ReceiptQueueItem>(e => e.HasKey(x => x.Id));
        modelBuilder.Entity<ShoppingListItem>(e => e.HasKey(x => x.Id));
        modelBuilder.Entity<ChoreItem>(e => e.HasKey(x => x.Id));
        modelBuilder.Entity<SosAlert>(e => e.HasKey(x => x.Id));
        modelBuilder.Entity<ForwardOutboxEntry>(e => e.HasKey(x => x.Id));
    }
}
