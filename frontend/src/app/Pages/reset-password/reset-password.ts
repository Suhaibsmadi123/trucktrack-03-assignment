import { HttpErrorResponse } from '@angular/common/http';
import { Component, DestroyRef, inject, signal } from '@angular/core';
import { takeUntilDestroyed } from '@angular/core/rxjs-interop';
import {
  AbstractControl,
  FormBuilder,
  ReactiveFormsModule,
  ValidationErrors,
  Validators,
} from '@angular/forms';
import { ActivatedRoute, Router } from '@angular/router';
import { AuthService } from '../../core/services/auth.service';
import { ToastService } from '../../core/services/toast.service';

@Component({
  imports: [ReactiveFormsModule],
  selector: 'app-reset-password',
  styleUrl: './reset-password.css',
  templateUrl: './reset-password.html',
})
export class ResetPassword {
  private readonly fb = inject(FormBuilder);
  private readonly auth = inject(AuthService);
  private readonly router = inject(Router);
  private readonly toast = inject(ToastService);
  private readonly destroyRef = inject(DestroyRef);
  private readonly token = inject(ActivatedRoute).snapshot.queryParamMap.get('token')?.trim() ?? '';

  readonly loading = signal(false);
  readonly formError = signal('');
  readonly linkError = signal(this.token ? '' : 'This reset link is incomplete. Please request a new one.');

  readonly form = this.fb.nonNullable.group(
    {
      newPassword: ['', [Validators.required, Validators.minLength(8), Validators.pattern(/\S/)]],
      confirmPassword: ['', [Validators.required, Validators.pattern(/\S/)]],
    },
    { validators: this.passwordsMatch },
  );

  submit(): void {
    if (this.loading() || this.linkError()) return;

    this.formError.set('');
    if (this.form.invalid) {
      this.form.markAllAsTouched();
      return;
    }

    const body = { token: this.token, ...this.form.getRawValue() };
    this.loading.set(true);
    this.form.disable();

    this.auth
      .resetPassword(body)
      .pipe(takeUntilDestroyed(this.destroyRef))
      .subscribe({
        next: (res) => {
          this.toast.success(res.message);
          this.router.navigateByUrl('/login', { replaceUrl: true });
        },
        error: (err: HttpErrorResponse) => {
          this.form.enable();
          this.loading.set(false);
          this.showResetPasswordError(err);
        },
      });
  }

  private showResetPasswordError(err: HttpErrorResponse): void {
    if (err.status === 400) {
      const errors = err.error?.errors;
      if (err.error?.detail || errors?.Token || errors?.token) {
        this.linkError.set(err.error?.detail || 'This reset link is invalid. Please request a new one.');
        return;
      }

      for (const [name, control] of Object.entries(this.form.controls)) {
        const property = name.charAt(0).toUpperCase() + name.slice(1);
        const messages = errors?.[property] ?? errors?.[name];
        if (Array.isArray(messages) && messages.length) {
          control.setErrors({ server: messages.join(' ') });
          control.markAsTouched();
        }
      }
      if (this.form.valid) {
        this.formError.set('Check your password and try again.');
      }
      return;
    }

    this.formError.set(
      err.status === 0
        ? 'Cannot reach the server. Check your connection and try again.'
        : 'Something went wrong. Please try again.',
    );
  }

  private passwordsMatch(group: AbstractControl): ValidationErrors | null {
    const { newPassword, confirmPassword } = group.value;
    return newPassword && confirmPassword && newPassword !== confirmPassword
      ? { passwordMismatch: true }
      : null;
  }
}
