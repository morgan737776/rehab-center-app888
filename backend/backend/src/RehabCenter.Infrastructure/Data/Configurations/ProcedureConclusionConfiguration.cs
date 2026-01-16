using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using RehabCenter.Core.Entities;

namespace RehabCenter.Infrastructure.Data.Configurations;

public class ProcedureConclusionConfiguration : IEntityTypeConfiguration<ProcedureConclusion>
{
    public void Configure(EntityTypeBuilder<ProcedureConclusion> builder)
    {
        builder.ToTable("procedureconclusions");

        builder.HasKey(e => e.Id);
        builder.Property(e => e.Id).HasColumnName("id");

        builder.Property(e => e.AppointmentId).HasColumnName("appointmentid").IsRequired();
        builder.Property(e => e.StaffId).HasColumnName("staffid").IsRequired();
        builder.Property(e => e.PatientId).HasColumnName("patientid").IsRequired();
        builder.Property(e => e.ConclusionType).HasColumnName("conclusiontype").IsRequired().HasMaxLength(100);
        builder.Property(e => e.ConclusionText).HasColumnName("conclusiontext").IsRequired();
        builder.Property(e => e.PatientComplaints).HasColumnName("patientcomplaints");
        builder.Property(e => e.ObjectiveData).HasColumnName("objectivedata");
        builder.Property(e => e.Recommendations).HasColumnName("recommendations");
        builder.Property(e => e.AdditionalDataJson).HasColumnName("additionaldatajson");
        builder.Property(e => e.ConclusionDateTime).HasColumnName("conclusiondatetime").IsRequired();
        builder.Property(e => e.CreatedAt).HasColumnName("createdat").IsRequired();
        builder.Property(e => e.UpdatedAt).HasColumnName("updatedat").IsRequired();
        builder.Property(e => e.IsDeleted).HasColumnName("isdeleted").IsRequired().HasDefaultValue(false);
        builder.Property(e => e.DeletedAt).HasColumnName("deletedat");

        // Relationships
        builder.HasOne(e => e.Appointment)
            .WithMany(a => a.Conclusions)
            .HasForeignKey(e => e.AppointmentId)
            .OnDelete(DeleteBehavior.Cascade);

        builder.HasOne(e => e.Staff)
            .WithMany()
            .HasForeignKey(e => e.StaffId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasOne(e => e.Patient)
            .WithMany()
            .HasForeignKey(e => e.PatientId)
            .OnDelete(DeleteBehavior.Cascade);

        // Indexes
        builder.HasIndex(e => e.AppointmentId);
        builder.HasIndex(e => e.StaffId);
        builder.HasIndex(e => e.PatientId);
        builder.HasIndex(e => e.ConclusionDateTime);
    }
}

