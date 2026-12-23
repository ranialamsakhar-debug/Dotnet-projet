using System;
using System.Collections.Generic;
using Microsoft.EntityFrameworkCore;

namespace WebApplication8.Models;

public partial class ConferencesContext : DbContext
{
    public ConferencesContext()
    {
    }

    public ConferencesContext(DbContextOptions<ConferencesContext> options)
        : base(options)
    {
    }

    public virtual DbSet<AspNetRole> AspNetRoles { get; set; }

    public virtual DbSet<AspNetRoleClaim> AspNetRoleClaims { get; set; }

    public virtual DbSet<AspNetUser> AspNetUsers { get; set; }

    public virtual DbSet<AspNetUserClaim> AspNetUserClaims { get; set; }

    public virtual DbSet<AspNetUserLogin> AspNetUserLogins { get; set; }

    public virtual DbSet<AspNetUserToken> AspNetUserTokens { get; set; }

    public virtual DbSet<Attestation> Attestations { get; set; }

    public virtual DbSet<Conference> Conferences { get; set; }

    public virtual DbSet<Inscription> Inscriptions { get; set; }

    public virtual DbSet<Intervenant> Intervenants { get; set; }

    public virtual DbSet<Salle> Salles { get; set; }

    public virtual DbSet<Session> Sessions { get; set; }

   

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.Entity<AspNetRole>(entity =>
        {
            entity.HasKey(e => e.Id).HasName("PK__AspNetRo__3214EC073D9BD922");

            entity.Property(e => e.Name).HasMaxLength(256);
            entity.Property(e => e.NormalizedName).HasMaxLength(256);
        });

        modelBuilder.Entity<AspNetRoleClaim>(entity =>
        {
            entity.HasKey(e => e.Id).HasName("PK__AspNetRo__3214EC0759DF8B52");

            entity.Property(e => e.RoleId).HasMaxLength(450);

            entity.HasOne(d => d.Role).WithMany(p => p.AspNetRoleClaims)
                .HasForeignKey(d => d.RoleId)
                .HasConstraintName("FK__AspNetRol__RoleI__4E88ABD4");
        });

        modelBuilder.Entity<AspNetUser>(entity =>
        {
            entity.HasKey(e => e.Id).HasName("PK__AspNetUs__3214EC078B6EE124");

            entity.Property(e => e.Email).HasMaxLength(256);
            entity.Property(e => e.Nom).HasMaxLength(50);
            entity.Property(e => e.NormalizedEmail).HasMaxLength(256);
            entity.Property(e => e.NormalizedUserName).HasMaxLength(256);
            entity.Property(e => e.Prenom).HasMaxLength(50);
            entity.Property(e => e.UserName).HasMaxLength(256);

            entity.HasMany(d => d.Roles).WithMany(p => p.Users)
                .UsingEntity<Dictionary<string, object>>(
                    "AspNetUserRole",
                    r => r.HasOne<AspNetRole>().WithMany()
                        .HasForeignKey("RoleId")
                        .HasConstraintName("FK__AspNetUse__RoleI__5812160E"),
                    l => l.HasOne<AspNetUser>().WithMany()
                        .HasForeignKey("UserId")
                        .HasConstraintName("FK__AspNetUse__UserI__571DF1D5"),
                    j =>
                    {
                        j.HasKey("UserId", "RoleId").HasName("PK__AspNetUs__AF2760ADB69EAB50");
                        j.ToTable("AspNetUserRoles");
                    });
        });

        modelBuilder.Entity<AspNetUserClaim>(entity =>
        {
            entity.HasKey(e => e.Id).HasName("PK__AspNetUs__3214EC070C7E9E35");

            entity.Property(e => e.UserId).HasMaxLength(450);

            entity.HasOne(d => d.User).WithMany(p => p.AspNetUserClaims)
                .HasForeignKey(d => d.UserId)
                .HasConstraintName("FK__AspNetUse__UserI__5165187F");
        });

        modelBuilder.Entity<AspNetUserLogin>(entity =>
        {
            entity.HasKey(e => new { e.LoginProvider, e.ProviderKey }).HasName("PK__AspNetUs__2B2C5B529B559D99");

            entity.Property(e => e.LoginProvider).HasMaxLength(128);
            entity.Property(e => e.ProviderKey).HasMaxLength(128);
            entity.Property(e => e.UserId).HasMaxLength(450);

            entity.HasOne(d => d.User).WithMany(p => p.AspNetUserLogins)
                .HasForeignKey(d => d.UserId)
                .HasConstraintName("FK__AspNetUse__UserI__5441852A");
        });

