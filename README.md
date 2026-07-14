# Scalable Image Upload & Storage Module

## Stack
- **Frontend**: Angular 17+ (standalone components)
- **Backend**: .NET 8 Web API
- **Storage**: Supabase Storage
- **Database**: Supabase PostgreSQL (via EF Core)

## Project Structure
```
├── backend/          # .NET 8 Web API
│   ├── ImageStorage.API/
│   └── ImageStorage.Core/
└── frontend/         # Angular 17+
    └── image-storage-app/
```

## Features
- Secure image upload with file type & size validation
- Image compression/optimization before upload
- Unique filename generation (UUID-based)
- Supabase Storage integration
- Metadata persistence (path, URL, size, MIME, uploader, timestamps)
- Pagination & search for image gallery
- Public/private image access control
- Image deletion (storage + database)
- Reusable Angular service & .NET service layer

## Setup

### Supabase
1. Create a Supabase project at https://supabase.com
2. Run `backend/supabase/migrations/001_images_table.sql` in the SQL editor
3. Create two storage buckets: `images-public` and `images-private`
4. Set `images-public` bucket policy to public

### Backend
```bash
cd backend/ImageStorage.API
# Update appsettings.json with your Supabase URL, anon key, service role key
dotnet restore
dotnet run
```

### Frontend
```bash
cd frontend/image-storage-app
npm install
# Update src/environments/environment.ts with your Supabase URL & anon key, and API URL
ng serve
```
