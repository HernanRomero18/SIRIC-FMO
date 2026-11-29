import { inject } from '@angular/core';
import { CanActivateFn, Router } from '@angular/router';
import { AuthService } from './auth.service';
import { RolCodigo } from './models';

/** Exige una sesión iniciada. */
export const authGuard: CanActivateFn = () => {
  const auth = inject(AuthService);
  const router = inject(Router);
  if (auth.autenticado()) return true;
  return router.createUrlTree(['/login']);
};

/** Solo para quien no ha iniciado sesión (login y registro). */
export const guestGuard: CanActivateFn = () => {
  const auth = inject(AuthService);
  const router = inject(Router);
  const user = auth.usuario();
  if (auth.autenticado() && user) {
    return router.createUrlTree([auth.rutaInicioPorRol(user.rolCodigo)]);
  }
  return true;
};

/** Permite la ruta solo a los roles indicados; a los demás los regresa a su inicio con un aviso. */
export function roleGuard(permitidos: RolCodigo[]): CanActivateFn {
  return () => {
    const auth = inject(AuthService);
    const router = inject(Router);
    const user = auth.usuario();
    if (!auth.autenticado() || !user) {
      return router.createUrlTree(['/login']);
    }
    if (permitidos.includes(user.rolCodigo)) {
      return true;
    }
    auth.mostrarAccesoDenegado('No tiene permiso para abrir esa pantalla. Su rol no tiene acceso a esa función.');
    return router.createUrlTree([auth.rutaInicioPorRol(user.rolCodigo)]);
  };
}
