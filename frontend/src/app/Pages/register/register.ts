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
import { Router } from '@angular/router';
import { AuthService } from '../../core/services/auth.service';
import { ToastService } from '../../core/services/toast.service';

@Component({
  imports: [ReactiveFormsModule],
  selector: 'app-register',
  styleUrl: './register.css',
  templateUrl: './register.html',
})
export class Register {
  private readonly fb = inject(FormBuilder);
  private readonly auth = inject(AuthService);
  private readonly router = inject(Router);
  private readonly toast = inject(ToastService);
  private readonly destroyRef = inject(DestroyRef);

  readonly loading = signal(false);
  readonly formError = signal('');

  readonly form = this.fb.nonNullable.group(
    {
      fullName: ['', [Validators.required, Validators.maxLength(150), Validators.pattern(/\S/)]],
      email: ['', [Validators.required, Validators.email, Validators.maxLength(256)]],
      phoneNumber: ['', [Validators.required, Validators.maxLength(30), Validators.pattern(/\S/)]],
      password: ['', [Validators.required, Validators.minLength(8), Validators.pattern(/\S/)]],
      confirmPassword: ['', [Validators.required, Validators.pattern(/\S/)]],
    },
    { validators: this.passwordsMatch },
  );

  submit(): void {
    if (this.loading()) return;

    this.formError.set('');
    if (this.form.invalid) {
      this.form.markAllAsTouched();
      return;
    }

    const body = this.form.getRawValue();
    this.loading.set(true);
    this.form.disable();

    this.auth
      .register(body)
      .pipe(takeUntilDestroyed(this.destroyRef))
      .subscribe({
        next: () => {
          this.toast.success('Account created. Log in to continue.');
          this.router.navigateByUrl('/login');
        },
        error: (err: HttpErrorResponse) => {
          this.form.enable();
          this.loading.set(false);
          this.showRegistrationError(err);
        },
      });
  }

  private showRegistrationError(err: HttpErrorResponse): void {
    if (err.status === 409) {
      const email = this.form.controls.email;
      email.setErrors({ server: 'This email is already registered.' });
      email.markAsTouched();
      return;
    }

    if (err.status === 400) {
      const errors = err.error?.errors;
      for (const [name, control] of Object.entries(this.form.controls)) {
        // FluentValidation uses DTO property names, e.g. PhoneNumber for phoneNumber.
        const property = name.charAt(0).toUpperCase() + name.slice(1);
        const messages = errors?.[property] ?? errors?.[name];
        if (Array.isArray(messages) && messages.length) {
          control.setErrors({ server: messages.join(' ') });
          control.markAsTouched();
        }
      }
      if (this.form.valid) {
        this.formError.set('Check your registration details and try again.');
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
    const { password, confirmPassword } = group.value;
    return password && confirmPassword && password !== confirmPassword
      ? { passwordMismatch: true }
      : null;
  }
}
