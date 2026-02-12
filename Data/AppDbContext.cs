using Microsoft.EntityFrameworkCore;
using MatchPlatformApi.Models;

namespace MatchPlatformApi.Data;

public class AppDbContext : DbContext
{
    public AppDbContext(DbContextOptions<AppDbContext> options) : base(options)
    {
    }

    public DbSet<User> Users { get; set; }
    public DbSet<Match> Matches { get; set; }
    public DbSet<Participant> Participants { get; set; }
    public DbSet<Merchant> Merchants { get; set; }
    public DbSet<Group> Groups { get; set; }
    public DbSet<GroupMember> GroupMembers { get; set; }
    public DbSet<GroupPaymentRecord> GroupPaymentRecords { get; set; }
    public DbSet<GroupInviteLink> GroupInviteLinks { get; set; }
    public DbSet<ScoreRecord> ScoreRecords { get; set; }

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        base.OnModelCreating(modelBuilder);

        modelBuilder.Entity<User>(entity =>
        {
            entity.HasKey(e => e.Id);
            entity.Property(e => e.LineId).IsRequired().HasMaxLength(50);
            entity.Property(e => e.LineName).HasMaxLength(100);
            entity.Property(e => e.Name).HasMaxLength(100);
            entity.Property(e => e.Phone).HasMaxLength(20);
            entity.Property(e => e.Email).HasMaxLength(255);
            entity.HasIndex(e => e.LineId).IsUnique();
        });

        modelBuilder.Entity<Match>(entity =>
        {
            entity.HasKey(e => e.Id);
            entity.Property(e => e.Name).IsRequired().HasMaxLength(100);
            entity.Property(e => e.Court).IsRequired().HasMaxLength(100);
            entity.Property(e => e.Area).IsRequired().HasConversion<int>();
            entity.Property(e => e.Address).IsRequired().HasMaxLength(255);
            entity.Property(e => e.DateTime).IsRequired();
            entity.Property(e => e.EndDateTime).IsRequired();
            entity.Property(e => e.Price).IsRequired();
            entity.Property(e => e.Unit).IsRequired().HasConversion<int>();
            entity.Property(e => e.RequiredPeople);
            entity.Property(e => e.MaxGrade);
            entity.Property(e => e.MinGrade);
            entity.Property(e => e.Remark).HasMaxLength(500);
            entity.Property(e => e.GuestPlayerJoinBeforeStartMinutes);
            entity.Property(e => e.IsGuestPlayerAllowed);
            entity.Property(e => e.IsScoreRecordEnabled);

            // 與 Group 的關聯（可選）
            entity.HasOne(e => e.Group)
                .WithMany()
                .HasForeignKey(e => e.GroupId)
                .OnDelete(DeleteBehavior.SetNull);
        });

        modelBuilder.Entity<Participant>(entity =>
        {
            entity.HasKey(e => e.Id);
            entity.Property(e => e.MatchId).IsRequired();
            entity.Property(e => e.UserId).IsRequired();
            entity.Property(e => e.Role).IsRequired().HasConversion<int>();

            entity.HasOne(e => e.Match)
                .WithMany(m => m.Participants)
                .HasForeignKey(e => e.MatchId)
                .OnDelete(DeleteBehavior.Cascade);

            entity.HasOne(e => e.User)
                .WithMany()
                .HasForeignKey(e => e.UserId)
                .OnDelete(DeleteBehavior.Cascade);

            entity.HasIndex(e => new { e.MatchId, e.UserId }).IsUnique();
        });

        modelBuilder.Entity<Merchant>(entity =>
        {
            entity.HasKey(e => e.Id);
            entity.Property(e => e.UserId).IsRequired();
            entity.Property(e => e.BusinessName).IsRequired().HasMaxLength(200);
            entity.Property(e => e.Address).IsRequired().HasMaxLength(500);
            entity.Property(e => e.Phone).IsRequired().HasMaxLength(20);
            entity.Property(e => e.StoreImage).HasMaxLength(255);
            entity.Property(e => e.Status).IsRequired().HasConversion<int>();
            entity.Property(e => e.ReviewNote).HasMaxLength(500);

            // 建立一對一關係：一個用戶只能有一個商家檔案
            entity.HasOne(e => e.User)
                .WithOne()
                .HasForeignKey<Merchant>(e => e.UserId)
                .OnDelete(DeleteBehavior.Cascade);

            entity.HasIndex(e => e.UserId).IsUnique();
        });

        // 新增 ScoreRecord 設定
        modelBuilder.Entity<ScoreRecord>(entity =>
        {
            entity.HasKey(e => e.Id);
            entity.Property(e => e.MatchId).IsRequired();

            // List<int> 欄位需用 ValueConverter 儲存為字串
            var intListConverter =
                new Microsoft.EntityFrameworkCore.Storage.ValueConversion.ValueConverter<List<int>, string>(
                    v => v == null ? "" : string.Join(",", v),
                    v => string.IsNullOrEmpty(v)
                        ? new List<int>()
                        : v.Split(new[] { ',' }).Select(x => int.Parse(x)).ToList()
                );
            var intListComparer =
                new Microsoft.EntityFrameworkCore.ChangeTracking.ValueComparer<List<int>>(
                    (c1, c2) => c1 != null && c2 != null && c1.SequenceEqual(c2),
                    c => c != null ? c.Aggregate(0, (a, v) => HashCode.Combine(a, v.GetHashCode())) : 0,
                    c => c != null ? c.ToList() : new List<int>()
                );
            entity.Property(e => e.TeamHomePlayers)
                .HasConversion(intListConverter)
                .Metadata.SetValueComparer(intListComparer);
            entity.Property(e => e.TeamGuestPlayers)
                .HasConversion(intListConverter)
                .Metadata.SetValueComparer(intListComparer);

            entity.HasOne(e => e.Match)
                .WithMany(m => m.ScoreRecords)
                .HasForeignKey(e => e.MatchId)
                .OnDelete(DeleteBehavior.Cascade);

            // 可選：加入索引以提升查詢效能
            entity.HasIndex(e => e.MatchId);
        });

