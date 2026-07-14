import { Routes } from '@angular/router';

export const routes: Routes = [
  {
    path: 'gallery',
    loadComponent: () =>
      import('./features/images/gallery/gallery.component').then(m => m.GalleryComponent)
  },
  {
    path: '',
    redirectTo: 'gallery',
    pathMatch: 'full'
  },
  {
    path: '**',
    redirectTo: 'gallery'
  }
];
