using System;
using System.Collections.Generic;
using InnovationHubApi.Modelos;
using Microsoft.EntityFrameworkCore;

namespace InnovationHubApi.Datos;

public partial class InnovationHubContext : DbContext
{
    public InnovationHubContext(DbContextOptions<InnovationHubContext> options)
        : base(options)
    {
    }

    public virtual DbSet<Initiative> Initiatives { get; set; }

    public virtual DbSet<InitiativeMember> InitiativeMembers { get; set; }

    public virtual DbSet<InitiativeTag> InitiativeTags { get; set; }

    public virtual DbSet<Project> Projects { get; set; }

    public virtual DbSet<ProjectTechnology> ProjectTechnologies { get; set; }

    public virtual DbSet<Request> Requests { get; set; }

    public virtual DbSet<Session> Sessions { get; set; }

    public virtual DbSet<Skill> Skills { get; set; }

    public virtual DbSet<User> Users { get; set; }

    public virtual DbSet<UserInterest> UserInterests { get; set; }

    public virtual DbSet<UserSkill> UserSkills { get; set; }

    public virtual DbSet<InitiativeSkill> InitiativeSkills { get; set; }

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.Entity<Initiative>(entity =>
        {
            entity.HasIndex(e => e.TitleKey, "UQ_Initiatives_TitleKey").IsUnique();

            entity.Property(e => e.Beneficiaries)
                .HasMaxLength(150)
                .UseCollation("SQL_Latin1_General_CP1_CI_AS");
            entity.Property(e => e.Category)
                .HasMaxLength(40)
                .UseCollation("SQL_Latin1_General_CP1_CI_AS");
            entity.Property(e => e.CreatedAt).HasPrecision(3);
            entity.Property(e => e.Description)
                .HasMaxLength(1000)
                .UseCollation("SQL_Latin1_General_CP1_CI_AS");
            entity.Property(e => e.Problem)
                .HasMaxLength(500)
                .UseCollation("SQL_Latin1_General_CP1_CI_AS");
            entity.Property(e => e.PublishedAt).HasPrecision(3);
            entity.Property(e => e.Status)
                .HasMaxLength(30)
                .UseCollation("SQL_Latin1_General_CP1_CI_AS");
            entity.Property(e => e.Summary)
                .HasMaxLength(200)
                .UseCollation("SQL_Latin1_General_CP1_CI_AS");
            entity.Property(e => e.Title)
                .HasMaxLength(80)
                .UseCollation("SQL_Latin1_General_CP1_CI_AS");
            entity.Property(e => e.TitleKey)
                .HasMaxLength(80)
                .UseCollation("SQL_Latin1_General_CP1_CI_AS");
            entity.Property(e => e.Type)
                .HasMaxLength(20)
                .UseCollation("SQL_Latin1_General_CP1_CI_AS");
            entity.Property(e => e.UpdatedAt).HasPrecision(3);
            entity.Property(e => e.Visibility)
                .HasMaxLength(20)
                .UseCollation("SQL_Latin1_General_CP1_CI_AS");

            entity.HasOne(d => d.Owner).WithMany(p => p.Initiatives)
                .HasForeignKey(d => d.OwnerId)
                .OnDelete(DeleteBehavior.ClientSetNull)
                .HasConstraintName("FK_Initiatives_Users");

            entity.HasMany(d => d.Skills).WithMany(p => p.Initiatives)
                .UsingEntity<InitiativeSkill>(
                    r => r.HasOne<Skill>().WithMany()
                        .HasForeignKey(e => e.SkillId)
                        .OnDelete(DeleteBehavior.ClientSetNull)
                        .HasConstraintName("FK_InitiativeSkills_Skills"),
                    l => l.HasOne<Initiative>().WithMany()
                        .HasForeignKey(e => e.InitiativeId)
                        .OnDelete(DeleteBehavior.ClientSetNull)
                        .HasConstraintName("FK_InitiativeSkills_Initiatives"),
                    j =>
                    {
                        j.HasKey(e => new { e.InitiativeId, e.SkillId });
                        j.ToTable("InitiativeSkills");
                    });
        });

        modelBuilder.Entity<InitiativeMember>(entity =>
        {
            entity.HasKey(e => new { e.InitiativeId, e.UserId });

            entity.HasIndex(e => new { e.InitiativeId, e.Position }, "UQ_InitiativeMembers_Position").IsUnique();

            entity.Property(e => e.JoinedAt).HasPrecision(3);
            entity.Property(e => e.Role)
                .HasMaxLength(60)
                .UseCollation("SQL_Latin1_General_CP1_CI_AS");

            entity.HasOne(d => d.Initiative).WithMany(p => p.InitiativeMembers)
                .HasForeignKey(d => d.InitiativeId)
                .OnDelete(DeleteBehavior.ClientSetNull)
                .HasConstraintName("FK_InitiativeMembers_Initiatives");

            entity.HasOne(d => d.User).WithMany(p => p.InitiativeMembers)
                .HasForeignKey(d => d.UserId)
                .OnDelete(DeleteBehavior.ClientSetNull)
                .HasConstraintName("FK_InitiativeMembers_Users");
        });

