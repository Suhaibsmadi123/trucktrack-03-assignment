import { HttpErrorResponse } from '@angular/common/http';
import { Component, DestroyRef, inject, signal } from '@angular/core';
import { takeUntilDestroyed } from '@angular/core/rxjs-interop';
import { FormBuilder, ReactiveFormsModule, Validators } from '@angular/forms';
import { AuthService } from '../../core/services/auth.service';

@Component({
  imports: [ReactiveFormsModule],
  selector: 'app-forgot-password',
  styleUrl: './forgot-password.css',
  templateUrl: './forgot-password.html',
})
export class ForgotPassword {
  private readonly fb = inject(FormBuilder);
  private readonly auth = inject(AuthService);
  private readonly destroyRef = inject(DestroyRef);

  readonly loading = signal(false);
  readonly formError = signal('');
  readonly successMessage = signal('');

  readonly form = this.fb.nonNullable.group({
    email: ['', [Validators.required, Validators.email, Validators.maxLength(256)]],
  });

  submit(): void {
    if (this.loading()) return;

    this.formError.set('');
    this.successMessage.set('');
    if (this.form.invalid) {
      this.form.markAllAsTouched();
      return;
    }

    const body = this.form.getRawValue();
    this.loading.set(true);
    this.form.disable();

    this.auth
      .forgotPassword(body)
      .pipe(takeUntilDestroyed(this.destroyRef))
      .subscribe({
        next: (res) => {
          this.form.enable();
          this.loading.set(false);
          this.successMessage.set(res.message);
        },
        error: (err: HttpErrorResponse) => {
          this.form.enable();
          this.loading.set(false);
          this.showForgotPasswordError(err);
        },
      });
  }

  private showForgotPasswordError(err: HttpErrorResponse): void {
    if (err.status === 400) {
      const errors = err.error?.errors;
      const messages = errors?.Email ?? errors?.email;
      if (Array.isArray(messages) && messages.length) {
        const email = this.form.controls.email;
        email.setErrors({ server: messages.join(' ') });
        email.markAsTouched();
        return;
      }
    }

    this.formError.set(
      err.status === 0
        ? 'Cannot reach the server. Check your connection and try again.'
        : 'Something went wrong. Please try again.',
    );
  }
}
