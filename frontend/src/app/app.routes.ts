import { Routes } from '@angular/router';
import { authGuard, guestGuard, roleGuard } from './core/guards';

/** Rutas de la aplicación: cada pantalla se carga bajo demanda y los guards la protegen según el rol. */
export const routes: Routes = [
  { path: '', pathMatch: 'full', redirectTo: 'login' },
  {
    path: 'login',
    canActivate: [guestGuard],
    loadComponent: () => import('./pages/login/login.component').then((m) => m.LoginComponent)
  },
  {
    path: 'registro',
    canActivate: [guestGuard],
    loadComponent: () => import('./pages/registro/registro.component').then((m) => m.RegistroComponent)
  },
  {
    path: 'panel',
    canActivate: [roleGuard(['supervisor', 'admin-df', 'admin-mant'])],
    loadComponent: () => import('./pages/panel/panel.component').then((m) => m.PanelComponent)
  },
  {
    path: 'nueva-incidencia',
    canActivate: [roleGuard(['reportante', 'supervisor'])],
    loadComponent: () =>
      import('./pages/nueva-incidencia/nueva-incidencia.component').then((m) => m.NuevaIncidenciaComponent)
  },
  {
    path: 'comprobante/:id',
    canActivate: [authGuard],
    loadComponent: () => import('./pages/comprobante/comprobante.component').then((m) => m.ComprobanteComponent)
  },
  {
    path: 'mis-incidencias',
    canActivate: [roleGuard(['reportante', 'supervisor'])],
    loadComponent: () =>
      import('./pages/mis-incidencias/mis-incidencias.component').then((m) => m.MisIncidenciasComponent)
  },
  {
    path: 'incidencia/:id',
    canActivate: [authGuard],
    loadComponent: () =>
      import('./pages/detalle-incidencia/detalle-incidencia.component').then((m) => m.DetalleIncidenciaComponent)
  },
  {
    path: 'historial',
    canActivate: [roleGuard(['supervisor', 'admin-df', 'admin-mant'])],
    loadComponent: () => import('./pages/historial/historial.component').then((m) => m.HistorialComponent)
  },
  {
    path: 'estadisticas',
    canActivate: [roleGuard(['supervisor', 'admin-df', 'admin-mant'])],
    loadComponent: () => import('./pages/estadisticas/estadisticas.component').then((m) => m.EstadisticasComponent)
  },
  {
    path: 'notificaciones',
    canActivate: [roleGuard(['supervisor', 'admin-df', 'admin-mant'])],
    loadComponent: () =>
      import('./pages/notificaciones/notificaciones.component').then((m) => m.NotificacionesComponent)
  },
  {
    path: 'cuentas',
    canActivate: [roleGuard(['admin-df'])],
    loadComponent: () => import('./pages/cuentas/cuentas.component').then((m) => m.CuentasComponent)
  },
  {
    path: 'cambiar-contrasena',
    canActivate: [authGuard],
    loadComponent: () =>
      import('./pages/cambiar-contrasena/cambiar-contrasena.component').then((m) => m.CambiarContrasenaComponent)
  },
  { path: '**', redirectTo: 'login' }
];
