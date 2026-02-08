import { Routes } from '@angular/router';

export const routes: Routes = [
  { path: '', redirectTo: '/dashboard', pathMatch: 'full' },
  { path: 'dashboard', loadComponent: () => import('./components/dashboard.component').then(m => m.DashboardComponent) },
  { path: 'users', loadComponent: () => import('./components/users.component').then(m => m.UsersComponent) },
  { path: 'shards', loadComponent: () => import('./components/shards.component').then(m => m.ShardsComponent) },
  { path: 'routing', loadComponent: () => import('./components/routing.component').then(m => m.RoutingComponent) }
];
