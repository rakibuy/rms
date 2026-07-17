import { Routes } from '@angular/router';
import { LoginComponent } from './login/login.component';
import { ForgotPasswordComponent } from './forgot-password/forgot-password.component';
import { ResetPasswordComponent } from './reset-password/reset-password.component';
import { ChangePasswordComponent } from './change-password/change-password.component';
import { ConfirmEmailComponent } from './confirm-email/confirm-email.component';

export default [
    { path: 'login',            component: LoginComponent },
    { path: 'forgot-password',  component: ForgotPasswordComponent },
    { path: 'reset-password',   component: ResetPasswordComponent },
    { path: 'change-password',  component: ChangePasswordComponent },
    { path: 'confirm-email',    component: ConfirmEmailComponent },
    { path: '',                 redirectTo: 'login', pathMatch: 'full' }
] as Routes;
