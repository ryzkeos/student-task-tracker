using Microsoft.EntityFrameworkCore;
using StudentTaskTracker.Domain;

namespace StudentTaskTracker.Data;

public class AppDbContext(DbContextOptions<AppDbContext> options) : DbContext(options)
{
    public DbSet<AppUser> Users => Set<AppUser>();
    public DbSet<UserProfile> Profiles => Set<UserProfile>();
    public DbSet<AcademicProgram> Programs => Set<AcademicProgram>();
    public DbSet<Section> Sections => Set<Section>();
    public DbSet<Term> Terms => Set<Term>();
    public DbSet<Subject> Subjects => Set<Subject>();
    public DbSet<ClassMeeting> Meetings => Set<ClassMeeting>();
    public DbSet<Enrollment> Enrollments => Set<Enrollment>();
    public DbSet<TeachingLoad> TeachingLoads => Set<TeachingLoad>();
    public DbSet<ClassAssignment> ClassAssignments => Set<ClassAssignment>();
    public DbSet<TaskItem> Tasks => Set<TaskItem>();
    public DbSet<SubtaskItem> Subtasks => Set<SubtaskItem>();
    public DbSet<FileAttachment> FileAttachments => Set<FileAttachment>();
    public DbSet<SchoolEvent> Events => Set<SchoolEvent>();
    public DbSet<ActivityLog> ActivityLogs => Set<ActivityLog>();

