using Microsoft.EntityFrameworkCore;
using Task4.Models;

namespace Task4.Data;

public class ApplicationDbContext : DbContext
{
    public ApplicationDbContext(DbContextOptions<ApplicationDbContext> options)
        : base(options)
    {
    }

    public DbSet<ApplicationUser> Users => Set<ApplicationUser>();

    protected override void OnModelCreating(ModelBuilder builder)
    {
        base.OnModelCreating(builder);

        builder.Entity<ApplicationUser>(user =>
        {
            user.ToTable("Users");
            user.HasKey(item => item.Id);

            user.Property(item => item.Name)
                .HasMaxLength(100);

            user.Property(item => item.Email)
                .HasMaxLength(256)
                .UseCollation("NOCASE");

            user.HasIndex(item => item.Email)
                .HasDatabaseName("EmailIndex")
                .IsUnique();
        });
    }
}
