using Microsoft.EntityFrameworkCore;
using TriviaGame.Application.Common.Interfaces;
using TriviaGame.Domain.Entities;

namespace TriviaGame.Infrastructure.Persistence;

public class TriviaDbContext(DbContextOptions<TriviaDbContext> options)
    : DbContext(options), ITriviaDbContext
{
    public DbSet<Category> Categories => Set<Category>();
    public DbSet<Question> Questions => Set<Question>();
    public DbSet<AnswerOption> AnswerOptions => Set<AnswerOption>();
    public DbSet<GameConfiguration> GameConfigurations => Set<GameConfiguration>();
    public DbSet<RoundPrize> RoundPrizes => Set<RoundPrize>();
    public DbSet<Game> Games => Set<Game>();
    public DbSet<GameRound> GameRounds => Set<GameRound>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.Entity<Category>(e =>
        {
            e.ToTable("Categories");
            e.Property(c => c.Name).HasMaxLength(100).IsRequired();
            e.Property(c => c.Description).HasMaxLength(300);
            e.HasIndex(c => c.DifficultyLevel).IsUnique();
        });

        modelBuilder.Entity<Question>(e =>
        {
            e.ToTable("Questions");
            e.Property(q => q.Text).HasMaxLength(500).IsRequired();
            e.HasOne(q => q.Category)
                .WithMany(c => c.Questions)
                .HasForeignKey(q => q.CategoryId)
                .OnDelete(DeleteBehavior.Restrict);
        });

        modelBuilder.Entity<AnswerOption>(e =>
        {
            e.ToTable("AnswerOptions");
            e.Property(o => o.Text).HasMaxLength(300).IsRequired();
            e.HasIndex(o => new { o.QuestionId, o.OrderIndex }).IsUnique();
            e.HasOne(o => o.Question)
                .WithMany(q => q.Options)
                .HasForeignKey(o => o.QuestionId)
                .OnDelete(DeleteBehavior.Cascade);
        });

        modelBuilder.Entity<GameConfiguration>(e =>
        {
            e.ToTable("GameConfigurations");
            e.Property(c => c.Name).HasMaxLength(100).IsRequired();
        });

        modelBuilder.Entity<RoundPrize>(e =>
        {
            e.ToTable("RoundPrizes");
            e.Property(p => p.Prize).HasColumnType("decimal(18,2)");
            e.HasIndex(p => new { p.GameConfigurationId, p.RoundNumber }).IsUnique();
            e.HasOne(p => p.GameConfiguration)
                .WithMany(c => c.RoundPrizes)
                .HasForeignKey(p => p.GameConfigurationId)
                .OnDelete(DeleteBehavior.Cascade);
        });

        modelBuilder.Entity<Game>(e =>
        {
            e.ToTable("Games");
            e.Property(g => g.PlayerName).HasMaxLength(100).IsRequired();
            e.Property(g => g.AccumulatedPrize).HasColumnType("decimal(18,2)");
            e.Property(g => g.FinalPrize).HasColumnType("decimal(18,2)");
            e.Property(g => g.Status).HasConversion<int>();
            e.HasOne(g => g.GameConfiguration)
                .WithMany()
                .HasForeignKey(g => g.GameConfigurationId)
                .OnDelete(DeleteBehavior.Restrict);
        });

        modelBuilder.Entity<GameRound>(e =>
        {
            e.ToTable("GameRounds");
            e.Property(r => r.Prize).HasColumnType("decimal(18,2)");
            e.Property(r => r.Status).HasConversion<int>();
            e.HasIndex(r => new { r.GameId, r.RoundNumber }).IsUnique();
            e.HasOne(r => r.Game)
                .WithMany(g => g.Rounds)
                .HasForeignKey(r => r.GameId)
                .OnDelete(DeleteBehavior.Cascade);
            e.HasOne(r => r.Question)
                .WithMany()
                .HasForeignKey(r => r.QuestionId)
                .OnDelete(DeleteBehavior.Restrict);
            e.HasOne(r => r.SelectedOption)
                .WithMany()
                .HasForeignKey(r => r.SelectedOptionId)
                .OnDelete(DeleteBehavior.Restrict);
        });
    }
}
