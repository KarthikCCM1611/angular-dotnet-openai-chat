import { provideHttpClient } from '@angular/common/http';
import { HttpTestingController, provideHttpClientTesting } from '@angular/common/http/testing';
import { TestBed } from '@angular/core/testing';
import { afterEach, beforeEach, describe, expect, it } from 'vitest';
import { environment } from '../../environments/environment';
import { V3AuthService } from './v3-auth.service';

describe('V3AuthService', () => {
  let authService: V3AuthService;
  let httpTestingController: HttpTestingController;
  const apiUrl = `${environment.apiBaseUrl}/api/v3-ef/auth`;

  beforeEach(() => {
    TestBed.configureTestingModule({
      providers: [provideHttpClient(), provideHttpClientTesting()]
    });
    authService = TestBed.inject(V3AuthService);
    httpTestingController = TestBed.inject(HttpTestingController);
  });

  afterEach(() => httpTestingController.verify());

  it('loads the signed-in user using the session cookie', async () => {
    const userRequest = authService.loadCurrentUser();
    const request = httpTestingController.expectOne(`${apiUrl}/me`);
    expect(request.request.withCredentials).toBe(true);

    request.flush({ id: 'user-id', email: 'user@example.com' });

    await expect(userRequest).resolves.toEqual({
      id: 'user-id',
      email: 'user@example.com'
    });
    expect(authService.currentUser()?.id).toBe('user-id');
  });

  it('treats an unauthorized session check as signed out', async () => {
    const userRequest = authService.loadCurrentUser();
    const request = httpTestingController.expectOne(`${apiUrl}/me`);
    request.flush(null, { status: 401, statusText: 'Unauthorized' });

    await expect(userRequest).resolves.toBeNull();
    expect(authService.currentUser()).toBeNull();
  });

  it('reuses the antiforgery token for subsequent mutations', async () => {
    const tokenRequest = authService.getCsrfToken();
    const request = httpTestingController.expectOne(`${apiUrl}/csrf`);
    expect(request.request.withCredentials).toBe(true);
    request.flush({ requestToken: 'csrf-token' });

    await expect(tokenRequest).resolves.toBe('csrf-token');
    await expect(authService.getCsrfToken()).resolves.toBe('csrf-token');
    httpTestingController.expectNone(`${apiUrl}/csrf`);
  });
});
