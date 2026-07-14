import { Injectable } from '@angular/core';
import { HttpClient, HttpParams, HttpEvent, HttpRequest } from '@angular/common/http';
import { Observable } from 'rxjs';
import { environment } from '../../../environments/environment';
import {
  ImageRecord,
  PagedResult,
  ImageSearchQuery,
  UpdateImageMetadata
} from '../models/image.model';

/**
 * Reusable image service.
 * Inject this into any feature module that needs image upload, retrieval, or management.
 * No authentication required.
 */
@Injectable({ providedIn: 'root' })
export class ImageService {
  private readonly baseUrl = `${environment.apiUrl}/images`;

  constructor(private http: HttpClient) {}

  /**
   * Upload an image with progress tracking.
   * uploaderName is stored as the owner identity (no auth needed).
   */
  upload(
    file: File,
    options: {
      description?: string;
      tags?: string[];
      isPublic?: boolean;
      uploaderName?: string;
    } = {}
  ): Observable<HttpEvent<ImageRecord>> {
    const form = new FormData();
    form.append('file', file, file.name);
    if (options.description)   form.append('description', options.description);
    if (options.uploaderName)  form.append('uploaderName', options.uploaderName);
    form.append('isPublic', String(options.isPublic ?? true));
    if (options.tags?.length) {
      options.tags.forEach(tag => form.append('tags', tag));
    }

    const req = new HttpRequest('POST', this.baseUrl, form, { reportProgress: true });
    return this.http.request<ImageRecord>(req);
  }

  /** Get a single image by ID. Pass uploaderId to access your own private images. */
  getById(id: string, uploaderId?: string): Observable<ImageRecord> {
    let params = new HttpParams();
    if (uploaderId) params = params.set('uploaderId', uploaderId);
    return this.http.get<ImageRecord>(`${this.baseUrl}/${id}`, { params });
  }

  /** Paginated search with optional filters. */
  search(query: ImageSearchQuery = {}): Observable<PagedResult<ImageRecord>> {
    let params = new HttpParams();
    if (query.search)       params = params.set('search', query.search);
    if (query.mimeType)     params = params.set('mimeType', query.mimeType);
    if (query.isPublic !== undefined) params = params.set('isPublic', String(query.isPublic));
    if (query.uploaderId)   params = params.set('uploaderId', query.uploaderId);
    if (query.page)         params = params.set('page', String(query.page));
    if (query.pageSize)     params = params.set('pageSize', String(query.pageSize));
    if (query.sortBy)       params = params.set('sortBy', query.sortBy);
    if (query.sortDirection) params = params.set('sortDirection', query.sortDirection);
    if (query.tags?.length) {
      query.tags.forEach(tag => { params = params.append('tags', tag); });
    }
    return this.http.get<PagedResult<ImageRecord>>(this.baseUrl, { params });
  }

  /** Get a time-limited signed URL for a private image. */
  getSignedUrl(
    id: string,
    uploaderId: string,
    expiresInSeconds = 3600
  ): Observable<{ signedUrl: string; expiresInSeconds: number }> {
    return this.http.get<{ signedUrl: string; expiresInSeconds: number }>(
      `${this.baseUrl}/${id}/signed-url`,
      { params: { uploaderId, expiresInSeconds: String(expiresInSeconds) } }
    );
  }

  /** Update image metadata (description, tags, visibility). */
  updateMetadata(
    id: string,
    payload: UpdateImageMetadata,
    uploaderId: string
  ): Observable<ImageRecord> {
    return this.http.patch<ImageRecord>(
      `${this.baseUrl}/${id}`,
      payload,
      { params: { uploaderId } }
    );
  }

  /** Delete an image (storage + database). */
  delete(id: string, uploaderId: string): Observable<void> {
    return this.http.delete<void>(
      `${this.baseUrl}/${id}`,
      { params: { uploaderId } }
    );
  }

  /** Resolve the display URL for an image. */
  getDisplayUrl(image: ImageRecord): string | null {
    return image.publicUrl ?? image.signedUrl ?? null;
  }

  /** Human-readable file size. */
  formatFileSize(bytes: number): string {
    if (bytes < 1024) return `${bytes} B`;
    if (bytes < 1024 * 1024) return `${(bytes / 1024).toFixed(1)} KB`;
    return `${(bytes / (1024 * 1024)).toFixed(1)} MB`;
  }
}
