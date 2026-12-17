import { Routes } from '@angular/router';
import { Chat } from './chat/chat';
import { v3AuthGuard } from './v3-chat/v3-auth.guard';

export const routes: Routes = [
  { path: '', component: Chat },
  {
    path: 'login',
    loadComponent: () => import('./v3-chat/v3-auth-page').then(module => module.V3AuthPage),
    data: { mode: 'login' }
  },
  {
    path: 'register',
    loadComponent: () => import('./v3-chat/v3-auth-page').then(module => module.V3AuthPage),
    data: { mode: 'register' }
  },
  {
    path: 'v2',
    loadComponent: () => import('./v2-chat/v2-chat').then(module => module.V2Chat)
  },
  {
    path: 'v3',
    canActivate: [v3AuthGuard],
    loadComponent: () => import('./v3-chat/v3-chat').then(module => module.V3Chat)
  },
  { path: '**', redirectTo: '' }
];
