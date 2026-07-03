using Microsoft.EntityFrameworkCore;

namespace Circle.LinkServer.Data;

public class LinkDbContext(DbContextOptions<LinkDbContext> options) : DbContext(options)
{
    public DbSet<LinkDevice> Devices => Set<LinkDevice>();
    public DbSet<LinkGroup> Groups => Set<LinkGroup>();
    public DbSet<LinkGroupMember> GroupMembers => Set<LinkGroupMember>();
    public DbSet<LinkInvite> Invites => Set<LinkInvite>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.Entity<LinkDevice>(e =>
        {
            e.HasKey(x => x.Id);
            e.HasIndex(x => x.Token).IsUnique();
        });
        modelBuilder.Entity<LinkGroup>(e => e.HasKey(x => x.Id));
        modelBuilder.Entity<LinkGroupMember>(e => e.HasKey(x => x.Id));
        modelBuilder.Entity<LinkInvite>(e =>
        {
            e.HasKey(x => x.Id);
            e.HasIndex(x => x.Token).IsUnique();
        });
    }
}
