import { Component, inject, OnDestroy, OnInit, signal } from '@angular/core';
import { CommonModule } from '@angular/common';
import { RouterLink } from '@angular/router';
import { NavbarComponent } from '../../shared/navbar.component';
import { FooterComponent } from '../../shared/footer.component';
import { ApiService } from '../../core/api.service';
import { AuthService } from '../../core/auth.service';
import { NotificacionItem } from '../../core/models';
import { fechaHoraCorta } from '../../shared/format.utils';

@Component({
  selector: 'app-notificaciones',
  standalone: true,
  imports: [CommonModule, RouterLink, NavbarComponent, FooterComponent],
  templateUrl: './notificaciones.component.html'
})
export class NotificacionesComponent implements OnInit, OnDestroy {
  private api = inject(ApiService);
  private auth = inject(AuthService);

  lista = signal<NotificacionItem[]>([]);
  cargando = signal(true);
  errorCarga = signal('');
  private recarga: ReturnType<typeof setInterval> | null = null;

  fechaHoraCorta = fechaHoraCorta;

  ngOnInit(): void {
    this.cargar();
    this.recarga = setInterval(() => this.cargar(false), 30000);
  }

  ngOnDestroy(): void {
    if (this.recarga) clearInterval(this.recarga);
  }

  cargar(mostrarCarga = true): void {
    if (mostrarCarga) this.cargando.set(true);
    this.api.getNotificaciones().subscribe({
      next: (data) => {
        this.lista.set(data);
        const sinLeer = data.filter((x) => !x.leida).length;
        this.auth.actualizarContadorSinLeer(sinLeer);
        this.errorCarga.set('');
        this.cargando.set(false);
      },
      error: (err) => {
        this.cargando.set(false);
        this.errorCarga.set(err?.error?.message || 'No se pudieron cargar los avisos.');
      }
    });
  }

  marcarUna(n: NotificacionItem): void {
    if (n.leida) return;
    this.api.marcarNotificacionLeida(n.idNotificacion).subscribe({
      next: () => {
        n.leida = true;
        this.auth.actualizarContadorSinLeer(this.lista().filter((x) => !x.leida).length);
      }
    });
  }

  marcarTodas(): void {
    this.api.marcarTodasLeidas().subscribe({
      next: () => {
        this.lista.update((arr) => arr.map((x) => ({ ...x, leida: true })));
        this.auth.actualizarContadorSinLeer(0);
      }
    });
  }
}
