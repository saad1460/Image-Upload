import { Component, OnInit, signal } from '@angular/core';
import { CommonModule } from '@angular/common';
import { ReactiveFormsModule, FormBuilder } from '@angular/forms';
import { MatCardModule } from '@angular/material/card';
import { MatButtonModule } from '@angular/material/button';
import { MatIconModule } from '@angular/material/icon';
import { MatFormFieldModule } from '@angular/material/form-field';
import { MatInputModule } from '@angular/material/input';
import { MatSelectModule } from '@angular/material/select';
import { MatPaginatorModule, PageEvent } from '@angular/material/paginator';
import { MatProgressSpinnerModule } from '@angular/material/progress-spinner';
import { MatChipsModule } from '@angular/material/chips';
import { MatDialogModule, MatDialog } from '@angular/material/dialog';
import { MatSnackBar, MatSnackBarModule } from '@angular/material/snack-bar';
import { MatTooltipModule } from '@angular/material/tooltip';
import { debounceTime, distinctUntilChanged } from 'rxjs/operators';
import { ImageService } from '../../../core/services/image.service';
import { ImageRecord, PagedResult, ImageSearchQuery } from '../../../core/models/image.model';
import { UploadComponent } from '../upload/upload.component';
import { ImageDetailDialogComponent } from '../detail/image-detail-dialog.component';

@Component({
  selector: 'app-gallery',
  standalone: true,
  imports: [
    CommonModule, ReactiveFormsModule,
    MatCardModule, MatButtonModule, MatIconModule,
    MatFormFieldModule, MatInputModule, MatSelectModule,
    MatPaginatorModule, MatProgressSpinnerModule, MatChipsModule,
    MatDialogModule, MatSnackBarModule, MatTooltipModule,
    UploadComponent
  ],
  templateUrl: './gallery.component.html',
  styleUrl: './gallery.component.scss'
})
export class GalleryComponent implements OnInit {
  showUpload  = signal(false);
  loading     = signal(false);
  result      = signal<PagedResult<ImageRecord> | null>(null);
  currentPage = signal(1);
  pageSize    = 12;

  searchCtrl     = this.fb.control('');
  mimeCtrl       = this.fb.control('');
  visibilityCtrl = this.fb.control('');
  sortCtrl       = this.fb.control('created_at_desc');
  tagsCtrl       = this.fb.control('');

  constructor(
    private fb: FormBuilder,
    public imageService: ImageService,
    private dialog: MatDialog,
    private snackBar: MatSnackBar
  ) {}

  ngOnInit() {
    this.loadImages();

    [this.searchCtrl, this.tagsCtrl].forEach(ctrl =>
      ctrl.valueChanges.pipe(debounceTime(400), distinctUntilChanged())
        .subscribe(() => { this.currentPage.set(1); this.loadImages(); })
    );

    [this.mimeCtrl, this.visibilityCtrl, this.sortCtrl].forEach(ctrl =>
      ctrl.valueChanges.subscribe(() => { this.currentPage.set(1); this.loadImages(); })
    );
  }

  loadImages() {
    this.loading.set(true);
    const sortValue = this.sortCtrl.value ?? 'created_at_desc';
    const [sortBy, sortDirection] = sortValue.includes('_asc')
      ? [sortValue.replace('_asc', ''), 'asc' as const]
      : [sortValue.replace('_desc', ''), 'desc' as const];

    const query: ImageSearchQuery = {
      search:    this.searchCtrl.value     || undefined,
      mimeType:  this.mimeCtrl.value       || undefined,
      isPublic:  this.visibilityCtrl.value === '' ? undefined : this.visibilityCtrl.value === 'true',
      tags:      this.tagsCtrl.value
        ? this.tagsCtrl.value.split(',').map((t: string) => t.trim()).filter(Boolean)
        : undefined,
      page:      this.currentPage(),
      pageSize:  this.pageSize,
      sortBy,
      sortDirection
    };

    this.imageService.search(query).subscribe({
      next:  r  => { this.result.set(r); this.loading.set(false); },
      error: () => { this.snackBar.open('Failed to load images.', 'Close', { duration: 3000 }); this.loading.set(false); }
    });
  }

  onPageChange(e: PageEvent) {
    this.currentPage.set(e.pageIndex + 1);
    this.pageSize = e.pageSize;
    this.loadImages();
  }

  onUploaded(img: ImageRecord) {
    this.showUpload.set(false);
    this.loadImages();
  }

  openDetail(image: ImageRecord) {
    const ref = this.dialog.open(ImageDetailDialogComponent, {
      data: image, width: '700px', maxHeight: '90vh'
    });
    ref.afterClosed().subscribe(r => { if (r) this.loadImages(); });
  }

  deleteImage(e: MouseEvent, image: ImageRecord) {
    e.stopPropagation();
    if (!confirm(`Delete "${image.originalName}"?`)) return;

    this.imageService.delete(image.id, image.uploaderId).subscribe({
      next:  () => { this.snackBar.open('Deleted.', 'Close', { duration: 3000 }); this.loadImages(); },
      error: () => this.snackBar.open('Delete failed.', 'Close', { duration: 3000 })
    });
  }

  resetFilters() {
    this.searchCtrl.setValue('');
    this.mimeCtrl.setValue('');
    this.visibilityCtrl.setValue('');
    this.sortCtrl.setValue('created_at_desc');
    this.tagsCtrl.setValue('');
  }
}