    protected override void OnModelCreating(ModelBuilder b)
    {
        b.Entity<AppUser>(e =>
        {
            e.HasIndex(x => x.Email).IsUnique();
            e.Property(x => x.Email).HasMaxLength(254);
            e.Property(x => x.FirstName).HasMaxLength(60);
            e.Property(x => x.MiddleName).HasMaxLength(60);
            e.Property(x => x.LastName).HasMaxLength(60);
            e.Property(x => x.Role).HasConversion<string>().HasMaxLength(16);
            e.HasOne(x => x.Profile).WithOne(x => x.User).HasForeignKey<UserProfile>(x => x.UserId).OnDelete(DeleteBehavior.Cascade);
        });

        b.Entity<UserProfile>(e =>
        {
            e.HasKey(x => x.UserId);
            e.HasIndex(x => x.SchoolNumber);
            e.Property(x => x.SchoolNumber).HasMaxLength(30);
            e.Property(x => x.Phone).HasMaxLength(30);
            e.Property(x => x.Department).HasMaxLength(80);
            e.Property(x => x.AvatarFileName).HasMaxLength(64);
            e.Property(x => x.AvatarOriginalName).HasMaxLength(120);
            e.HasOne(x => x.Program).WithMany().HasForeignKey(x => x.ProgramId).OnDelete(DeleteBehavior.SetNull);
            e.HasOne(x => x.Section).WithMany().HasForeignKey(x => x.SectionId).OnDelete(DeleteBehavior.SetNull);
        });

        b.Entity<AcademicProgram>(e =>
        {
            e.HasIndex(x => x.Code).IsUnique();
            e.Property(x => x.Code).HasMaxLength(20);
            e.Property(x => x.Name).HasMaxLength(120);
        });

        b.Entity<Section>(e =>
        {
            e.Property(x => x.Name).HasMaxLength(40);
            e.HasIndex(x => new { x.ProgramId, x.YearLevel, x.Name }).IsUnique();
            e.HasOne(x => x.Program).WithMany().HasForeignKey(x => x.ProgramId).OnDelete(DeleteBehavior.Restrict);
        });

        b.Entity<Term>(e => e.Property(x => x.Name).HasMaxLength(60));

        b.Entity<Subject>(e =>
        {
            e.Property(x => x.Code).HasMaxLength(20);
            e.Property(x => x.Name).HasMaxLength(120);
            e.Property(x => x.Color).HasMaxLength(7);
            e.Property(x => x.Description).HasMaxLength(500);
            e.HasIndex(x => new { x.TermId, x.Code }).IsUnique();
            e.HasOne(x => x.Term).WithMany().HasForeignKey(x => x.TermId).OnDelete(DeleteBehavior.Restrict);
            e.HasOne(x => x.Teacher).WithMany().HasForeignKey(x => x.TeacherId).OnDelete(DeleteBehavior.SetNull);
            e.HasOne(x => x.Program).WithMany().HasForeignKey(x => x.ProgramId).OnDelete(DeleteBehavior.SetNull);
        });

        b.Entity<ClassMeeting>(e =>
        {
            e.Property(x => x.Day).HasConversion<string>().HasMaxLength(12);
            e.Property(x => x.Room).HasMaxLength(40);
            e.HasOne(x => x.Section).WithMany().HasForeignKey(x => x.SectionId).OnDelete(DeleteBehavior.SetNull);
            e.HasOne(x => x.Subject).WithMany(x => x.Meetings).HasForeignKey(x => x.SubjectId).OnDelete(DeleteBehavior.Cascade);
        });

        b.Entity<Enrollment>(e =>
        {
            e.HasIndex(x => new { x.StudentId, x.SubjectId }).IsUnique();
            e.HasOne(x => x.Student).WithMany().HasForeignKey(x => x.StudentId).OnDelete(DeleteBehavior.Cascade);
            e.HasOne(x => x.Subject).WithMany(x => x.Enrollments).HasForeignKey(x => x.SubjectId).OnDelete(DeleteBehavior.Cascade);
        });

        b.Entity<TeachingLoad>(e =>
        {
            e.HasIndex(x => new { x.TeacherId, x.SubjectId, x.SectionId }).IsUnique();
            e.HasIndex(x => new { x.SubjectId, x.SectionId });
            e.HasOne(x => x.Teacher).WithMany().HasForeignKey(x => x.TeacherId).OnDelete(DeleteBehavior.Cascade);
            e.HasOne(x => x.Subject).WithMany().HasForeignKey(x => x.SubjectId).OnDelete(DeleteBehavior.Cascade);
            e.HasOne(x => x.Section).WithMany().HasForeignKey(x => x.SectionId).OnDelete(DeleteBehavior.Cascade);
        });

        b.Entity<ClassAssignment>(e =>
        {
            e.Property(x => x.Origin).HasConversion<string>().HasMaxLength(16);
            e.Property(x => x.Audience).HasConversion<string>().HasMaxLength(16);
            e.HasOne(x => x.Section).WithMany().HasForeignKey(x => x.SectionId).OnDelete(DeleteBehavior.SetNull);
            e.HasOne(x => x.TargetUser).WithMany().HasForeignKey(x => x.TargetUserId).OnDelete(DeleteBehavior.SetNull);
            e.Property(x => x.Title).HasMaxLength(160);
            e.Property(x => x.Description).HasMaxLength(2000);
            e.Property(x => x.LinkUrl).HasMaxLength(500);
            e.Property(x => x.Type).HasConversion<string>().HasMaxLength(16);
            e.Property(x => x.Priority).HasConversion<string>().HasMaxLength(16);
            e.HasIndex(x => x.SubjectId);
            e.HasOne(x => x.Subject).WithMany().HasForeignKey(x => x.SubjectId).OnDelete(DeleteBehavior.Cascade);
            e.HasOne(x => x.AssignedBy).WithMany().HasForeignKey(x => x.AssignedById).OnDelete(DeleteBehavior.SetNull);
        });

        b.Entity<TaskItem>(e =>
        {
            e.HasOne(x => x.ClassAssignment).WithMany().HasForeignKey(x => x.ClassAssignmentId).OnDelete(DeleteBehavior.SetNull);
            e.Property(x => x.Origin).HasConversion<string>().HasMaxLength(16);
            e.Property(x => x.Notes).HasMaxLength(1000);
            e.Property(x => x.Title).HasMaxLength(160);
            e.Property(x => x.Description).HasMaxLength(2000);
            e.Property(x => x.LinkUrl).HasMaxLength(500);
            e.Property(x => x.Type).HasConversion<string>().HasMaxLength(16);
            e.Property(x => x.Priority).HasConversion<string>().HasMaxLength(16);
            e.Property(x => x.Status).HasConversion<string>().HasMaxLength(16);
            e.HasIndex(x => new { x.OwnerId, x.Status });
            e.HasIndex(x => new { x.OwnerId, x.DueAtUtc });
            e.HasOne(x => x.Owner).WithMany().HasForeignKey(x => x.OwnerId).OnDelete(DeleteBehavior.Cascade);
            e.HasOne(x => x.Subject).WithMany().HasForeignKey(x => x.SubjectId).OnDelete(DeleteBehavior.SetNull);
            e.HasOne(x => x.AssignedBy).WithMany().HasForeignKey(x => x.AssignedById).OnDelete(DeleteBehavior.SetNull);
        });

        b.Entity<SubtaskItem>(e =>
        {
            e.Property(x => x.Title).HasMaxLength(160);
            e.HasOne(x => x.Task).WithMany(x => x.Subtasks).HasForeignKey(x => x.TaskId).OnDelete(DeleteBehavior.Cascade);
        });

        b.Entity<FileAttachment>(e =>
        {
            e.Property(x => x.StoredName).HasMaxLength(64);
            e.Property(x => x.OriginalName).HasMaxLength(120);
            e.HasIndex(x => x.ClassAssignmentId);
            e.HasIndex(x => x.TaskId);
            e.HasOne(x => x.ClassAssignment).WithMany(x => x.Attachments).HasForeignKey(x => x.ClassAssignmentId).OnDelete(DeleteBehavior.Cascade);
            e.HasOne(x => x.Task).WithMany(x => x.Attachments).HasForeignKey(x => x.TaskId).OnDelete(DeleteBehavior.Cascade);
            e.HasOne(x => x.UploadedBy).WithMany().HasForeignKey(x => x.UploadedById).OnDelete(DeleteBehavior.SetNull);
        });

        b.Entity<SchoolEvent>(e =>
        {
            e.Property(x => x.Title).HasMaxLength(160);
            e.Property(x => x.Description).HasMaxLength(1000);
            e.Property(x => x.Location).HasMaxLength(120);
            e.HasIndex(x => x.StartsAtUtc);
            e.HasOne(x => x.CreatedBy).WithMany().HasForeignKey(x => x.CreatedById).OnDelete(DeleteBehavior.SetNull);
        });

        b.Entity<ActivityLog>(e =>
        {
            e.Property(x => x.Action).HasMaxLength(60);
            e.Property(x => x.EntityType).HasMaxLength(40);
            e.Property(x => x.Details).HasMaxLength(500);
            e.HasIndex(x => x.CreatedAtUtc);
            e.HasOne(x => x.User).WithMany().HasForeignKey(x => x.UserId).OnDelete(DeleteBehavior.SetNull);
        });
    }
}
