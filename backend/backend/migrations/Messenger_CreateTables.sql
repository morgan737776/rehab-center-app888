-- Создание таблиц для модуля мессенджера

-- Таблица бесед
CREATE TABLE IF NOT EXISTS "Conversations" (
    "Id" UUID PRIMARY KEY DEFAULT gen_random_uuid(),
    "Name" TEXT NOT NULL DEFAULT '',
    "Type" INTEGER NOT NULL DEFAULT 1,
    "Description" TEXT,
    "CreatedById" UUID NOT NULL,
    "CreatedAt" TIMESTAMP NOT NULL DEFAULT CURRENT_TIMESTAMP,
    "UpdatedAt" TIMESTAMP,
    "IsDeleted" BOOLEAN NOT NULL DEFAULT FALSE,
    "DeletedAt" TIMESTAMP,
    "LastMessageAt" TIMESTAMP,
    "LastMessagePreview" TEXT,
    "AvatarUrl" TEXT,
    "IsBroadcast" BOOLEAN NOT NULL DEFAULT FALSE,
    CONSTRAINT "FK_Conversations_AspNetUsers_CreatedById" FOREIGN KEY ("CreatedById") REFERENCES "AspNetUsers"("Id") ON DELETE RESTRICT
);

CREATE INDEX IF NOT EXISTS "IX_Conversations_Type_LastMessageAt" ON "Conversations"("Type", "LastMessageAt");
CREATE INDEX IF NOT EXISTS "IX_Conversations_CreatedById" ON "Conversations"("CreatedById");
CREATE INDEX IF NOT EXISTS "IX_Conversations_IsDeleted" ON "Conversations"("IsDeleted");

-- Таблица участников беседы
CREATE TABLE IF NOT EXISTS "ConversationParticipants" (
    "Id" UUID PRIMARY KEY DEFAULT gen_random_uuid(),
    "ConversationId" UUID NOT NULL,
    "UserId" UUID NOT NULL,
    "Role" INTEGER NOT NULL DEFAULT 1,
    "JoinedAt" TIMESTAMP NOT NULL DEFAULT CURRENT_TIMESTAMP,
    "LastReadAt" TIMESTAMP,
    "UnreadCount" INTEGER NOT NULL DEFAULT 0,
    "NotificationsEnabled" BOOLEAN NOT NULL DEFAULT TRUE,
    "LeftAt" TIMESTAMP,
    "IsActive" BOOLEAN NOT NULL DEFAULT TRUE,
    "CreatedAt" TIMESTAMP NOT NULL DEFAULT CURRENT_TIMESTAMP,
    "UpdatedAt" TIMESTAMP,
    "IsDeleted" BOOLEAN NOT NULL DEFAULT FALSE,
    "DeletedAt" TIMESTAMP,
    CONSTRAINT "FK_ConversationParticipants_Conversations_ConversationId" FOREIGN KEY ("ConversationId") REFERENCES "Conversations"("Id") ON DELETE CASCADE,
    CONSTRAINT "FK_ConversationParticipants_AspNetUsers_UserId" FOREIGN KEY ("UserId") REFERENCES "AspNetUsers"("Id") ON DELETE RESTRICT,
    CONSTRAINT "UQ_ConversationParticipants_ConversationId_UserId" UNIQUE ("ConversationId", "UserId")
);

CREATE INDEX IF NOT EXISTS "IX_ConversationParticipants_ConversationId" ON "ConversationParticipants"("ConversationId");
CREATE INDEX IF NOT EXISTS "IX_ConversationParticipants_UserId" ON "ConversationParticipants"("UserId");
CREATE INDEX IF NOT EXISTS "IX_ConversationParticipants_UserId_IsActive_LastReadAt" ON "ConversationParticipants"("UserId", "IsActive", "LastReadAt");

-- Таблица сообщений
CREATE TABLE IF NOT EXISTS "Messages" (
    "Id" UUID PRIMARY KEY DEFAULT gen_random_uuid(),
    "ConversationId" UUID NOT NULL,
    "SenderId" UUID NOT NULL,
    "Content" TEXT NOT NULL DEFAULT '',
    "Type" INTEGER NOT NULL DEFAULT 1,
    "FileUrl" TEXT,
    "FileName" TEXT,
    "FileSize" BIGINT,
    "MimeType" TEXT,
    "ReplyToMessageId" UUID,
    "SentAt" TIMESTAMP NOT NULL DEFAULT CURRENT_TIMESTAMP,
    "EditedAt" TIMESTAMP,
    "IsEdited" BOOLEAN NOT NULL DEFAULT FALSE,
    "DeletedAt" TIMESTAMP,
    "IsDeleted" BOOLEAN NOT NULL DEFAULT FALSE,
    "SystemAction" TEXT,
    "CreatedAt" TIMESTAMP NOT NULL DEFAULT CURRENT_TIMESTAMP,
    "UpdatedAt" TIMESTAMP,
    CONSTRAINT "FK_Messages_Conversations_ConversationId" FOREIGN KEY ("ConversationId") REFERENCES "Conversations"("Id") ON DELETE CASCADE,
    CONSTRAINT "FK_Messages_AspNetUsers_SenderId" FOREIGN KEY ("SenderId") REFERENCES "AspNetUsers"("Id") ON DELETE RESTRICT,
    CONSTRAINT "FK_Messages_Messages_ReplyToMessageId" FOREIGN KEY ("ReplyToMessageId") REFERENCES "Messages"("Id") ON DELETE SET NULL
);

CREATE INDEX IF NOT EXISTS "IX_Messages_ConversationId_SentAt" ON "Messages"("ConversationId", "SentAt");
CREATE INDEX IF NOT EXISTS "IX_Messages_SenderId" ON "Messages"("SenderId");
CREATE INDEX IF NOT EXISTS "IX_Messages_IsDeleted" ON "Messages"("IsDeleted");

-- Таблица статусов прочтения сообщений
CREATE TABLE IF NOT EXISTS "MessageReads" (
    "Id" UUID PRIMARY KEY DEFAULT gen_random_uuid(),
    "MessageId" UUID NOT NULL,
    "UserId" UUID NOT NULL,
    "ReadAt" TIMESTAMP NOT NULL DEFAULT CURRENT_TIMESTAMP,
    "CreatedAt" TIMESTAMP NOT NULL DEFAULT CURRENT_TIMESTAMP,
    "UpdatedAt" TIMESTAMP,
    "IsDeleted" BOOLEAN NOT NULL DEFAULT FALSE,
    "DeletedAt" TIMESTAMP,
    CONSTRAINT "FK_MessageReads_Messages_MessageId" FOREIGN KEY ("MessageId") REFERENCES "Messages"("Id") ON DELETE CASCADE,
    CONSTRAINT "FK_MessageReads_AspNetUsers_UserId" FOREIGN KEY ("UserId") REFERENCES "AspNetUsers"("Id") ON DELETE RESTRICT,
    CONSTRAINT "UQ_MessageReads_MessageId_UserId" UNIQUE ("MessageId", "UserId")
);

CREATE INDEX IF NOT EXISTS "IX_MessageReads_MessageId" ON "MessageReads"("MessageId");
CREATE INDEX IF NOT EXISTS "IX_MessageReads_UserId" ON "MessageReads"("UserId");
CREATE INDEX IF NOT EXISTS "IX_MessageReads_UserId_ReadAt" ON "MessageReads"("UserId", "ReadAt");





