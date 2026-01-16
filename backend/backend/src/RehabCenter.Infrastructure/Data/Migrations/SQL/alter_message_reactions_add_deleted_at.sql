DO $$ BEGIN
    IF NOT EXISTS (SELECT 1 FROM information_schema.columns WHERE table_name = 'MessageReactions' AND column_name = 'DeletedAt') THEN
        ALTER TABLE "MessageReactions" ADD COLUMN "DeletedAt" timestamp with time zone NULL;
    END IF;
    IF NOT EXISTS (SELECT 1 FROM information_schema.columns WHERE table_name = 'MessageReactions' AND column_name = 'IsDeleted') THEN
        ALTER TABLE "MessageReactions" ADD COLUMN "IsDeleted" boolean NOT NULL DEFAULT FALSE;
    END IF;
    IF NOT EXISTS (SELECT 1 FROM information_schema.columns WHERE table_name = 'MessageReactions' AND column_name = 'UpdatedAt') THEN
        ALTER TABLE "MessageReactions" ADD COLUMN "UpdatedAt" timestamp with time zone NULL;
    END IF;
END $$;



