import { Routes, Router } from '@angular/router';
import { LoginComponent } from './pages/login/login.component';
import { RegisterComponent } from './pages/register/register.component';
import { SubmissionFormComponent } from './components/submission-form/submission-form';
import { inject } from '@angular/core';
import { AuthService } from './services/auth.service';

export const routes: Routes = [
  { path: 'login', component: LoginComponent },
  { path: 'register', component: RegisterComponent },
  { 
    path: '', 
    component: SubmissionFormComponent,
    canActivate: [() => {
      const authService = inject(AuthService);
      const router = inject(Router);
      if (authService.isLoggedIn()) return true;
      return router.createUrlTree(['/login']);
    }]
  },
  { path: '**', redirectTo: '' }
];
