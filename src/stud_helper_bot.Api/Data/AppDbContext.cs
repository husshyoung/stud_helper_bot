using Microsoft.EntityFrameworkCore;
using stud_helper_bot.Api.Models;

namespace stud_helper_bot.Api.Data;

public class AppDbContext : DbContext
{
  public AppDbContext(DbContextOptions<AppDbContext> options) : base(options)
  {
  }

  public DbSet<Category> Categories => Set<Category>();
  public DbSet<ReferenceInfo> ReferenceInfos => Set<ReferenceInfo>();
  public DbSet<Question> Questions => Set<Question>();

  protected override void OnModelCreating(ModelBuilder modelBuilder)
  {
    base.OnModelCreating(modelBuilder);

    modelBuilder.Entity<Category>(entity =>
    {
      entity.HasKey(c => c.Id);
      entity.Property(c => c.Title)
            .IsRequired()
            .HasMaxLength(200);
    });

    modelBuilder.Entity<ReferenceInfo>(entity =>
    {
      entity.HasKey(r => r.Id);
      entity.Property(r => r.Title)
            .IsRequired()
            .HasMaxLength(300);
      entity.Property(r => r.Content)
            .IsRequired();
      entity.Property(r => r.SourceUrl)
            .HasMaxLength(500);
      entity.Property(r => r.Keywords)
            .HasMaxLength(500);

      entity.HasOne(r => r.Category)
      .WithMany(c => c.ReferenceInfos)
      .HasForeignKey(r => r.CategoryId)
      .OnDelete(DeleteBehavior.Cascade);
    });

    modelBuilder.Entity<Question>(entity =>
    {
      entity.HasKey(q => q.Id);
      entity.Property(q => q.StudentTelegramId)
            .IsRequired();
      entity.Property(q => q.Text)
            .IsRequired();
      entity.Property(q => q.CreatedAt)
            .IsRequired();
    });
  }
}