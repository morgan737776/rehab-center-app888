-- Seed committee appointments for the entire current month
-- Covers both committee types (OK/VK) and all three commissions (1,2,3)
-- Ensures idempotency by skipping existing slots (same datetime + type + floor)

DO $$
DECLARE
    start_month date := date_trunc('month', now())::date;
    end_month   date := (date_trunc('month', now()) + interval '1 month - 1 day')::date;

    d date;
    t text;
    appointment_dt timestamptz;

    committee_type int; -- 0 = Screening (ОК), 1 = MedicalCommission (ВК)
    floor int;         -- 1,2,3

    call_record_id uuid;
    appt_id uuid;

    staff_pool uuid[];
    doctor_pool_count int;
    m1 uuid;
    m2 uuid;
    m3 uuid;
BEGIN
    -- Prepare staff pool for committee members (prefer doctors/rehab/psychologists; fallback to any active)
    SELECT array_agg("Id") INTO staff_pool
    FROM "Staff"
    WHERE "IsDeleted" = false
      AND "IsActive" = true
      AND (
            "Position" ILIKE '%врач%' OR
            "Position" ILIKE '%реабилитолог%' OR
            "Position" ILIKE '%психолог%' OR
            "Position" ILIKE '%секретарь%' OR
            "Position" ILIKE '%администратор%'
      );

    IF staff_pool IS NULL OR array_length(staff_pool, 1) IS NULL THEN
        SELECT array_agg("Id") INTO staff_pool
        FROM "Staff"
        WHERE "IsDeleted" = false AND "IsActive" = true;
    END IF;

    doctor_pool_count := coalesce(array_length(staff_pool, 1), 0);
    IF doctor_pool_count = 0 THEN
        RAISE EXCEPTION 'Нет активных сотрудников для назначения членов комиссий';
    END IF;

    -- 6 slots (morning): 09:00, 09:30, 10:00, 10:30, 11:00, 11:30
    FOR d IN SELECT generate_series(start_month, end_month, interval '1 day')::date LOOP
        FOREACH t IN ARRAY ARRAY['09:00','09:30','10:00','10:30','11:00','11:30'] LOOP
            FOR committee_type IN 0..1 LOOP
                FOR floor IN 1..3 LOOP
                    appointment_dt := make_timestamptz(date_part('year', d)::int, date_part('month', d)::int, date_part('day', d)::int,
                                                        split_part(t, ':', 1)::int, split_part(t, ':', 2)::int, 0, 'UTC');

                    -- Skip if already exists an appointment for this slot/type/floor
                    IF EXISTS (
                        SELECT 1 FROM "CommitteeAppointments" ca
                        WHERE ca."IsDeleted" = false
                          AND ca."CommitteeType" = committee_type
                          AND ca."Floor" = floor
                          AND date_trunc('minute', ca."ScheduledDateTime") = date_trunc('minute', appointment_dt)
                    ) THEN
                        CONTINUE;
                    END IF;

                    -- Pick any call record (prefer ones not cancelled/blacklisted)
                    SELECT "Id" INTO call_record_id
                    FROM "CallRecords"
                    WHERE "IsDeleted" = false
                      AND "Status" NOT IN (7, 8) -- Blacklisted, Cancelled
                    ORDER BY RANDOM()
                    LIMIT 1;

                    IF call_record_id IS NULL THEN
                        CONTINUE;
                    END IF;

                    appt_id := gen_random_uuid();

                    INSERT INTO "CommitteeAppointments" (
                        "Id",
                        "CommitteeType",
                        "Floor",
                        "ScheduledDateTime",
                        "ActualStartDateTime",
                        "ActualEndDateTime",
                        "Status",
                        "CallRecordId",
                        "PatientId",
                        "IsPassed",
                        "ResultNotes",
                        "ResultDate",
                        "CreatedAt",
                        "IsDeleted"
                    )
                    VALUES (
                        appt_id,
                        committee_type,
                        floor,
                        appointment_dt,
                        NULL,
                        NULL,
                        0, -- Scheduled
                        call_record_id,
                        NULL,
                        NULL,
                        NULL,
                        NULL,
                        now(),
                        false
                    );

                    -- Add 3 committee members per appointment (Chair, Member, Secretary)
                    m1 := staff_pool[ceil(random() * doctor_pool_count)::int];
                    m2 := staff_pool[ceil(random() * doctor_pool_count)::int];
                    m3 := staff_pool[ceil(random() * doctor_pool_count)::int];

                    INSERT INTO "CommitteeMembers" ("Id","CommitteeAppointmentId","StaffId","Role","IsPresent","Notes","CreatedAt","IsDeleted")
                    VALUES
                        (gen_random_uuid(), appt_id, m1, 'Председатель', false, NULL, now(), false),
                        (gen_random_uuid(), appt_id, m2, 'Член комиссии', false, NULL, now(), false),
                        (gen_random_uuid(), appt_id, m3, 'Секретарь', false, NULL, now(), false);
                END LOOP;
            END LOOP;
        END LOOP;
    END LOOP;
END $$;

-- Record migration (idempotent)
INSERT INTO "__EFMigrationsHistory" ("MigrationId", "ProductVersion")
VALUES ('20251108_SeedMonthlyCommitteeAppointments', '8.0.0')
ON CONFLICT ("MigrationId") DO NOTHING;


