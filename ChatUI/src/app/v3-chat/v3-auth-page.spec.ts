import { ComponentFixture, TestBed } from '@angular/core/testing';
import { ActivatedRoute, provideRouter } from '@angular/router';
import { V3AuthPage } from './v3-auth-page';
import { V3AuthService } from './v3-auth.service';

describe('V3AuthPage', () => {
  let fixture: ComponentFixture<V3AuthPage>;
  let authService: jasmine.SpyObj<V3AuthService>;
  let routeData: { mode: string };

  beforeEach(async () => {
    authService = jasmine.createSpyObj<V3AuthService>('V3AuthService', ['login', 'register']);
    routeData = { mode: 'register' };
    await TestBed.configureTestingModule({
      imports: [V3AuthPage],
      providers: [
        provideRouter([]),
        {
          provide: ActivatedRoute,
          useValue: {
            snapshot: {
              data: routeData,
              queryParamMap: { get: () => null },
              queryParams: {}
            }
          }
        },
        { provide: V3AuthService, useValue: authService }
      ]
    }).compileComponents();
    fixture = TestBed.createComponent(V3AuthPage);
    fixture.detectChanges();
  });

  it('shows field-level required errors and invalid borders when submitted empty', () => {
    const form = fixture.nativeElement.querySelector('form') as HTMLFormElement;
    form.dispatchEvent(new Event('submit'));
    fixture.detectChanges();

    expect(fixture.nativeElement.querySelector('#v3-auth-email').classList)
      .toContain('is-invalid');
    expect(fixture.nativeElement.querySelector('#v3-auth-email-error').textContent)
      .toContain('Enter your email address.');
    expect(fixture.nativeElement.querySelector('#v3-auth-password-error').textContent)
      .toContain('Enter your password.');
    expect(authService.register).not.toHaveBeenCalled();
  });

  it('shows an inline mismatch error for a different confirmation password', () => {
    const email = fixture.nativeElement.querySelector('#v3-auth-email') as HTMLInputElement;
    const password = fixture.nativeElement.querySelector('#v3-auth-password') as HTMLInputElement;
    const confirmPassword = fixture.nativeElement.querySelector(
      '#v3-auth-confirm-password'
    ) as HTMLInputElement;
    email.value = 'user@example.com';
    email.dispatchEvent(new Event('input'));
    password.value = 'correct-password';
    password.dispatchEvent(new Event('input'));
    confirmPassword.value = 'different-password';
    confirmPassword.dispatchEvent(new Event('input'));

    const form = fixture.nativeElement.querySelector('form') as HTMLFormElement;
    form.dispatchEvent(new Event('submit'));
    fixture.detectChanges();

    expect(confirmPassword.classList).toContain('is-invalid');
    expect(fixture.nativeElement.querySelector('#v3-auth-confirm-password-error').textContent)
      .toContain('The passwords do not match.');
    expect(authService.register).not.toHaveBeenCalled();
  });

  it('shows a valid-email error on the login page', () => {
    fixture.destroy();
    routeData.mode = 'login';
    fixture = TestBed.createComponent(V3AuthPage);
    fixture.detectChanges();

    const email = fixture.nativeElement.querySelector('#v3-auth-email') as HTMLInputElement;
    const password = fixture.nativeElement.querySelector('#v3-auth-password') as HTMLInputElement;
    email.value = 'not-an-email';
    email.dispatchEvent(new Event('input'));
    password.value = 'correct-password';
    password.dispatchEvent(new Event('input'));

    const form = fixture.nativeElement.querySelector('form') as HTMLFormElement;
    form.dispatchEvent(new Event('submit'));
    fixture.detectChanges();

    expect(email.classList).toContain('is-invalid');
    expect(fixture.nativeElement.querySelector('#v3-auth-email-error').textContent)
      .toContain('Enter a valid email address.');
    expect(authService.login).not.toHaveBeenCalled();
  });
});
