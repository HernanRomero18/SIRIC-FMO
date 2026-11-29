import { Component, computed, inject, signal } from '@angular/core';
import { CommonModule } from '@angular/common';
import { RouterLink, RouterLinkActive } from '@angular/router';
import { AuthService } from '../core/auth.service';

interface NavLinkItem {
  ruta: string;
  etiqueta: string;
  esAvisos?: boolean;
}

@Component({
  selector: 'app-navbar',
  standalone: true,
  imports: [CommonModule, RouterLink, RouterLinkActive],
  templateUrl: './navbar.component.html'
})
export class NavbarComponent {
  private auth = inject(AuthService);

  usuario = this.auth.usuario;
  sinLeer = this.auth.sinLeer;
  avisoAcceso = this.auth.avisoAcceso;
  menuAbierto = signal(false);

  rutaInicio = computed(() => this.auth.rutaInicioPorRol(this.usuario()?.rolCodigo));

  detalleRol = computed(() => {
    const u = this.usuario();
    if (!u) return '';
    switch (u.rolCodigo) {
      case 'supervisor':
        return 'Supervisor · Servicios Generales';
      case 'admin-df':
        return 'Administrador · Desarrollo Físico';
      case 'admin-mant':
        return 'Administrador · Mantenimiento';
      default:
        return `Reportante · ${u.departamento}`;
    }
  });

  menuItems = computed<NavLinkItem[]>(() => {
    const rol = this.usuario()?.rolCodigo;
    switch (rol) {
      case 'supervisor':
        return [
          { ruta: '/panel', etiqueta: 'Seguimiento y panel' },
          { ruta: '/nueva-incidencia', etiqueta: 'Registrar incidencia' },
          { ruta: '/mis-incidencias', etiqueta: 'Mis reportes' },
          { ruta: '/historial', etiqueta: 'Historial' },
          { ruta: '/estadisticas', etiqueta: 'Estadísticas' },
          { ruta: '/notificaciones', etiqueta: 'Avisos', esAvisos: true }
        ];
      case 'admin-df':
        return [
          { ruta: '/panel', etiqueta: 'Seguimiento y panel' },
          { ruta: '/historial', etiqueta: 'Historial' },
          { ruta: '/estadisticas', etiqueta: 'Estadísticas' },
          { ruta: '/notificaciones', etiqueta: 'Avisos', esAvisos: true },
          { ruta: '/cuentas', etiqueta: 'Cuentas' }
        ];
      case 'admin-mant':
        return [
          { ruta: '/panel', etiqueta: 'Seguimiento y panel' },
          { ruta: '/historial', etiqueta: 'Historial' },
          { ruta: '/estadisticas', etiqueta: 'Estadísticas' },
          { ruta: '/notificaciones', etiqueta: 'Avisos', esAvisos: true }
        ];
      default:
        return [
          { ruta: '/nueva-incidencia', etiqueta: 'Registrar incidencia' },
          { ruta: '/mis-incidencias', etiqueta: 'Seguimiento de incidencias' }
        ];
    }
  });

  cerrarAviso(): void {
    this.auth.cerrarAvisoAcceso();
  }

  salir(event: Event): void {
    event.preventDefault();
    this.auth.cerrarSesion(false);
  }
}