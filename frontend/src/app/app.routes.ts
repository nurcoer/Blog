import { Routes } from '@angular/router';
import { Home } from './home/home';

export const routes: Routes = [
  { path: '', component: Home, title: 'Blog' },
  { path: 'ac/:slug', loadComponent: () => import('./viewer/viewer').then((m) => m.Viewer) },
  { path: 'kayit/:slug', loadComponent: () => import('./article/article').then((m) => m.Article) },
  {
    path: 'yonetim',
    title: 'Yönetim | Blog',
    loadComponent: () => import('./admin/admin').then((m) => m.Admin),
  },
  { path: '**', redirectTo: '' },
];