using Microsoft.EntityFrameworkCore;
using TypingNeko.Domain.Entities;

namespace TypingNeko.Infrastructure.Persistence;

public sealed class TypingNekoDbContext(DbContextOptions<TypingNekoDbContext> options) : DbContext(options)
{
    public DbSet<Learner> Learners => Set<Learner>();
    public DbSet<HypothesisConnection> HypothesisConnections => Set<HypothesisConnection>();
    public DbSet<HypothesisRoom> HypothesisRooms => Set<HypothesisRoom>();
    public DbSet<HypothesisAnnotation> HypothesisAnnotations => Set<HypothesisAnnotation>();
    public DbSet<VocabularyEntry> VocabularyEntries => Set<VocabularyEntry>();
    public DbSet<PracticeSession> PracticeSessions => Set<PracticeSession>();
    public DbSet<PracticeAttempt> PracticeAttempts => Set<PracticeAttempt>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.Entity<Learner>(entity =>
        {
            entity.HasKey(x => x.Id);
            entity.Property(x => x.GoogleSubject).HasMaxLength(255);
            entity.Property(x => x.GoogleEmail).HasMaxLength(320);
            entity.Property(x => x.VocabularyTagsJson);
            entity.HasIndex(x => x.GoogleSubject).IsUnique();
        });
        modelBuilder.Entity<HypothesisConnection>().HasKey(x => x.LearnerId);
        modelBuilder.Entity<HypothesisRoom>(entity =>
        {
            entity.HasKey(x => new { x.LearnerId, x.GroupId });
            entity.Property(x => x.GroupId).HasMaxLength(200).IsRequired();
            entity.Property(x => x.Name).HasMaxLength(200).IsRequired();
            entity.Property(x => x.LastSyncMessage).HasMaxLength(500);
        });

        modelBuilder.Entity<HypothesisAnnotation>(entity =>
        {
            entity.HasKey(x => x.Id);
            entity.Property(x => x.Id).ValueGeneratedNever();
            entity.Property(x => x.GroupId).HasMaxLength(200).IsRequired();
            entity.Property(x => x.HighlightText).HasMaxLength(500);
            entity.Property(x => x.SelectorPrefix).HasMaxLength(500);
            entity.Property(x => x.SelectorSuffix).HasMaxLength(500);
            entity.Property(x => x.ContextStatus).HasConversion<string>().HasMaxLength(20);
            entity.Property(x => x.ContextSentence).HasMaxLength(2000);
        });

        modelBuilder.Entity<VocabularyEntry>(entity =>
        {
            entity.HasKey(x => x.Id);
            entity.Property(x => x.DisplayText).HasMaxLength(500).IsRequired();
            entity.Property(x => x.NormalizedText).HasMaxLength(500).IsRequired();
            entity.Property(x => x.GroupId).HasMaxLength(200).IsRequired();
            entity.HasIndex(x => new { x.LearnerId, x.GroupId, x.NormalizedText }).IsUnique();
        });

        modelBuilder.Entity<PracticeSession>().HasKey(x => x.Id);
        modelBuilder.Entity<PracticeSession>().Property(x => x.GroupId).HasMaxLength(200);
        modelBuilder.Entity<PracticeAttempt>().HasKey(x => x.Id);
        modelBuilder.Entity<PracticeAttempt>().Property(x => x.DisplayTextSnapshot).HasMaxLength(500);

        base.OnModelCreating(modelBuilder);
    }
}
