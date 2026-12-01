import { inject } from '@angular/core';
import { Routes, Router, CanActivateFn, CanDeactivateFn } from '@angular/router';
import { CompanyArea } from './Features/company/company-area/company-area';
import { MainArea } from './structure/main-area/main-area';
import { authGuard } from './core/auth/auth.guard';
import { AuthService } from './core/auth/auth.service';
import { WorkspaceChangesService } from './shared/workspace-changes.service';

const confirmWorkspaceChanges: CanActivateFn = () => inject(WorkspaceChangesService).confirmDiscard();
const confirmLeavingWorkspace: CanDeactivateFn<unknown> = () => inject(WorkspaceChangesService).confirmDiscard();

// Inline guard for root URL '/'
export const rootRedirectGuard: CanActivateFn = () => {
    const authService = inject(AuthService);
    const router = inject(Router);

    if (authService.isAuthenticated()) {
        return router.createUrlTree(['/companies']);
    }

    return router.createUrlTree(['/home']);
};

export const routes: Routes = [
    // Root URL -> Smart redirect
    {
        path: '',
        canActivate: [rootRedirectGuard],
        children: []
    },

    // Public Landing Page
    {
        path: 'home',
        loadComponent: () => import('./Features/landing-page/landing-page').then((m) => m.LandingPage)
    },

    // Protected Main App Area
    {
        path: 'companies',
        component: MainArea,
        canActivate: [authGuard],
        canDeactivate: [confirmLeavingWorkspace],
        children: [
            {
                path: ':id',
                component: CompanyArea,
                canActivate: [confirmWorkspaceChanges],
                canDeactivate: [confirmLeavingWorkspace],
            },
        ],
    },

    // Login Page
    {
        path: 'login',
        loadComponent: () => import('./Features/login/login-form/login-form').then((m) => m.LoginForm),
    },

    // Registration Page
    {
        path: 'signup',
        loadComponent: () => import('./Features/register/register').then((m) => m.Register),
    },

    // Password reset
    {
        path: 'forgot-password',
        loadComponent: () => import('./Features/forgot-password/forgot-password').then((m) => m.ForgotPassword),
    },
    {
        path: 'reset-password',
        loadComponent: () => import('./Features/reset-password/reset-password').then((m) => m.ResetPassword),
    },

    // Wildcard fallback
    {
        path: '**',
        redirectTo: '',
    }
];