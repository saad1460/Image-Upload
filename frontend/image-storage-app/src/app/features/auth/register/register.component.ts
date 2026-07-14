import { Component, signal } from '@angular/core';
import { CommonModule } from '@angular/common';
import { ReactiveFormsModule, FormBuilder, Validators, AbstractControl } from '@angular/forms';
import { Router, RouterModule } from '@angular/router';
import { MatCardModule } from '@angular/material/card';
import { MatFormFieldModule } from '@angular/material/form-field';
import { MatInputModule } from '@angular/material/input';
import { MatButtonModule } from '@angular/material/button';
import { MatIconModule } from '@angular/material/icon';
import { MatSnackBar, MatSnackBarModule } from '@angular/material/snack-bar';
import { AuthService } from '../../../core/services/auth.service';

@Component({
  selector: 'app-register',
  standalone: true,
  imports: [
    CommonModule,
    ReactiveFormsModule,
    RouterModule,
    MatCardModule,
    MatFormFieldModule,
    MatInputModule,
    MatButtonModule,
    MatIconModule,
    MatSnackBarModule
  ],
  template: `
    <div class="auth-page">
      <mat-card class="auth-card">
        <mat-card-header>
          <mat-card-title>
            <mat-icon class="title-icon">person_add</mat-icon>
            Create Account
          </mat-card-title>
          <mat-card-subtitle>Sign up to start uploading images</mat-card-subtitle>
        </mat-card-header>

        <mat-card-content>
          <form [formGroup]="form" (ngSubmit)="submit()">
            <mat-form-field appearance="outline" class="full-width">
              <mat-label>Email</mat-label>
              <input matInput type="email" formControlName="email" autocomplete="email" />
              @if (form.get('email')?.hasError('required') && form.get('email')?.touched) {
                <mat-error>Email is required</mat-error>
              }
              @if (form.get('email')?.hasError('email')) {
                <mat-error>Enter a valid email</mat-error>
              }
            </mat-form-field>

            <mat-form-field appearance="outline" class="full-width">
              <mat-label>Password</mat-label>
              <input
                matInput
                [type]="showPassword() ? 'text' : 'password'"
                formControlName="password"
                autocomplete="new-password"
              />
              <button mat-icon-button matSuffix type="button"
                (click)="togglePassword()" aria-label="Toggle password visibility">
                <mat-icon>{{ showPassword() ? 'visibility_off' : 'visibility' }}</mat-icon>
              </button>
              @if (form.get('password')?.hasError('required') && form.get('password')?.touched) {
                <mat-error>Password is required</mat-error>
              }
              @if (form.get('password')?.hasError('minlength')) {
                <mat-error>Password must be at least 6 characters</mat-error>
              }
            </mat-form-field>

            @if (registered()) {
              <p class="success-text">
                <mat-icon>check_circle</mat-icon>
                Account created! Check your email to confirm, then sign in.
              </p>
            }

            <button
              mat-raised-button
              color="primary"
              class="full-width submit-btn"
              type="submit"
              [disabled]="form.invalid || loading() || registered()"
            >
              {{ loading() ? 'Creating account…' : 'Create Account' }}
            </button>
          </form>
        </mat-card-content>

        <mat-card-actions>
          <span>Already have an account?</span>
          <a routerLink="/login" mat-button color="primary">Sign In</a>
        </mat-card-actions>
      </mat-card>
    </div>
  `,
  styles: [`
    .auth-page { display: flex; align-items: center; justify-content: center; min-height: 100vh; background: #f5f5f5; }
    .auth-card { width: 100%; max-width: 400px; padding: 8px; }
    .title-icon { vertical-align: middle; margin-right: 8px; }
    .full-width { width: 100%; }
    .submit-btn { margin-top: 8px; padding: 8px 0; }
    .success-text { display: flex; align-items: center; gap: 8px; color: #2e7d32; font-size: 14px; margin-bottom: 8px; }
    mat-card-actions { padding: 0 16px 16px; display: flex; align-items: center; gap: 4px; }
  `]
})
export class RegisterComponent {
  form = this.fb.group({
    email: ['', [Validators.required, Validators.email]],
    password: ['', [Validators.required, Validators.minLength(6)]]
  });

  loading = signal(false);
  showPassword = signal(false);
  registered = signal(false);

  constructor(
    private fb: FormBuilder,
    private authService: AuthService,
    private router: Router,
    private snackBar: MatSnackBar
  ) {}

  togglePassword() {
    this.showPassword.set(!this.showPassword());
  }

  async submit() {
    if (this.form.invalid) return;
    this.loading.set(true);

    try {
      await this.authService.signUpWithEmail(
        this.form.value.email!,
        this.form.value.password!
      );
      this.registered.set(true);
      // If email confirmation is disabled in Supabase, go straight to gallery
      if (this.authService.isAuthenticated()) {
        this.router.navigate(['/gallery']);
      }
    } catch (error: any) {
      this.snackBar.open(error.message ?? 'Registration failed.', 'Close', { duration: 5000 });
    } finally {
      this.loading.set(false);
    }
  }
}
