using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using RehabCenter.Core.Entities;

namespace RehabCenter.Infrastructure.Data.Configurations
{
    public static class DatabaseIndexConfiguration
    {
        public static void ConfigureIndexes(this ModelBuilder modelBuilder)
        {
            // Patient indexes for performance
            modelBuilder.Entity<Patient>()
                .HasIndex(p => p.LastName);
            
            modelBuilder.Entity<Patient>()
                .HasIndex(p => p.Phone);
            
            modelBuilder.Entity<Patient>()
                .HasIndex(p => p.Email);
            
            // Appointment indexes for schedule queries
            modelBuilder.Entity<Appointment>()
                .HasIndex(a => a.ScheduledDateTime);
            
            modelBuilder.Entity<Appointment>()
                .HasIndex(a => a.ActualEndTime);
            
            modelBuilder.Entity<Appointment>()
                .HasIndex(a => new { a.PatientId, a.ScheduledDateTime });
            
            modelBuilder.Entity<Appointment>()
                .HasIndex(a => new { a.StaffId, a.ScheduledDateTime });
            
            modelBuilder.Entity<Appointment>()
                .HasIndex(a => new { a.ResourceId, a.ScheduledDateTime });
            
            modelBuilder.Entity<Appointment>()
                .HasIndex(a => a.Status);

            // Staff indexes
            modelBuilder.Entity<Staff>()
                .HasIndex(s => s.IsActive);
            
            modelBuilder.Entity<Staff>()
                .HasIndex(s => s.Position);

            // Diagnosis indexes
            modelBuilder.Entity<Diagnosis>()
                .HasIndex(d => d.PatientId);
            
            modelBuilder.Entity<Diagnosis>()
                .HasIndex(d => d.ICD10Code);

            // AuditLog indexes for filtering
            modelBuilder.Entity<AuditLog>()
                .HasIndex(a => a.Timestamp);
            
            modelBuilder.Entity<AuditLog>()
                .HasIndex(a => a.UserId);
            
            modelBuilder.Entity<AuditLog>()
                .HasIndex(a => a.Action);
            
            modelBuilder.Entity<AuditLog>()
                .HasIndex(a => new { a.EntityType, a.EntityId });

            // Notification indexes
            modelBuilder.Entity<Notification>()
                .HasIndex(n => new { n.UserId, n.IsRead });
            
            modelBuilder.Entity<Notification>()
                .HasIndex(n => n.CreatedAt);

            // Document indexes
            modelBuilder.Entity<Document>()
                .HasIndex(d => d.CreatedAt);
            
            modelBuilder.Entity<Document>()
                .HasIndex(d => d.Category);

            // Bed and Ward indexes
            modelBuilder.Entity<Bed>()
                .HasIndex(b => new { b.WardId, b.Status });
            
            modelBuilder.Entity<BedOccupancy>()
                .HasIndex(b => new { b.BedId, b.AdmissionDate, b.DischargeDate });

            // ICD10 and ICF indexes for autocomplete
            modelBuilder.Entity<ICD10Code>()
                .HasIndex(i => i.Code);
            
            modelBuilder.Entity<ICD10Code>()
                .HasIndex(i => i.Description);
            
            modelBuilder.Entity<ICFCode>()
                .HasIndex(i => i.Code);
            
            modelBuilder.Entity<ICFCode>()
                .HasIndex(i => i.Description);

            // ProcedureLog indexes
            modelBuilder.Entity<ProcedureLog>()
                .HasIndex(p => p.CompletedDateTime);
            
            modelBuilder.Entity<ProcedureLog>()
                .HasIndex(p => p.AppointmentId);

            // RehabilitationCourse indexes
            modelBuilder.Entity<RehabilitationCourse>()
                .HasIndex(r => new { r.PatientId, r.Status });
            
            modelBuilder.Entity<RehabilitationCourse>()
                .HasIndex(r => r.StartDate);
            
            modelBuilder.Entity<RehabilitationCourse>()
                .HasIndex(r => r.EndDate);

            // ProgressMetric indexes
            modelBuilder.Entity<ProgressMetric>()
                .HasIndex(p => new { p.PatientId, p.MeasurementDate });
            
            modelBuilder.Entity<ProgressMetric>()
                .HasIndex(p => p.MeasurementDate);
        }
    }
}

















