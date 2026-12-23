using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Identity.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore;

namespace MinistryLab.Data;

public sealed class ApplicationUser : IdentityUser<int>
{
    public int? PersonId { get; set; }
    public PersonIdentityReference? Person { get; set; }
}

public sealed class PersonIdentityReference
{
    public int Id { get; set; }
    public string Name { get; set; } = "";
    public string Role { get; set; } = "";
}

public sealed class WorkshopIdentityDbContext(DbContextOptions<WorkshopIdentityDbContext> options)
    : IdentityDbContext<ApplicationUser, IdentityRole<int>, int>(options)
{
    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        base.OnModelCreating(modelBuilder);
        modelBuilder.Entity<PersonIdentityReference>(entity =>
        {
            entity.ToTable("Person", table => table.ExcludeFromMigrations());
            entity.HasKey(person => person.Id);
            entity.Property(person => person.Id).HasColumnName("PersonId");
            entity.Property(person => person.Name).HasMaxLength(150).IsRequired();
            entity.Property(person => person.Role).HasColumnType("varchar(20)").IsRequired();
        });

        modelBuilder.Entity<ApplicationUser>(entity =>
        {
            entity.HasIndex(user => user.PersonId).IsUnique().HasFilter("[PersonId] IS NOT NULL");
            entity.HasOne(user => user.Person).WithOne()
                .HasForeignKey<ApplicationUser>(user => user.PersonId)
                .OnDelete(DeleteBehavior.NoAction);
        });
    }
}
