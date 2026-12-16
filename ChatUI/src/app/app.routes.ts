import { Routes } from '@angular/router';
import { Chat } from './chat/chat';

export const routes: Routes = [
  { path: '', component: Chat },
  {
    path: 'v2',
    loadComponent: () => import('./v2-chat/v2-chat').then(module => module.V2Chat)
  },
  { path: '**', redirectTo: '' }
];
