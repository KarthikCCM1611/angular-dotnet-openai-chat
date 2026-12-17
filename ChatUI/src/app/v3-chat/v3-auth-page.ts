import { Component, signal } from '@angular/core';
import { FormsModule, NgForm } from '@angular/forms';
import { ActivatedRoute, Router, RouterLink } from '@angular/router';
import { V3AuthService } from './v3-auth.service';

@Component({
  selector: 'app-v3-auth-page',
  standalone: true,
  imports: [FormsModule, RouterLink],
  templateUrl: './v3-auth-page.html',
  styleUrl: './v3-auth-page.css'
})
export class V3AuthPage {
  readonly isRegister: boolean;
  readonly email = signal('');
  readonly password = signal('');
  readonly confirmPassword = signal('');
  readonly isSubmitting = signal(false);
  readonly errorMessage = signal('');

  constructor(
    readonly route: ActivatedRoute,
    private readonly router: Router,
    private readonly authService: V3AuthService
  ) {
    this.isRegister = this.route.snapshot.data['mode'] === 'register';
    if (this.route.snapshot.queryParamMap.get('authError') === 'unavailable') {
      this.errorMessage.set('Unable to verify your sign-in. Please try again.');
    }
  }

  async submit(form: NgForm): Promise<void> {
    if (this.isSubmitting()) {
      return;
    }
    form.control.markAllAsTouched();
    if (
      form.invalid
      || (this.isRegister && this.password() !== this.confirmPassword())
    ) {
      return;
    }

    this.isSubmitting.set(true);
    this.errorMessage.set('');
    try {
      if (this.isRegister) {
        await this.authService.register(this.email().trim(), this.password());
      } else {
        await this.authService.login(this.email().trim(), this.password());
      }

      const returnUrl = this.route.snapshot.queryParamMap.get('returnUrl');
      const destination = returnUrl?.startsWith('/v3') ? returnUrl : '/v3';
      await this.router.navigateByUrl(destination);
    } catch (error) {
      this.errorMessage.set(
        error instanceof Error ? error.message : 'Authentication failed. Please try again.'
      );
    } finally {
      this.isSubmitting.set(false);
    }
  }
}
