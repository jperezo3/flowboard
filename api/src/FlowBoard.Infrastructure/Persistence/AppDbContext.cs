using FlowBoard.Domain;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Design;

namespace FlowBoard.Infrastructure.Persistence;

public sealed class AppDbContext(DbContextOptions<AppDbContext> options) : DbContext(options)
{
    public DbSet<User> Users => Set<User>();

    public DbSet<Board> Boards => Set<Board>();

    public DbSet<BoardMember> BoardMembers => Set<BoardMember>();

    public DbSet<Column> Columns => Set<Column>();

    public DbSet<Card> Cards => Set<Card>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.Entity<User>(b =>
        {
            b.ToTable("Users");
            b.HasKey(u => u.Id);
            b.Property(u => u.Id).ValueGeneratedNever();
            b.Property(u => u.Name).HasMaxLength(User.NameMaxLength).IsRequired();
            b.Property(u => u.Email).HasMaxLength(User.EmailMaxLength).IsRequired();
            b.HasIndex(u => u.Email).IsUnique();
            b.Property(u => u.PasswordHash).IsRequired();
        });

        modelBuilder.Entity<Board>(b =>
        {
            b.ToTable("Boards");
            b.HasKey(x => x.Id);
            b.Property(x => x.Id).ValueGeneratedNever();
            b.Property(x => x.Name).HasMaxLength(Board.NameMaxLength).IsRequired();
            b.HasOne<User>().WithMany().HasForeignKey(x => x.OwnerId).OnDelete(DeleteBehavior.Restrict);
            b.HasMany(x => x.Members).WithOne().HasForeignKey(m => m.BoardId).OnDelete(DeleteBehavior.Cascade);
            b.HasMany(x => x.Columns).WithOne().HasForeignKey(c => c.BoardId).OnDelete(DeleteBehavior.Cascade);
        });

        modelBuilder.Entity<BoardMember>(b =>
        {
            b.ToTable("BoardMembers");
            b.HasKey(m => new { m.BoardId, m.UserId });
            b.HasOne<User>().WithMany().HasForeignKey(m => m.UserId).OnDelete(DeleteBehavior.Cascade);
            b.HasIndex(m => m.UserId);
        });

        modelBuilder.Entity<Column>(b =>
        {
            b.ToTable("Columns");
            b.HasKey(c => c.Id);
            b.Property(c => c.Id).ValueGeneratedNever();
            b.Property(c => c.Name).HasMaxLength(Column.NameMaxLength).IsRequired();
            b.Property(c => c.Version).IsRowVersion(); // Npgsql maps a uint row version to xmin.
            b.HasIndex(c => new { c.BoardId, c.Position });
            b.HasMany(c => c.Cards).WithOne().HasForeignKey(c => c.ColumnId).OnDelete(DeleteBehavior.Cascade);
        });

        modelBuilder.Entity<Card>(b =>
        {
            b.ToTable("Cards");
            b.HasKey(c => c.Id);
            b.Property(c => c.Id).ValueGeneratedNever();
            b.Property(c => c.Title).HasMaxLength(Card.TitleMaxLength).IsRequired();
            b.Property(c => c.Description).HasMaxLength(Card.DescriptionMaxLength);
            b.Property(c => c.Version).IsRowVersion();
            b.HasIndex(c => new { c.ColumnId, c.Position });
            b.HasOne<User>().WithMany().HasForeignKey(c => c.CreatedById).OnDelete(DeleteBehavior.SetNull);
        });
    }
}

/// <summary>Lets <c>dotnet ef</c> create migrations without starting the API or reaching a database.</summary>
public sealed class DesignTimeDbContextFactory : IDesignTimeDbContextFactory<AppDbContext>
{
    public AppDbContext CreateDbContext(string[] args) => new(
        new DbContextOptionsBuilder<AppDbContext>()
            .UseNpgsql("Host=localhost;Database=flowboard;Username=postgres;Password=postgres")
            .Options);
}
