import { Injectable } from '@angular/core';
import { environment } from '../../environments/environment';
import { V2ChatService } from '../v2-chat/v2-chat.service';
import { V3AuthService } from './v3-auth.service';

@Injectable({ providedIn: 'root' })
export class V3ChatService extends V2ChatService {
  protected override readonly apiUrl =
    `${environment.apiBaseUrl}/api/v3-ef/conversations`;

  constructor(private readonly authService: V3AuthService) {
    super();
  }

  protected override async sendRequest(url: string, init?: RequestInit): Promise<Response> {
    const headers = new Headers(init?.headers);
    const method = (init?.method ?? 'GET').toUpperCase();
    if (method !== 'GET' && method !== 'HEAD' && method !== 'OPTIONS') {
      headers.set('X-CSRF-TOKEN', await this.authService.getCsrfToken());
    }

    return fetch(url, {
      ...init,
      headers,
      credentials: 'include'
    });
  }
}
