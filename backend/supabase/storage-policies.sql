-- ─────────────────────────────────────────────────────────────────────────────
-- Supabase Storage Bucket Policies
-- Run these in the Supabase SQL Editor after creating the buckets.
-- ─────────────────────────────────────────────────────────────────────────────

-- 1. Create buckets (or do this via the Supabase dashboard)
-- INSERT INTO storage.buckets (id, name, public)
-- VALUES ('images-public', 'images-public', true);
--
-- INSERT INTO storage.buckets (id, name, public)
-- VALUES ('images-private', 'images-private', false);

-- ─── PUBLIC BUCKET POLICIES ──────────────────────────────────────────────────

-- Anyone can read public images
CREATE POLICY "Public read on images-public"
ON storage.objects FOR SELECT
USING (bucket_id = 'images-public');

-- Authenticated users can upload to images-public
CREATE POLICY "Authenticated upload to images-public"
ON storage.objects FOR INSERT
WITH CHECK (
  bucket_id = 'images-public'
  AND auth.role() = 'authenticated'
);

-- Users can only update/delete their own files in images-public
CREATE POLICY "Owner update images-public"
ON storage.objects FOR UPDATE
USING (
  bucket_id = 'images-public'
  AND auth.uid()::text = (storage.foldername(name))[1]
);

CREATE POLICY "Owner delete images-public"
ON storage.objects FOR DELETE
USING (
  bucket_id = 'images-public'
  AND auth.uid()::text = (storage.foldername(name))[1]
);

-- ─── PRIVATE BUCKET POLICIES ─────────────────────────────────────────────────

-- Only the owning user can read their private images (via signed URLs, this is
-- enforced by the API; the storage policy adds an extra layer)
CREATE POLICY "Owner read images-private"
ON storage.objects FOR SELECT
USING (
  bucket_id = 'images-private'
  AND auth.uid()::text = (storage.foldername(name))[1]
);

-- Authenticated users can upload to images-private
CREATE POLICY "Authenticated upload to images-private"
ON storage.objects FOR INSERT
WITH CHECK (
  bucket_id = 'images-private'
  AND auth.role() = 'authenticated'
);

-- Users can only update/delete their own files in images-private
CREATE POLICY "Owner update images-private"
ON storage.objects FOR UPDATE
USING (
  bucket_id = 'images-private'
  AND auth.uid()::text = (storage.foldername(name))[1]
);

CREATE POLICY "Owner delete images-private"
ON storage.objects FOR DELETE
USING (
  bucket_id = 'images-private'
  AND auth.uid()::text = (storage.foldername(name))[1]
);
