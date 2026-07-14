-- Enable UUID extension
CREATE EXTENSION IF NOT EXISTS "uuid-ossp";

-- Images metadata table (metadata only — no binary storage)
CREATE TABLE IF NOT EXISTS images (
    id            UUID PRIMARY KEY DEFAULT uuid_generate_v4(),
    file_name     TEXT NOT NULL,
    original_name TEXT NOT NULL,
    storage_path  TEXT NOT NULL,
    public_url    TEXT,
    file_size     BIGINT NOT NULL,
    mime_type     TEXT NOT NULL,
    width         INT,
    height        INT,
    is_public     BOOLEAN NOT NULL DEFAULT true,
    tags          TEXT[],
    description   TEXT,
    uploader_id   TEXT NOT NULL,
    uploader_name TEXT,
    created_at    TIMESTAMPTZ NOT NULL DEFAULT NOW(),
    updated_at    TIMESTAMPTZ NOT NULL DEFAULT NOW(),
    deleted_at    TIMESTAMPTZ
);

-- Indexes
CREATE INDEX idx_images_uploader_id ON images(uploader_id);
CREATE INDEX idx_images_is_public   ON images(is_public);
CREATE INDEX idx_images_created_at  ON images(created_at DESC);
CREATE INDEX idx_images_deleted_at  ON images(deleted_at);
CREATE INDEX idx_images_mime_type   ON images(mime_type);

-- Full-text search on name + description
CREATE INDEX idx_images_search ON images
    USING GIN(to_tsvector('english',
        coalesce(original_name, '') || ' ' || coalesce(description, '')));

-- Auto-update updated_at on every UPDATE
CREATE OR REPLACE FUNCTION update_updated_at_column()
RETURNS TRIGGER AS $$
BEGIN
    NEW.updated_at = NOW();
    RETURN NEW;
END;
$$ LANGUAGE plpgsql;

CREATE TRIGGER trigger_images_updated_at
    BEFORE UPDATE ON images
    FOR EACH ROW EXECUTE FUNCTION update_updated_at_column();

-- ─── Row Level Security ───────────────────────────────────────────────────────
-- NOTE: Uses auth.uid() (Supabase JWT sub claim), NOT current_user (DB role).
--       current_user is always the service-role when the .NET backend connects,
--       so policies must reference auth.uid() to scope to the actual end-user.
ALTER TABLE images ENABLE ROW LEVEL SECURITY;

-- Public images readable by everyone (including anonymous)
CREATE POLICY "Public images viewable by all"
    ON images FOR SELECT
    USING (is_public = true AND deleted_at IS NULL);

-- Users can read their own images (including private ones)
CREATE POLICY "Users can view own images"
    ON images FOR SELECT
    USING (uploader_id = auth.uid()::text AND deleted_at IS NULL);

-- Authenticated users can insert rows where uploader_id matches their JWT sub
CREATE POLICY "Users can insert own images"
    ON images FOR INSERT
    WITH CHECK (uploader_id = auth.uid()::text);

-- Users can update only their own images
CREATE POLICY "Users can update own images"
    ON images FOR UPDATE
    USING (uploader_id = auth.uid()::text);

-- Users can delete (soft-delete) only their own images
CREATE POLICY "Users can delete own images"
    ON images FOR DELETE
    USING (uploader_id = auth.uid()::text);
