using System;
using System.Collections.Generic;
using System.Linq;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata;

namespace RehabCenter.Infrastructure.Data;

/// <summary>
/// Вспомогательный класс для СТРОГОГО динамического сопоставления сущностей со схемами PostgreSQL
/// </summary>
public static class SchemaMappingHelper
{
    public static void ApplyStrictSchemaMapping(ModelBuilder modelBuilder)
    {
        foreach (var entity in modelBuilder.Model.GetEntityTypes())
        {
            // Пропускаем owned types (вложенные объекты), так как они хранятся в таблице родителя
            if (entity.IsOwned()) continue;

            var clrType = entity.ClrType;
            if (clrType == null) continue;

            // 1. ОПРЕДЕЛЯЕМ СХЕМУ
            string schema = GetStrictSchema(clrType);
            entity.SetSchema(schema);

            // 2. ОПРЕДЕЛЯЕМ ИМЯ ТАБЛИЦЫ (Snake Case + Pluralization Fix)
            string tableName = GetTableName(clrType);
            entity.SetTableName(tableName);
        }
    }

    private static string GetStrictSchema(Type type)
    {
        string ns = type.Namespace ?? "";

        // СТРОГИЕ ПРАВИЛА ПО NAMESPACE
        if (ns.Contains("Identity") || ns.Contains("Entities") && (type.Name.Contains("User") || type.Name.Contains("Role") || type.Name.Contains("Token"))) 
            return "identity";
        
        if (ns.EndsWith(".Clinical") || ns.Contains(".Clinical.")) return "clinical";
        if (ns.EndsWith(".Rehab") || ns.Contains(".Rehab.")) return "rehab";
        if (ns.Contains(".Scheduling")) return "scheduling";
        if (ns.Contains(".Staff")) return "staff";
        if (ns.Contains(".Patient")) return "patient";
        if (ns.Contains(".Mobile")) return "mobile";
        if (ns.Contains(".Billing")) return "billing";
        if (ns.Contains(".Dictionaries")) return "dictionaries";
        if (ns.Contains(".Quality")) return "quality";
        if (ns.Contains(".System")) return "system";
        if (ns.Contains(".Social")) return "social";
        if (ns.Contains(".Messaging")) return "messaging";

        // Поиск по имени класса (fallback)
        string name = type.Name;
        if (name.StartsWith("Patient")) return "patient";
        if (name.StartsWith("Clinical") || name.StartsWith("Encounter")) return "clinical";
        if (name.StartsWith("Staff")) return "staff";
        if (name.StartsWith("Appointment") || name.StartsWith("Bed") || name == "Ward") return "scheduling";
        if (name.StartsWith("AuditLog") || name == "FeatureFlag") return "system";
        if (name.StartsWith("Mobile") || name.Contains("GPSTracking") || name.Contains("RouteOptimization")) return "mobile";
        if (name.Contains("Committee") || name.Contains("WaitingList") || name.Contains("CallRecord") || name.Contains("Blacklist")) return "social";

        return "public";
    }

    private static string GetTableName(Type type)
    {
        string name = type.Name;

        // Явные исключения для плюрализации
        if (name == "Ward") return "wards";
        if (name == "Bed") return "beds";
        if (name == "BedOccupancy") return "bed_occupancies";
        if (name == "Staff") return "staff"; // коллективное существительное
        if (name == "Patient") return "patients";
        if (name == "Medication") return "medications";
        if (name == "Encounter") return "encounters";
        if (name == "AuditLog") return "audit_logs";
        if (name == "CommitteeAppointment") return "committee_appointments";
        if (name == "CommitteeMember") return "committee_members";
        if (name == "WaitingListEntry") return "waiting_list_entries";
        if (name == "MobileVisit") return "mobile_visits";
        if (name == "CallRecord") return "call_records";

        // Стандартный Snake Case
        return string.Concat(name.Select((x, i) => i > 0 && char.IsUpper(x) ? "_" + x.ToString() : x.ToString())).ToLower();
    }
}
