export interface ImageRecord {
  id: string;
  fileName: string;
  originalName: string;
  storagePath: string;
  publicUrl: string | null;
  fileSize: number;
  mimeType: string;
  width: number | null;
  height: number | null;
  isPublic: boolean;
  tags: string[];
  description: string | null;
  uploaderId: string;
  uploaderName: string | null;
  createdAt: string;
  updatedAt: string;
  signedUrl?: string | null;
}

export interface PagedResult<T> {
  items: T[];
  page: number;
  pageSize: number;
  totalCount: number;
  totalPages: number;
  hasNextPage: boolean;
  hasPreviousPage: boolean;
}

export interface ImageSearchQuery {
  search?: string;
  mimeType?: string;
  tags?: string[];
  isPublic?: boolean;
  uploaderId?: string;
  page?: number;
  pageSize?: number;
  sortBy?: string;
  sortDirection?: 'asc' | 'desc';
}

export interface UploadImagePayload {
  file: File;
  description?: string;
  tags?: string[];
  isPublic?: boolean;
}

export interface UpdateImageMetadata {
  description?: string;
  tags?: string[];
  isPublic?: boolean;
}
