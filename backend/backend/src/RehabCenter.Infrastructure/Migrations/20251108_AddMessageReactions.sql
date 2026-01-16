-- Миграция: Добавление таблицы MessageReactions для реакций на сообщения

-- Создание таблицы MessageReactions
CREATE TABLE IF NOT EXISTS "MessageReactions" (
    "Id" uuid NOT NULL,
    "MessageId" uuid NOT NULL,
    "UserId" uuid NOT NULL,
    "Emoji" text NOT NULL,
    "CreatedAt" timestamp with time zone NOT NULL DEFAULT (NOW() AT TIME ZONE 'UTC'),
    "UpdatedAt" timestamp with time zone,
    "DeletedAt" timestamp with time zone,
    "IsDeleted" boolean NOT NULL DEFAULT false,
    CONSTRAINT "PK_MessageReactions" PRIMARY KEY ("Id"),
    CONSTRAINT "FK_MessageReactions_Messages_MessageId" FOREIGN KEY ("MessageId") REFERENCES "Messages" ("Id") ON DELETE CASCADE,
    CONSTRAINT "FK_MessageReactions_AspNetUsers_UserId" FOREIGN KEY ("UserId") REFERENCES "AspNetUsers" ("Id") ON DELETE CASCADE,
    CONSTRAINT "UQ_MessageReactions_MessageId_UserId_Emoji" UNIQUE ("MessageId", "UserId", "Emoji")
);

-- Индексы для быстрого поиска
CREATE INDEX IF NOT EXISTS "IX_MessageReactions_MessageId" ON "MessageReactions" ("MessageId");
CREATE INDEX IF NOT EXISTS "IX_MessageReactions_UserId" ON "MessageReactions" ("UserId");
CREATE INDEX IF NOT EXISTS "IX_MessageReactions_Emoji" ON "MessageReactions" ("Emoji");
CREATE INDEX IF NOT EXISTS "IX_MessageReactions_IsDeleted" ON "MessageReactions" ("IsDeleted");

-- Вставляем запись о миграции
INSERT INTO "__EFMigrationsHistory" ("MigrationId", "ProductVersion")
VALUES ('20251108_AddMessageReactions', '8.0.0')
ON CONFLICT ("MigrationId") DO NOTHING;

