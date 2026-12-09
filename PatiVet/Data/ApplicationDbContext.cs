using Microsoft.AspNetCore.Identity.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore;
using PatiVet.Models.Entities;

namespace PatiVet.Data;

public class ApplicationDbContext : IdentityDbContext<ApplicationUser>
{
    public ApplicationDbContext(DbContextOptions<ApplicationDbContext> options)
        : base(options)
    {
    }

    public DbSet<Clinic> Clinics => Set<Clinic>();
    public DbSet<ClinicService> ClinicServices => Set<ClinicService>();
    public DbSet<Veterinarian> Veterinarians => Set<Veterinarian>();
    public DbSet<VeterinarianService> VeterinarianServices => Set<VeterinarianService>();
    public DbSet<VeterinarianAvailability> VeterinarianAvailabilities => Set<VeterinarianAvailability>();
    public DbSet<Pet> Pets => Set<Pet>();
    public DbSet<VaccinationRecord> VaccinationRecords => Set<VaccinationRecord>();
    public DbSet<Appointment> Appointments => Set<Appointment>();

    protected override void OnModelCreating(ModelBuilder builder)
    {
        base.OnModelCreating(builder);

        builder.Entity<ClinicService>(e =>
        {
            e.HasOne(s => s.Clinic)
                .WithMany(c => c.Services)
                .HasForeignKey(s => s.ClinicId)
                .OnDelete(DeleteBehavior.Cascade);
            e.HasIndex(s => new { s.ClinicId, s.Name }).IsUnique();
        });

        builder.Entity<Veterinarian>(e =>
        {
            e.HasOne(v => v.Clinic)
                .WithMany(c => c.Veterinarians)
                .HasForeignKey(v => v.ClinicId)
                .OnDelete(DeleteBehavior.Restrict);
            e.HasOne<ApplicationUser>()
                .WithMany()
                .HasForeignKey(v => v.UserId)
                .OnDelete(DeleteBehavior.SetNull);
            e.HasIndex(v => v.Email).IsUnique();
        });

        builder.Entity<VeterinarianService>(e =>
        {
            e.HasKey(vs => new { vs.VeterinarianId, vs.ClinicServiceId });
            e.HasOne(vs => vs.Veterinarian)
                .WithMany(v => v.VeterinarianServices)
                .HasForeignKey(vs => vs.VeterinarianId)
                .OnDelete(DeleteBehavior.Cascade);
            e.HasOne(vs => vs.ClinicService)
                .WithMany(s => s.VeterinarianServices)
                .HasForeignKey(vs => vs.ClinicServiceId)
                .OnDelete(DeleteBehavior.Cascade);
        });

        builder.Entity<VeterinarianAvailability>(e =>
        {
            e.HasOne(a => a.Veterinarian)
                .WithMany(v => v.Availabilities)
                .HasForeignKey(a => a.VeterinarianId)
                .OnDelete(DeleteBehavior.Cascade);
            e.HasIndex(a => new { a.VeterinarianId, a.DayOfWeek });
        });

        builder.Entity<Pet>(e =>
        {
            e.HasOne<ApplicationUser>()
                .WithMany(u => u.Pets)
                .HasForeignKey(p => p.OwnerId)
                .OnDelete(DeleteBehavior.Cascade);
            e.HasIndex(p => p.OwnerId);
        });

        builder.Entity<VaccinationRecord>(e =>
        {
            e.HasOne(r => r.Pet)
                .WithMany(p => p.Vaccinations)
                .HasForeignKey(r => r.PetId)
                .OnDelete(DeleteBehavior.Cascade);
            e.HasOne(r => r.Veterinarian)
                .WithMany(v => v.VaccinationRecords)
                .HasForeignKey(r => r.VeterinarianId)
                .OnDelete(DeleteBehavior.SetNull);
        });

        builder.Entity<Appointment>(e =>
        {
            e.HasOne<ApplicationUser>()
                .WithMany(u => u.Appointments)
                .HasForeignKey(a => a.OwnerId)
                .OnDelete(DeleteBehavior.Restrict);
            e.HasOne(a => a.Pet)
                .WithMany(p => p.Appointments)
                .HasForeignKey(a => a.PetId)
                .OnDelete(DeleteBehavior.Cascade);
            e.HasOne(a => a.Veterinarian)
                .WithMany(v => v.Appointments)
                .HasForeignKey(a => a.VeterinarianId)
                .OnDelete(DeleteBehavior.Restrict);
            e.HasOne(a => a.ClinicService)
                .WithMany(s => s.Appointments)
                .HasForeignKey(a => a.ClinicServiceId)
                .OnDelete(DeleteBehavior.Restrict);
            e.HasIndex(a => new { a.VeterinarianId, a.AppointmentDate });
            e.Property(a => a.Status).HasConversion<string>().HasMaxLength(20);
        });
    }
}
