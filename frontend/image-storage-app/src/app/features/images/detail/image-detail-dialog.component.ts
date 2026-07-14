import { Component, Inject, signal, OnInit } from '@angular/core';
import { CommonModule } from '@angular/common';
import { ReactiveFormsModule, FormBuilder } from '@angular/forms';
import { MatDialogModule, MatDialogRef, MAT_DIALOG_DATA } from '@angular/material/dialog';
import { MatButtonModule } from '@angular/material/button';
import { MatFormFieldModule } from '@angular/material/form-field';
import { MatInputModule } from '@angular/material/input';
import { MatSlideToggleModule } from '@angular/material/slide-toggle';
import { MatIconModule } from '@angular/material/icon';
import { MatSnackBar, MatSnackBarModule } from '@angular/material/snack-bar';
import { MatDividerModule } from '@angular/material/divider';
import { MatTooltipModule } from '@angular/material/tooltip';
import { ImageService } from '../../../core/services/image.service';
import { ImageRecord, UpdateImageMetadata } from '../../../core/models/image.model';

@Component({
  selector: 'app-image-detail-dialog',
  standalone: true,
  imports: [
    CommonModule, ReactiveFormsModule,
    MatDialogModule, MatButtonModule,
    MatFormFieldModule, MatInputModule, MatSlideToggleModule,
    MatIconModule, MatSnackBarModule, MatDividerModule, MatTooltipModule
  ],
  templateUrl: './image-detail-dialog.component.html',
  styleUrl: './image-detail-dialog.component.scss'
})
export class ImageDetailDialogComponent implements OnInit {
  displayUrl = signal<string | null>(null);
  saving     = signal(false);

  editForm = this.fb.group({
    description: [this.image.description ?? ''],
    tagsInput:   [this.image.tags?.join(', ') ?? ''],
    isPublic:    [this.image.isPublic]
  });

  constructor(
    @Inject(MAT_DIALOG_DATA) public image: ImageRecord,
    private dialogRef: MatDialogRef<ImageDetailDialogComponent>,
    private fb: FormBuilder,
    public imageService: ImageService,
    private snackBar: MatSnackBar
  ) {}

  ngOnInit() {
    if (this.image.publicUrl) {
      this.displayUrl.set(this.image.publicUrl);
    } else if (this.image.signedUrl) {
      this.displayUrl.set(this.image.signedUrl);
    } else if (!this.image.isPublic) {
      this.imageService.getSignedUrl(this.image.id, this.image.uploaderId).subscribe({
        next: ({ signedUrl }) => this.displayUrl.set(signedUrl),
        error: () => this.displayUrl.set(null)
      });
    }
  }

  save() {
    this.saving.set(true);
    const { description, tagsInput, isPublic } = this.editForm.value;
    const tags = tagsInput ? tagsInput.split(',').map((t: string) => t.trim()).filter(Boolean) : [];
    const payload: UpdateImageMetadata = {
      description: description ?? undefined,
      tags,
      isPublic: isPublic ?? undefined
    };

    this.imageService.updateMetadata(this.image.id, payload, this.image.uploaderId).subscribe({
      next: updated => {
        this.snackBar.open('Saved.', 'Close', { duration: 2000 });
        this.saving.set(false);
        this.dialogRef.close(updated);
      },
      error: () => {
        this.snackBar.open('Save failed.', 'Close', { duration: 3000 });
        this.saving.set(false);
      }
    });
  }

  deleteImage() {
    if (!confirm(`Delete "${this.image.originalName}"?`)) return;
    this.imageService.delete(this.image.id, this.image.uploaderId).subscribe({
      next:  () => { this.snackBar.open('Deleted.', 'Close', { duration: 2000 }); this.dialogRef.close('deleted'); },
      error: () => this.snackBar.open('Delete failed.', 'Close', { duration: 3000 })
    });
  }

  copyUrl() {
    const url = this.displayUrl();
    if (url) {
      navigator.clipboard.writeText(url);
      this.snackBar.open('Copied!', 'Close', { duration: 2000 });
    }
  }
}
