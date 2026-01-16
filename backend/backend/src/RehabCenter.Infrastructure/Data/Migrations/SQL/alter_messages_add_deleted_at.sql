ALTER TABLE "Messages" ADD COLUMN IF NOT EXISTS "DeletedAt" timestamp with time zone NULL;
ALTER TABLE "Messages" ADD COLUMN IF NOT EXISTS "IsDeleted" boolean NOT NULL DEFAULT false;
ALTER TABLE "Messages" ADD COLUMN IF NOT EXISTS "UpdatedAt" timestamp with time zone NULL;



