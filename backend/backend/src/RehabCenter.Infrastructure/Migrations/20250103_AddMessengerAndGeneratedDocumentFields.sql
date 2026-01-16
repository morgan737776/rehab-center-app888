-- Создание таблиц для мессенджера
CREATE TABLE IF NOT EXISTS "Conversations" (
    "Id" uuid NOT NULL,
    "Name" text NOT NULL DEFAULT '',
    "Type" integer NOT NULL DEFAULT 0,
    "Description" text NULL,
    "CreatedById" uuid NOT NULL,
    "LastMessageAt" timestamp with time zone NULL,
    "LastMessagePreview" text NULL,
    "AvatarUrl" text NULL,
    "IsBroadcast" boolean NOT NULL DEFAULT false,
    "CreatedAt" timestamp with time zone NOT NULL DEFAULT (now() at time zone 'utc'),
    "UpdatedAt" timestamp with time zone NULL,
    "IsDeleted" boolean NOT NULL DEFAULT false,
    "DeletedAt" timestamp with time zone NULL,
    CONSTRAINT "PK_Conversations" PRIMARY KEY ("Id"),
    CONSTRAINT "FK_Conversations_AspNetUsers_CreatedById" FOREIGN KEY ("CreatedById") REFERENCES "AspNetUsers" ("Id") ON DELETE RESTRICT
);

CREATE INDEX IF NOT EXISTS "IX_Conversations_CreatedById" ON "Conversations" ("CreatedById");
CREATE INDEX IF NOT EXISTS "IX_Conversations_Type_LastMessageAt" ON "Conversations" ("Type", "LastMessageAt");

-- Создание таблицы ConversationParticipants
CREATE TABLE IF NOT EXISTS "ConversationParticipants" (
    "Id" uuid NOT NULL,
    "ConversationId" uuid NOT NULL,
    "UserId" uuid NOT NULL,
    "JoinedAt" timestamp with time zone NOT NULL DEFAULT (now() at time zone 'utc'),
    "LeftAt" timestamp with time zone NULL,
    "Role" text NOT NULL DEFAULT 'Member',
    "CreatedAt" timestamp with time zone NOT NULL DEFAULT (now() at time zone 'utc'),
    "UpdatedAt" timestamp with time zone NULL,
    "IsDeleted" boolean NOT NULL DEFAULT false,
    "DeletedAt" timestamp with time zone NULL,
    CONSTRAINT "PK_ConversationParticipants" PRIMARY KEY ("Id"),
    CONSTRAINT "FK_ConversationParticipants_Conversations_ConversationId" FOREIGN KEY ("ConversationId") REFERENCES "Conversations" ("Id") ON DELETE CASCADE,
    CONSTRAINT "FK_ConversationParticipants_AspNetUsers_UserId" FOREIGN KEY ("UserId") REFERENCES "AspNetUsers" ("Id") ON DELETE CASCADE
);

CREATE INDEX IF NOT EXISTS "IX_ConversationParticipants_ConversationId" ON "ConversationParticipants" ("ConversationId");
CREATE INDEX IF NOT EXISTS "IX_ConversationParticipants_UserId" ON "ConversationParticipants" ("UserId");

-- Создание таблицы Messages
CREATE TABLE IF NOT EXISTS "Messages" (
    "Id" uuid NOT NULL,
    "ConversationId" uuid NOT NULL,
    "SenderId" uuid NOT NULL,
    "Content" text NOT NULL,
    "Type" integer NOT NULL DEFAULT 0,
    "FileUrl" text NULL,
    "FileName" text NULL,
    "FileSize" bigint NULL,
    "MimeType" text NULL,
    "ReplyToMessageId" uuid NULL,
    "SentAt" timestamp with time zone NOT NULL DEFAULT (now() at time zone 'utc'),
    "EditedAt" timestamp with time zone NULL,
    "IsEdited" boolean NOT NULL DEFAULT false,
    "SystemAction" text NULL,
    "CreatedAt" timestamp with time zone NOT NULL DEFAULT (now() at time zone 'utc'),
    "UpdatedAt" timestamp with time zone NULL,
    "IsDeleted" boolean NOT NULL DEFAULT false,
    "DeletedAt" timestamp with time zone NULL,
    CONSTRAINT "PK_Messages" PRIMARY KEY ("Id"),
    CONSTRAINT "FK_Messages_Conversations_ConversationId" FOREIGN KEY ("ConversationId") REFERENCES "Conversations" ("Id") ON DELETE CASCADE,
    CONSTRAINT "FK_Messages_AspNetUsers_SenderId" FOREIGN KEY ("SenderId") REFERENCES "AspNetUsers" ("Id") ON DELETE RESTRICT,
    CONSTRAINT "FK_Messages_Messages_ReplyToMessageId" FOREIGN KEY ("ReplyToMessageId") REFERENCES "Messages" ("Id") ON DELETE SET NULL
);

CREATE INDEX IF NOT EXISTS "IX_Messages_ConversationId" ON "Messages" ("ConversationId");
CREATE INDEX IF NOT EXISTS "IX_Messages_SenderId" ON "Messages" ("SenderId");
CREATE INDEX IF NOT EXISTS "IX_Messages_ReplyToMessageId" ON "Messages" ("ReplyToMessageId");
CREATE INDEX IF NOT EXISTS "IX_Messages_CreatedAt" ON "Messages" ("CreatedAt");

-- Создание таблицы MessageReads
CREATE TABLE IF NOT EXISTS "MessageReads" (
    "Id" uuid NOT NULL,
    "MessageId" uuid NOT NULL,
    "UserId" uuid NOT NULL,
    "ReadAt" timestamp with time zone NOT NULL DEFAULT (now() at time zone 'utc'),
    "CreatedAt" timestamp with time zone NOT NULL DEFAULT (now() at time zone 'utc'),
    "UpdatedAt" timestamp with time zone NULL,
    "IsDeleted" boolean NOT NULL DEFAULT false,
    "DeletedAt" timestamp with time zone NULL,
    CONSTRAINT "PK_MessageReads" PRIMARY KEY ("Id"),
    CONSTRAINT "FK_MessageReads_Messages_MessageId" FOREIGN KEY ("MessageId") REFERENCES "Messages" ("Id") ON DELETE CASCADE,
    CONSTRAINT "FK_MessageReads_AspNetUsers_UserId" FOREIGN KEY ("UserId") REFERENCES "AspNetUsers" ("Id") ON DELETE CASCADE
);

CREATE INDEX IF NOT EXISTS "IX_MessageReads_MessageId" ON "MessageReads" ("MessageId");
CREATE INDEX IF NOT EXISTS "IX_MessageReads_UserId" ON "MessageReads" ("UserId");

-- Добавляем колонку SignedDocumentContent в GeneratedDocuments
ALTER TABLE "GeneratedDocuments" 
ADD COLUMN IF NOT EXISTS "SignedDocumentContent" bytea NULL;
