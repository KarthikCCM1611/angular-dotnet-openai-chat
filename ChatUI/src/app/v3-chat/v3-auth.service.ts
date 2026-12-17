import { HttpClient, HttpErrorResponse, HttpHeaders } from '@angular/common/http';
import { Injectable, signal } from '@angular/core';
import { firstValueFrom } from 'rxjs';
import { environment } from '../../environments/environment';

export interface V3AuthUser {
  id: string;
  email: string;
}

@Injectable({ providedIn: 'root' })
export class V3AuthService {
  readonly currentUser = signal<V3AuthUser | null>(null);

  private readonly apiUrl = `${environment.apiBaseUrl}/api/v3-ef/auth`;
  private csrfToken: string | null = null;
  private csrfRequest?: Promise<string>;

  constructor(private readonly http: HttpClient) {}

  async loadCurrentUser(): Promise<V3AuthUser | null> {
    try {
      const user = await firstValueFrom(
        this.http.get<V3AuthUser>(`${this.apiUrl}/me`, { withCredentials: true })
      );
      this.currentUser.set(user);
      return user;
    } catch (error) {
      if (error instanceof HttpErrorResponse && error.status === 401) {
        this.currentUser.set(null);
        return null;
      }
      this.currentUser.set(null);
      throw error;
    }
  }

  async register(email: string, password: string): Promise<V3AuthUser> {
    const user = await this.post<V3AuthUser>('register', { email, password });
    this.csrfToken = null;
    this.currentUser.set(user);
    return user;
  }

  async login(email: string, password: string): Promise<V3AuthUser> {
    const user = await this.post<V3AuthUser>('login', { email, password });
    this.csrfToken = null;
    this.currentUser.set(user);
    return user;
  }

  async logout(): Promise<void> {
    await this.post<void>('logout');
    this.csrfToken = null;
    this.currentUser.set(null);
  }

  async getCsrfToken(): Promise<string> {
    if (this.csrfToken) {
      return this.csrfToken;
    }
    let request = this.csrfRequest;
    if (!request) {
      request = firstValueFrom(
        this.http.get<{ requestToken: string }>(`${this.apiUrl}/csrf`, {
          withCredentials: true
        })
      )
        .then(response => {
          if (!response.requestToken) {
            throw new Error('The server did not provide a security token.');
          }
          this.csrfToken = response.requestToken;
          return response.requestToken;
        })
        .finally(() => {
          this.csrfRequest = undefined;
        });
      this.csrfRequest = request;
    }
    return request;
  }

  private async post<T>(path: string, body?: unknown): Promise<T> {
    const token = await this.getCsrfToken();
    const headers = new HttpHeaders({ 'X-CSRF-TOKEN': token });
    return this.request<T>('POST', `${this.apiUrl}/${path}`, body, headers);
  }

  private async request<T>(
    method: string,
    url: string,
    body?: unknown,
    headers = new HttpHeaders()
  ): Promise<T> {
    try {
      return await firstValueFrom(
        this.http.request<T>(method, url, {
          body,
          headers,
          withCredentials: true
        })
      );
    } catch (error) {
      if (error instanceof HttpErrorResponse) {
        const apiError = error.error as { error?: unknown } | null;
        throw new Error(
          typeof apiError?.error === 'string'
            ? apiError.error
            : `The authentication request failed (HTTP ${error.status}).`
        );
      }
      throw error;
    }
  }
}
