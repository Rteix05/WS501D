-- CreateTable
CREATE TABLE "game_events" (
    "id" SERIAL NOT NULL,
    "created_at" TIMESTAMP(3) NOT NULL DEFAULT CURRENT_TIMESTAMP,
    "type" TEXT NOT NULL,
    "session" TEXT NOT NULL,
    "toy" TEXT NOT NULL,
    "mode" TEXT NOT NULL,
    "players" INTEGER NOT NULL,
    "room" TEXT NOT NULL DEFAULT '',
    "outcome" TEXT,
    "pseudo" TEXT,
    "score" INTEGER,
    "duration_s" INTEGER,

    CONSTRAINT "game_events_pkey" PRIMARY KEY ("id")
);

-- CreateIndex
CREATE INDEX "game_events_type_created_at_idx" ON "game_events"("type", "created_at");

-- CreateIndex
CREATE INDEX "game_events_type_score_idx" ON "game_events"("type", "score");

-- CreateIndex
CREATE UNIQUE INDEX "game_events_session_type_room_key" ON "game_events"("session", "type", "room");