        modelBuilder.Entity<InitiativeTag>(entity =>
        {
            entity.HasKey(e => new { e.InitiativeId, e.Position });

            entity.HasIndex(e => new { e.InitiativeId, e.Value }, "UQ_InitiativeTags_Value").IsUnique();

            entity.Property(e => e.Value)
                .HasMaxLength(20)
                .UseCollation("SQL_Latin1_General_CP1_CI_AS");

            entity.HasOne(d => d.Initiative).WithMany(p => p.InitiativeTags)
                .HasForeignKey(d => d.InitiativeId)
                .OnDelete(DeleteBehavior.ClientSetNull)
                .HasConstraintName("FK_InitiativeTags_Initiatives");
        });

        modelBuilder.Entity<Project>(entity =>
        {
            entity.HasIndex(e => e.InitiativeId, "UQ_Projects_Initiative").IsUnique();

            entity.Property(e => e.CreatedAt).HasPrecision(3);
            entity.Property(e => e.Description)
                .HasMaxLength(2000)
                .UseCollation("SQL_Latin1_General_CP1_CI_AS");
            entity.Property(e => e.Name)
                .HasMaxLength(120)
                .UseCollation("SQL_Latin1_General_CP1_CI_AS");
            entity.Property(e => e.Objective)
                .HasMaxLength(1000)
                .UseCollation("SQL_Latin1_General_CP1_CI_AS");
            entity.Property(e => e.RepositoryUrl)
                .HasMaxLength(500)
                .UseCollation("SQL_Latin1_General_CP1_CI_AS");
            entity.Property(e => e.Status)
                .HasMaxLength(40)
                .UseCollation("SQL_Latin1_General_CP1_CI_AS");
            entity.Property(e => e.UpdatedAt).HasPrecision(3);

            entity.HasOne(d => d.Initiative).WithOne(p => p.Project)
                .HasForeignKey<Project>(d => d.InitiativeId)
                .OnDelete(DeleteBehavior.ClientSetNull)
                .HasConstraintName("FK_Projects_Initiatives");
        });

        modelBuilder.Entity<ProjectTechnology>(entity =>
        {
            entity.HasKey(e => new { e.ProjectId, e.Position });

            entity.Property(e => e.Value)
                .HasMaxLength(60)
                .UseCollation("SQL_Latin1_General_CP1_CI_AS");

            entity.HasOne(d => d.Project).WithMany(p => p.ProjectTechnologies)
                .HasForeignKey(d => d.ProjectId)
                .OnDelete(DeleteBehavior.ClientSetNull)
                .HasConstraintName("FK_ProjectTechnologies_Projects");
        });

        modelBuilder.Entity<Request>(entity =>
        {
            entity.HasIndex(e => new { e.InitiativeId, e.RequesterId }, "UX_Requests_Pending")
                .IsUnique()
                .HasFilter("([Status]=N'Pendiente')")
                .HasFillFactor(100);

            entity.Property(e => e.Availability)
                .HasMaxLength(60)
                .UseCollation("SQL_Latin1_General_CP1_CI_AS");
            entity.Property(e => e.CreatedAt).HasPrecision(3);
            entity.Property(e => e.Message)
                .HasMaxLength(500)
                .UseCollation("SQL_Latin1_General_CP1_CI_AS");
            entity.Property(e => e.ResolvedAt).HasPrecision(3);
            entity.Property(e => e.Role)
                .HasMaxLength(60)
                .UseCollation("SQL_Latin1_General_CP1_CI_AS");
            entity.Property(e => e.Status)
                .HasMaxLength(20)
                .UseCollation("SQL_Latin1_General_CP1_CI_AS");
            entity.Property(e => e.UpdatedAt).HasPrecision(3);

            entity.HasOne(d => d.Initiative).WithMany(p => p.Requests)
                .HasForeignKey(d => d.InitiativeId)
                .OnDelete(DeleteBehavior.ClientSetNull)
                .HasConstraintName("FK_Requests_Initiatives");

            entity.HasOne(d => d.MainSkill).WithMany(p => p.Requests)
                .HasForeignKey(d => d.MainSkillId)
                .OnDelete(DeleteBehavior.ClientSetNull)
                .HasConstraintName("FK_Requests_Skills");

            entity.HasOne(d => d.Requester).WithMany(p => p.Requests)
                .HasForeignKey(d => d.RequesterId)
                .OnDelete(DeleteBehavior.ClientSetNull)
                .HasConstraintName("FK_Requests_Users");
        });

