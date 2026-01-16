-- Миграция: Создание таблицы MessageReactions для реакций на сообщения

-- Создаём таблицу MessageReactions
CREATE TABLE IF NOT EXISTS "MessageReactions" (
    "Id" uuid NOT NULL,
    "MessageId" uuid NOT NULL,
    "UserId" uuid NOT NULL,
    "Emoji" text NOT NULL,
    "CreatedAt" timestamp with time zone NOT NULL DEFAULT (now() AT TIME ZONE 'utc'),
    "UpdatedAt" timestamp with time zone NOT NULL DEFAULT (now() AT TIME ZONE 'utc'),
    "DeletedAt" timestamp with time zone NULL,
    "IsDeleted" boolean NOT NULL DEFAULT false,
    CONSTRAINT "PK_MessageReactions" PRIMARY KEY ("Id"),
    CONSTRAINT "FK_MessageReactions_Messages_MessageId" FOREIGN KEY ("MessageId") REFERENCES "Messages" ("Id") ON DELETE CASCADE,
    CONSTRAINT "FK_MessageReactions_AspNetUsers_UserId" FOREIGN KEY ("UserId") REFERENCES "AspNetUsers" ("Id") ON DELETE CASCADE
);

-- Создаём индексы для быстрого доступа
CREATE INDEX IF NOT EXISTS "IX_MessageReactions_MessageId" ON "MessageReactions" ("MessageId") WHERE NOT "IsDeleted";
CREATE INDEX IF NOT EXISTS "IX_MessageReactions_UserId" ON "MessageReactions" ("UserId") WHERE NOT "IsDeleted";
CREATE UNIQUE INDEX IF NOT EXISTS "IX_MessageReactions_MessageId_UserId_Emoji" 
    ON "MessageReactions" ("MessageId", "UserId", "Emoji") 
    WHERE NOT "IsDeleted";

-- Вставляем запись о миграции
INSERT INTO "__EFMigrationsHistory" ("MigrationId", "ProductVersion")
VALUES ('20251109_AddMessageReactionsTable', '8.0.0')
ON CONFLICT ("MigrationId") DO NOTHING;

