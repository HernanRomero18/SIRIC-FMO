import { Injectable, signal, computed } from '@angular/core';
import { HttpClient } from '@angular/common/http';
import { Router } from '@angular/router';
import { tap } from 'rxjs';
import { LoginResponse, UsuarioSesion } from './models';

const TOKEN_KEY = 'fmo_incidencias_token';
const USER_KEY = 'fmo_incidencias_user';

/** Sesión del usuario: login, registro, cierre por inactividad y consulta de avisos cada 30 s. */
@Injectable({ providedIn: 'root' })
export class AuthService {
  private readonly _usuario = signal<UsuarioSesion | null>(this.loadStoredUser());
  private readonly _sinLeer = signal<number>(0);
  private readonly _avisoAcceso = signal<string>('');

  readonly usuario = this._usuario.asReadonly();
  readonly sinLeer = this._sinLeer.asReadonly();
  readonly avisoAcceso = this._avisoAcceso.asReadonly();
  readonly autenticado = computed(() => !!this._usuario() && !!this.getToken());

  private inactivityTimer: any = null;
  private pollTimer: any = null;
  private escuchandoActividad = false;
  private readonly INACTIVITY_MS = 30 * 60 * 1000;

  constructor(private http: HttpClient, private router: Router) {
    if (this.autenticado()) {
      this.iniciarControlesSesion();
      this.sincronizarSesion();
    }
  }

  getToken(): string | null {
    return localStorage.getItem(TOKEN_KEY);
  }

  private loadStoredUser(): UsuarioSesion | null {
    try {
      const raw = localStorage.getItem(USER_KEY);
      return raw ? JSON.parse(raw) : null;
    } catch {
      return null;
    }
  }

  login(correo: string, contrasena: string) {
    return this.http.post<LoginResponse>('/api/auth/login', { correo, contrasena }).pipe(
      tap((res) => {
        localStorage.setItem(TOKEN_KEY, res.token);
        localStorage.setItem(USER_KEY, JSON.stringify(res.usuario));
        this._usuario.set(res.usuario);
        this._sinLeer.set(res.sinLeer ?? 0);
        this.iniciarControlesSesion();
      })
    );
  }

  register(payload: {
    nombre: string;
    apellido: string;
    correo: string;
    tipoComunidad: string;
    departamento: string;
    contrasena: string;
  }) {
    return this.http.post<{ idUsuario: number; message: string }>('/api/auth/register', payload);
  }

  /** Actualiza el usuario y el contador de avisos sin renovar la actividad en el servidor. */
  sincronizarSesion(): void {
    if (!this.getToken()) return;
    this.http.get<{ usuario: UsuarioSesion; sinLeer: number }>('/api/auth/me').subscribe({
      next: (res) => {
        localStorage.setItem(USER_KEY, JSON.stringify(res.usuario));
        this._usuario.set(res.usuario);
        this._sinLeer.set(res.sinLeer ?? 0);
      },
      error: () => {}
    });
  }

  mostrarAccesoDenegado(mensaje: string): void {
    this._avisoAcceso.set(mensaje);
  }

  cerrarAvisoAcceso(): void {
    this._avisoAcceso.set('');
  }

  actualizarContadorSinLeer(valor: number): void {
    this._sinLeer.set(Math.max(0, valor));
  }

  rutaInicioPorRol(rolCodigo?: string): string {
    return rolCodigo === 'reportante' ? '/mis-incidencias' : '/panel';
  }

  cerrarSesion(expirada = false): void {
    const token = this.getToken();
    if (token) {
      this.http.delete('/api/auth/sesion').subscribe({ error: () => {} });
    }
    this.limpiarLocal();
    this.router.navigate(['/login'], {
      queryParams: expirada ? { expirada: '1' } : {}
    });
  }

  limpiarLocal(): void {
    localStorage.removeItem(TOKEN_KEY);
    localStorage.removeItem(USER_KEY);
    this._usuario.set(null);
    this._sinLeer.set(0);
    this._avisoAcceso.set('');
    if (this.inactivityTimer) clearTimeout(this.inactivityTimer);
    if (this.pollTimer) clearInterval(this.pollTimer);
  }

  private iniciarControlesSesion(): void {
    if (this.inactivityTimer) clearTimeout(this.inactivityTimer);
    if (this.pollTimer) clearInterval(this.pollTimer);

    if (!this.escuchandoActividad) {
      ['click', 'keydown', 'scroll', 'touchstart'].forEach((ev) => {
        document.addEventListener(ev, () => this.reiniciarInactividad(), { passive: true });
      });
      this.escuchandoActividad = true;
    }
    this.reiniciarInactividad();

    this.pollTimer = setInterval(() => {
      if (this.autenticado()) {
        this.sincronizarSesion();
      }
    }, 30000);
  }

  /** Cierra la sesión tras 30 minutos sin clics, teclas ni desplazamiento. */
  private reiniciarInactividad(): void {
    if (!this.autenticado()) return;
    clearTimeout(this.inactivityTimer);
    this.inactivityTimer = setTimeout(() => {
      this.cerrarSesion(true);
    }, this.INACTIVITY_MS);
  }
}