        modelBuilder.Entity<Session>(entity =>
        {
            entity.HasIndex(e => e.ExpiresAt, "IX_Sessions_ExpiresAt").HasFillFactor(100);

            entity.HasIndex(e => e.TokenHash, "UQ_Sessions_TokenHash").IsUnique();

            entity.Property(e => e.ExpiresAt).HasPrecision(3);
            entity.Property(e => e.TokenHash)
                .HasMaxLength(64)
                .IsUnicode(false)
                .IsFixedLength()
                .UseCollation("SQL_Latin1_General_CP1_CI_AS");

            entity.HasOne(d => d.User).WithMany(p => p.Sessions)
                .HasForeignKey(d => d.UserId)
                .OnDelete(DeleteBehavior.ClientSetNull)
                .HasConstraintName("FK_Sessions_Users");
        });

        modelBuilder.Entity<Skill>(entity =>
        {
            entity.HasIndex(e => e.Name, "UQ_Skills_Name").IsUnique();

            entity.Property(e => e.Name)
                .HasMaxLength(120)
                .UseCollation("SQL_Latin1_General_CP1_CI_AS");
        });

        modelBuilder.Entity<User>(entity =>
        {
            entity.HasIndex(e => e.Email, "UQ_Users_Email").IsUnique();

            entity.Property(e => e.Availability)
                .HasMaxLength(100)
                .UseCollation("SQL_Latin1_General_CP1_CI_AS");
            entity.Property(e => e.Career)
                .HasMaxLength(120)
                .UseCollation("SQL_Latin1_General_CP1_CI_AS");
            entity.Property(e => e.CreatedAt).HasPrecision(3);
            entity.Property(e => e.Description)
                .HasMaxLength(1000)
                .UseCollation("SQL_Latin1_General_CP1_CI_AS");
            entity.Property(e => e.Email)
                .HasMaxLength(254)
                .UseCollation("SQL_Latin1_General_CP1_CI_AS");
            entity.Property(e => e.FirstName)
                .HasMaxLength(80)
                .UseCollation("SQL_Latin1_General_CP1_CI_AS");
            entity.Property(e => e.LastName)
                .HasMaxLength(80)
                .UseCollation("SQL_Latin1_General_CP1_CI_AS");
            entity.Property(e => e.MemberType)
                .HasMaxLength(20)
                .UseCollation("SQL_Latin1_General_CP1_CI_AS");
            entity.Property(e => e.PasswordHash)
                .HasMaxLength(255)
                .UseCollation("SQL_Latin1_General_CP1_CI_AS");
            entity.Property(e => e.PortfolioUrl)
                .HasMaxLength(500)
                .UseCollation("SQL_Latin1_General_CP1_CI_AS");
            entity.Property(e => e.SecondLastName)
                .HasMaxLength(80)
                .UseCollation("SQL_Latin1_General_CP1_CI_AS");
            entity.Property(e => e.UpdatedAt).HasPrecision(3);

            entity.HasMany(d => d.Skills).WithMany(p => p.Users)
                .UsingEntity<UserSkill>(
                    r => r.HasOne<Skill>().WithMany()
                        .HasForeignKey(e => e.SkillId)
                        .OnDelete(DeleteBehavior.ClientSetNull)
                        .HasConstraintName("FK_UserSkills_Skills"),
                    l => l.HasOne<User>().WithMany()
                        .HasForeignKey(e => e.UserId)
                        .OnDelete(DeleteBehavior.ClientSetNull)
                        .HasConstraintName("FK_UserSkills_Users"),
                    j =>
                    {
                        j.HasKey(e => new { e.UserId, e.SkillId });
                        j.ToTable("UserSkills");
                    });
        });

        modelBuilder.Entity<UserInterest>(entity =>
        {
            entity.HasKey(e => new { e.UserId, e.Position });

            entity.Property(e => e.Value)
                .HasMaxLength(100)
                .UseCollation("SQL_Latin1_General_CP1_CI_AS");

            entity.HasOne(d => d.User).WithMany(p => p.UserInterests)
                .HasForeignKey(d => d.UserId)
                .OnDelete(DeleteBehavior.ClientSetNull)
                .HasConstraintName("FK_UserInterests_Users");
        });

        OnModelCreatingPartial(modelBuilder);
    }

    partial void OnModelCreatingPartial(ModelBuilder modelBuilder);
}
