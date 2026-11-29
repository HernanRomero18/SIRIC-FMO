import { HttpInterceptorFn, HttpErrorResponse } from '@angular/common/http';
import { inject } from '@angular/core';
import { Router } from '@angular/router';
import { catchError, throwError } from 'rxjs';
import { AuthService } from './auth.service';

/**
 * Agrega el token a cada petición. Ante un 401 vuelve al inicio de sesión y, si la API no
 * responde o falla sin mensaje, deja un mensaje en español en err.error.message.
 */
export const authInterceptor: HttpInterceptorFn = (req, next) => {
  const auth = inject(AuthService);
  const router = inject(Router);
  const token = auth.getToken();

  const authReq = token
    ? req.clone({ setHeaders: { Authorization: `Bearer ${token}` } })
    : req;

  return next(authReq).pipe(
    catchError((err: HttpErrorResponse) => {
      if (err.status === 401 && !req.url.includes('/api/auth/login')) {
        const expired = Boolean(err.error?.expired);
        auth.limpiarLocal();
        router.navigate(['/login'], {
          queryParams: expired ? { expirada: '1' } : {}
        });
      }

      let mensaje: string | null = null;
      if (err.status === 0) {
        mensaje = 'No se pudo conectar con el servidor. Revise su conexión a internet e intente de nuevo.';
      } else if (err.status >= 500 && !err.error?.message) {
        mensaje = 'El servidor no pudo completar la operación. Intente de nuevo en unos minutos.';
      }

      if (mensaje) {
        return throwError(() => new HttpErrorResponse({
          error: { message: mensaje },
          status: err.status,
          statusText: err.statusText,
          url: err.url ?? undefined
        }));
      }
      return throwError(() => err);
    })
  );
};
