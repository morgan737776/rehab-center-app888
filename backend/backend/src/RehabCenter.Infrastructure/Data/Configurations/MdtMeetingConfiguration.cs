using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using RehabCenter.Core.Entities;
using RehabCenter.Core.Entities.Rehab;

namespace RehabCenter.Infrastructure.Data.Configurations;

public class MdtMeetingConfiguration : IEntityTypeConfiguration<MdtMeeting>
{
    public void Configure(EntityTypeBuilder<MdtMeeting> builder)
    {
        builder.ToTable("MdtMeetings");

        builder.HasKey(m => m.Id);

        // Связь с RehabCycle
        builder.HasOne(m => m.RehabCycle)
            .WithMany(c => c.MdtMeetings)
            .HasForeignKey(m => m.RehabCycleId)
            .OnDelete(DeleteBehavior.Restrict);

        // Связь с Encounter
        builder.HasOne(m => m.Encounter)
            .WithMany()
            .HasForeignKey(m => m.EncounterId)
            .OnDelete(DeleteBehavior.Restrict);

        // Связь с Staff (CreatedByStaff)
        builder.HasOne(m => m.CreatedByStaff)
            .WithMany()
            .HasForeignKey(m => m.CreatedByStaffId)
            .OnDelete(DeleteBehavior.Restrict);

        // Связь с Staff (SignedByStaff)
        builder.HasOne(m => m.SignedByStaff)
            .WithMany()
            .HasForeignKey(m => m.SignedByStaffId)
            .OnDelete(DeleteBehavior.SetNull);

        // Связь с Document (ProtocolDocument)
        builder.HasOne(m => m.ProtocolDocument)
            .WithMany()
            .HasForeignKey(m => m.ProtocolDocumentId)
            .OnDelete(DeleteBehavior.SetNull);

        // Many-to-Many с RehabGoal
        builder.HasMany(m => m.DiscussedGoals)
            .WithMany(g => g.MdtMeetings)
            .UsingEntity<Dictionary<string, object>>(
                "MdtMeetingRehabGoals",
                j => j.HasOne<RehabGoal>().WithMany().HasForeignKey("RehabGoalId"),
                j => j.HasOne<MdtMeeting>().WithMany().HasForeignKey("MdtMeetingId"),
                j => j.HasKey("MdtMeetingId", "RehabGoalId")
            );

        // Индексы
        builder.HasIndex(m => m.RehabCycleId);
        builder.HasIndex(m => m.EncounterId);
        builder.HasIndex(m => m.ProtocolNumber).IsUnique();
        builder.HasIndex(m => m.MeetingDate);
        builder.HasIndex(m => m.Status);

        // JSONB для ParticipantsJson
        builder.Property(m => m.ParticipantsJson)
            .HasColumnType("jsonb");
    }
}

