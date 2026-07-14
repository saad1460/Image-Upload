import { Component, EventEmitter, Output, signal } from '@angular/core';
import { CommonModule } from '@angular/common';
import { ReactiveFormsModule, FormBuilder } from '@angular/forms';
import { MatButtonModule } from '@angular/material/button';
import { MatFormFieldModule } from '@angular/material/form-field';
import { MatInputModule } from '@angular/material/input';
import { MatSlideToggleModule } from '@angular/material/slide-toggle';
import { MatProgressBarModule } from '@angular/material/progress-bar';
import { MatIconModule } from '@angular/material/icon';
import { MatSnackBar, MatSnackBarModule } from '@angular/material/snack-bar';
import { HttpEventType } from '@angular/common/http';
import imageCompression from 'browser-image-compression';
import { ImageService } from '../../../core/services/image.service';
import { ImageRecord } from '../../../core/models/image.model';

const ALLOWED_TYPES = ['image/jpeg', 'image/png', 'image/webp', 'image/gif', 'image/svg+xml'];
const MAX_SIZE_MB = 10;

@Component({
  selector: 'app-upload',
  standalone: true,
  imports: [
    CommonModule, ReactiveFormsModule,
    MatButtonModule, MatFormFieldModule, MatInputModule,
    MatSlideToggleModule, MatProgressBarModule, MatIconModule, MatSnackBarModule
  ],
  templateUrl: './upload.component.html',
  styleUrl: './upload.component.scss'
})
export class UploadComponent {
  @Output() uploaded = new EventEmitter<ImageRecord>();

  selectedFile    = signal<File | null>(null);
  previewUrl      = signal<string | null>(null);
  validationError = signal<string | null>(null);
  uploading       = signal(false);
  uploadProgress  = signal<number | null>(null);
  isDragging      = signal(false);
  readonly maxSizeMb = MAX_SIZE_MB;

  form = this.fb.group({
    uploaderName: [''],
    description:  [''],
    tagsInput:    [''],
    isPublic:     [true]
  });

  constructor(
    private fb: FormBuilder,
    public imageService: ImageService,
    private snackBar: MatSnackBar
  ) {}

  onDragOver(e: DragEvent) { e.preventDefault(); this.isDragging.set(true); }
  onDrop(e: DragEvent)     { e.preventDefault(); this.isDragging.set(false); const f = e.dataTransfer?.files[0]; if (f) this.handleFile(f); }
  onFileSelected(e: Event) { const f = (e.target as HTMLInputElement).files?.[0]; if (f) this.handleFile(f); }

  private handleFile(file: File) {
    this.validationError.set(null);
    if (!ALLOWED_TYPES.includes(file.type)) {
      this.validationError.set(`"${file.type}" is not allowed.`); return;
    }
    if (file.size > MAX_SIZE_MB * 1024 * 1024) {
      this.validationError.set(`File exceeds ${MAX_SIZE_MB} MB.`); return;
    }
    this.selectedFile.set(file);
    const reader = new FileReader();
    reader.onload = e => this.previewUrl.set(e.target?.result as string);
    reader.readAsDataURL(file);
  }

  async upload() {
    const file = this.selectedFile();
    if (!file) return;
    this.uploading.set(true);
    this.uploadProgress.set(0);

    try {
      let toUpload = file;
      if (!file.type.includes('svg') && !file.type.includes('gif')) {
        toUpload = await imageCompression(file, {
          maxSizeMB: MAX_SIZE_MB, maxWidthOrHeight: 4096, useWebWorker: true, fileType: file.type
        });
      }

      const { uploaderName, description, tagsInput, isPublic } = this.form.value;
      const tags = tagsInput ? tagsInput.split(',').map(t => t.trim()).filter(Boolean) : [];

      this.imageService.upload(toUpload, {
        description: description || undefined,
        tags,
        isPublic: isPublic ?? true,
        uploaderName: uploaderName || undefined
      }).subscribe({
        next: event => {
          if (event.type === HttpEventType.UploadProgress && event.total)
            this.uploadProgress.set(Math.round(100 * event.loaded / event.total));
          else if (event.type === HttpEventType.Response && event.body) {
            this.snackBar.open('Image uploaded!', 'Close', { duration: 3000 });
            this.uploaded.emit(event.body);
            this.reset();
          }
        },
        error: err => {
          this.snackBar.open(err.error?.error ?? 'Upload failed.', 'Close', { duration: 5000 });
          this.uploading.set(false);
          this.uploadProgress.set(null);
        }
      });
    } catch {
      this.snackBar.open('Failed to process image.', 'Close', { duration: 5000 });
      this.uploading.set(false);
      this.uploadProgress.set(null);
    }
  }

  reset() {
    this.selectedFile.set(null);
    this.previewUrl.set(null);
    this.validationError.set(null);
    this.uploading.set(false);
    this.uploadProgress.set(null);
    this.form.reset({ isPublic: true });
  }
}