        modelBuilder.Entity<Group>(entity =>
        {
            entity.HasKey(e => e.Id);
            entity.Property(e => e.Name).IsRequired().HasMaxLength(100);
            entity.Property(e => e.Sport).IsRequired().HasConversion<int>();
            entity.Property(e => e.Description).HasMaxLength(1000);
            entity.Property(e => e.Court).HasMaxLength(100);
            entity.Property(e => e.Address).HasMaxLength(255);
            entity.Property(e => e.Phone).HasMaxLength(20);
            entity.Property(e => e.Email).HasMaxLength(100);
            entity.Property(e => e.WebsiteUrl).HasMaxLength(500);
        });

        modelBuilder.Entity<GroupMember>(entity =>
        {
            entity.HasKey(e => e.Id);
            entity.Property(e => e.GroupId).IsRequired();
            entity.Property(e => e.UserId).IsRequired();
            entity.Property(e => e.Role).IsRequired().HasConversion<int>();

            entity.HasOne(e => e.Group)
                .WithMany()
                .HasForeignKey(e => e.GroupId)
                .OnDelete(DeleteBehavior.Cascade);

            entity.HasOne(e => e.User)
                .WithMany()
                .HasForeignKey(e => e.UserId)
                .OnDelete(DeleteBehavior.Cascade);

            // 確保同一個使用者不會在同一個球團中重複
            entity.HasIndex(e => new { e.GroupId, e.UserId }).IsUnique();
        });

        modelBuilder.Entity<GroupPaymentRecord>(entity =>
        {
            entity.HasKey(e => e.Id);
            entity.Property(e => e.GroupId).IsRequired();
            entity.Property(e => e.UserId).IsRequired();
            entity.Property(e => e.PaymentType).IsRequired().HasConversion<int>();
            entity.Property(e => e.Amount).IsRequired();
            entity.Property(e => e.Remark).HasMaxLength(500);
            entity.Property(e => e.PaymentDate);
            entity.Property(e => e.CreatedAt).IsRequired();
            entity.Property(e => e.UpdatedAt).IsRequired();

            entity.HasOne(e => e.Group)
                .WithMany()
                .HasForeignKey(e => e.GroupId)
                .OnDelete(DeleteBehavior.Cascade);

            entity.HasOne(e => e.User)
                .WithMany()
                .HasForeignKey(e => e.UserId)
                .OnDelete(DeleteBehavior.Restrict);

            entity.HasIndex(e => new { e.GroupId, e.UserId, e.PaymentDate })
                .HasDatabaseName("IX_GroupPaymentRecords_GroupId_UserId_PaymentDate");
        });

        modelBuilder.Entity<GroupInviteLink>(entity =>
        {
            entity.HasKey(e => e.Id);
            entity.Property(e => e.GroupId).IsRequired();
            entity.Property(e => e.Code).IsRequired().HasMaxLength(8);
            entity.Property(e => e.ExpiresAt).IsRequired();
            entity.Property(e => e.UsedCount).IsRequired();
            entity.Property(e => e.IsActive).IsRequired();
            entity.Property(e => e.CreatedByUserId).IsRequired();
            entity.Property(e => e.Note).HasMaxLength(200);

            entity.HasOne(e => e.Group)
                .WithMany()
                .HasForeignKey(e => e.GroupId)
                .OnDelete(DeleteBehavior.Cascade);

            entity.HasOne(e => e.CreatedByUser)
                .WithMany()
                .HasForeignKey(e => e.CreatedByUserId)
                .OnDelete(DeleteBehavior.Restrict);

            entity.HasIndex(e => e.Code).IsUnique();
            entity.HasIndex(e => e.GroupId);
        });

        // 統一設定所有 DateTime 欄位為 datetime2
        var dateTimeProperties = modelBuilder.Model.GetEntityTypes()
            .SelectMany(t => t.GetProperties())
            .Where(p => p.ClrType == typeof(DateTime) || p.ClrType == typeof(DateTime?));

        foreach (var property in dateTimeProperties)
        {
            property.SetColumnType("datetime2");
        }
    }

    public override int SaveChanges()
    {
        UpdateTimestamps();
        return base.SaveChanges();
    }

    public override async Task<int> SaveChangesAsync(CancellationToken cancellationToken = default)
    {
        UpdateTimestamps();
        return await base.SaveChangesAsync(cancellationToken);
    }

    private void UpdateTimestamps()
    {
        var entries = ChangeTracker.Entries()
            .Where(e => e.Entity is User
                     || e.Entity is Match
                     || e.Entity is Participant
                     || e.Entity is Merchant
                     || e.Entity is Group
                     || e.Entity is GroupMember
                     || e.Entity is GroupPaymentRecord
                     || e.Entity is ScoreRecord)
            .Where(e => e.State == EntityState.Added || e.State == EntityState.Modified);

        foreach (var entry in entries)
        {
            if (entry.State == EntityState.Added)
            {
                entry.Property("CreatedAt").CurrentValue = DateTime.UtcNow;
                entry.Property("UpdatedAt").CurrentValue = DateTime.UtcNow;
            }
            else if (entry.State == EntityState.Modified)
            {
                entry.Property("UpdatedAt").CurrentValue = DateTime.UtcNow;
            }
        }
    }
}