        modelBuilder.Entity<AspNetUserToken>(entity =>
        {
            entity.HasKey(e => new { e.UserId, e.LoginProvider, e.Name }).HasName("PK__AspNetUs__8CC4984110B4F30B");

            entity.Property(e => e.LoginProvider).HasMaxLength(128);
            entity.Property(e => e.Name).HasMaxLength(128);

            entity.HasOne(d => d.User).WithMany(p => p.AspNetUserTokens)
                .HasForeignKey(d => d.UserId)
                .HasConstraintName("FK__AspNetUse__UserI__5AEE82B9");
        });

        modelBuilder.Entity<Attestation>(entity =>
        {
            entity.HasKey(e => e.Id).HasName("PK__Attestat__3214EC07F0955220");

            entity.HasIndex(e => e.InscriptionId, "UQ__Attestat__3332B677063A45FE").IsUnique();

            entity.HasIndex(e => e.Numero, "UQ__Attestat__7E532BC6F34D6730").IsUnique();

            entity.Property(e => e.Numero).HasMaxLength(30);

            entity.HasOne(d => d.Inscription).WithOne(p => p.Attestation)
                .HasForeignKey<Attestation>(d => d.InscriptionId)
                .HasConstraintName("FK__Attestati__Inscr__76969D2E");
        });

        modelBuilder.Entity<Conference>(entity =>
        {
            entity.HasKey(e => e.Id).HasName("PK__Conferen__3214EC07DBAC2F16");

            entity.Property(e => e.Lieu).HasMaxLength(100);
            entity.Property(e => e.Theme).HasMaxLength(80);
            entity.Property(e => e.Titre).HasMaxLength(150);
        });

        modelBuilder.Entity<Inscription>(entity =>
        {
            entity.HasKey(e => e.Id).HasName("PK__Inscript__3214EC07AA411E5E");

            entity.HasIndex(e => new { e.ConferenceId, e.UserId }, "UQ__Inscript__9BED79B6883BFCBC").IsUnique();

            entity.HasOne(d => d.Conference).WithMany(p => p.Inscriptions)
                .HasForeignKey(d => d.ConferenceId)
                .HasConstraintName("FK__Inscripti__Confe__70DDC3D8");

            entity.HasOne(d => d.User).WithMany(p => p.Inscriptions)
                .HasForeignKey(d => d.UserId)
                .HasConstraintName("FK__Inscripti__UserI__71D1E811");
        });

        modelBuilder.Entity<Intervenant>(entity =>
        {
            entity.HasKey(e => e.Id).HasName("PK__Interven__3214EC07EDA274CA");

            entity.Property(e => e.Nom).HasMaxLength(50);
            entity.Property(e => e.Prenom).HasMaxLength(50);
            entity.Property(e => e.UserId).HasMaxLength(450);

            entity.HasOne(d => d.User).WithMany(p => p.Intervenants)
                .HasForeignKey(d => d.UserId)
                .HasConstraintName("FK__Intervena__UserI__6477ECF3");

            entity.HasMany(d => d.Sessions).WithMany(p => p.Intervenants)
                .UsingEntity<Dictionary<string, object>>(
                    "IntervenantSession",
                    r => r.HasOne<Session>().WithMany()
                        .HasForeignKey("SessionsId")
                        .HasConstraintName("FK__Intervena__Sessi__6D0D32F4"),
                    l => l.HasOne<Intervenant>().WithMany()
                        .HasForeignKey("IntervenantsId")
                        .HasConstraintName("FK__Intervena__Inter__6C190EBB"),
                    j =>
                    {
                        j.HasKey("IntervenantsId", "SessionsId").HasName("PK__Interven__D60CCBC5DFDC43FF");
                        j.ToTable("IntervenantSession");
                    });
        });

        modelBuilder.Entity<Salle>(entity =>
        {
            entity.HasKey(e => e.Id).HasName("PK__Salles__3214EC0710A692DC");

            entity.Property(e => e.Emplacement).HasMaxLength(100);
            entity.Property(e => e.Nom).HasMaxLength(50);
        });

        modelBuilder.Entity<Session>(entity =>
        {
            entity.HasKey(e => e.Id).HasName("PK__Sessions__3214EC0702FE9119");

            entity.Property(e => e.Titre).HasMaxLength(150);

            entity.HasOne(d => d.Conference).WithMany(p => p.Sessions)
                .HasForeignKey(d => d.ConferenceId)
                .HasConstraintName("FK__Sessions__Confer__6754599E");

            entity.HasOne(d => d.Salle).WithMany(p => p.Sessions)
                .HasForeignKey(d => d.SalleId)
                .OnDelete(DeleteBehavior.ClientSetNull)
                .HasConstraintName("FK__Sessions__SalleI__68487DD7");
        });

        OnModelCreatingPartial(modelBuilder);
    }

    partial void OnModelCreatingPartial(ModelBuilder modelBuilder);
}
