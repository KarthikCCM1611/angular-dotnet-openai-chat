import { TestBed } from '@angular/core/testing';
import {
  ActivatedRouteSnapshot,
  provideRouter,
  RouterStateSnapshot,
  UrlTree
} from '@angular/router';
import { describe, expect, it, vi } from 'vitest';
import { v3AuthGuard } from './v3-auth.guard';
import { V3AuthService } from './v3-auth.service';

describe('v3AuthGuard', () => {
  it('redirects unauthenticated users to login with the requested V3 URL', async () => {
    TestBed.configureTestingModule({
      providers: [
        provideRouter([]),
        {
          provide: V3AuthService,
          useValue: { loadCurrentUser: vi.fn().mockResolvedValue(null) }
        }
      ]
    });

    const result = await TestBed.runInInjectionContext(() =>
      v3AuthGuard({} as ActivatedRouteSnapshot, { url: '/v3' } as RouterStateSnapshot)
    );

    expect(result).toBeInstanceOf(UrlTree);
    expect((result as UrlTree).queryParamMap.get('returnUrl')).toBe('/v3');
  });

  it('allows authenticated users to continue to V3', async () => {
    TestBed.configureTestingModule({
      providers: [
        provideRouter([]),
        {
          provide: V3AuthService,
          useValue: { loadCurrentUser: vi.fn().mockResolvedValue({ id: 'user-id' }) }
        }
      ]
    });

    const result = await TestBed.runInInjectionContext(() =>
      v3AuthGuard({} as ActivatedRouteSnapshot, { url: '/v3' } as RouterStateSnapshot)
    );

    expect(result).toBe(true);
  });
});
