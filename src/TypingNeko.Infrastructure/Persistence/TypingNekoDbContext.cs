using Microsoft.EntityFrameworkCore;
using TypingNeko.Domain.Entities;

namespace TypingNeko.Infrastructure.Persistence;

public sealed class TypingNekoDbContext(DbContextOptions<TypingNekoDbContext> options) : DbContext(options)
{
    public DbSet<Learner> Learners => Set<Learner>();
    public DbSet<HypothesisConnection> HypothesisConnections => Set<HypothesisConnection>();
    public DbSet<HypothesisAnnotation> HypothesisAnnotations => Set<HypothesisAnnotation>();
    public DbSet<VocabularyEntry> VocabularyEntries => Set<VocabularyEntry>();
    public DbSet<PracticeSession> PracticeSessions => Set<PracticeSession>();
    public DbSet<PracticeAttempt> PracticeAttempts => Set<PracticeAttempt>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.Entity<Learner>().HasKey(x => x.Id);
        modelBuilder.Entity<HypothesisConnection>().HasKey(x => x.LearnerId);

        modelBuilder.Entity<HypothesisAnnotation>(entity =>
        {
            entity.HasKey(x => x.Id);
            entity.Property(x => x.Id).ValueGeneratedNever();
            entity.Property(x => x.HighlightText).HasMaxLength(500);
        });

        modelBuilder.Entity<VocabularyEntry>(entity =>
        {
            entity.HasKey(x => x.Id);
            entity.Property(x => x.DisplayText).HasMaxLength(500).IsRequired();
            entity.Property(x => x.NormalizedText).HasMaxLength(500).IsRequired();
            entity.HasIndex(x => new { x.LearnerId, x.NormalizedText }).IsUnique();
        });

        modelBuilder.Entity<PracticeSession>().HasKey(x => x.Id);
        modelBuilder.Entity<PracticeAttempt>().HasKey(x => x.Id);
        modelBuilder.Entity<PracticeAttempt>().Property(x => x.DisplayTextSnapshot).HasMaxLength(500);

        base.OnModelCreating(modelBuilder);
    }
}
