import { Component, computed, inject, OnDestroy, OnInit, signal } from '@angular/core';
import { CommonModule } from '@angular/common';
import { FormsModule } from '@angular/forms';
import { ActivatedRoute, RouterLink } from '@angular/router';
import { NavbarComponent } from '../../shared/navbar.component';
import { FooterComponent } from '../../shared/footer.component';
import { AuthService } from '../../core/auth.service';
import { ApiService } from '../../core/api.service';
import { DetalleIncidenciaResponse, LineaTiempoItem } from '../../core/models';
import {
  estadoCss,
  etiquetaEstado,
  etiquetaUrgencia,
  fechaCorta,
  fechaHoraLarga,
  urgenciaCss
} from '../../shared/format.utils';

@Component({
  selector: 'app-detalle-incidencia',
  standalone: true,
  imports: [CommonModule, FormsModule, RouterLink, NavbarComponent, FooterComponent],
  templateUrl: './detalle-incidencia.component.html'
})
export class DetalleIncidenciaComponent implements OnInit, OnDestroy {
  private route = inject(ActivatedRoute);
  private api = inject(ApiService);
  private auth = inject(AuthService);

  rol = computed(() => this.auth.usuario()?.rolCodigo ?? 'reportante');
  esReportante = computed(() => this.rol() === 'reportante');

  data = signal<DetalleIncidenciaResponse | null>(null);
  fotoUrls = signal<Record<number, string>>({});
  fotoError = signal(false);
  cargando = signal(true);
  errorCarga = signal('');

  procesando = signal(false);
  mensajeExito = signal('');
  mensajeErrorAccion = signal('');

  urgenciaSeleccionada = 'alta';
  unidadSeleccionada = '';
  criterioDescarte = '';

  conformeValor = true;
  observacionConformidad = '';

  nuevoEstadoAdmin = '';
  notaAsignacion = '';
  criterioAdmin = '';

  estadoCss = estadoCss;
  etiquetaEstado = etiquetaEstado;
  urgenciaCss = urgenciaCss;
  etiquetaUrgencia = etiquetaUrgencia;
  fechaCorta = fechaCorta;
  fechaHoraLarga = fechaHoraLarga;

  ngOnInit(): void {
    this.route.paramMap.subscribe((params) => {
      const id = params.get('id');
      if (id) this.cargar(id);
    });
  }

  cargar(idOrRef: string | number): void {
    this.cargando.set(true);
    this.errorCarga.set('');
    this.api.getDetalle(idOrRef).subscribe({
      next: (res) => {
        this.data.set(res);
        this.cargarFotos(res);
        this.urgenciaSeleccionada = res.incidencia.urgencia || res.incidencia.urgenciaPropuesta || 'media';
        this.unidadSeleccionada = res.incidencia.unidadDestino || '';
        this.nuevoEstadoAdmin = '';
        this.criterioAdmin = '';
        this.notaAsignacion = '';
        this.cargando.set(false);
      },
      error: (err) => {
        this.cargando.set(false);
        this.errorCarga.set(err?.error?.message || 'No se pudo cargar la incidencia.');
      }
    });
  }

  ngOnDestroy(): void {
    this.liberarFotos();
  }

  puede(accion: string): boolean {
    return this.data()?.accionesPermitidas?.includes(accion) ?? false;
  }

  imprimir(): void {
    window.print();
  }

  private cargarFotos(res: DetalleIncidenciaResponse): void {
    this.liberarFotos();
    this.fotoError.set(false);
    for (const ev of res.evidencias) {
      this.api.getEvidencia(ev.url).subscribe({
        next: (blob) => {
          const url = URL.createObjectURL(blob);
          this.fotoUrls.update((m) => ({ ...m, [ev.idEvidencia]: url }));
        },
        error: () => this.fotoError.set(true)
      });
    }
  }

  private liberarFotos(): void {
    Object.values(this.fotoUrls()).forEach((u) => URL.revokeObjectURL(u));
    this.fotoUrls.set({});
  }

  limpiarMensajes(): void {
    this.mensajeExito.set('');
    this.mensajeErrorAccion.set('');
  }

  guardarUrgencia(event: Event): void {
    event.preventDefault();
    const id = this.data()?.incidencia.idIncidencia;
    if (!id) return;
    this.limpiarMensajes();
    this.procesando.set(true);

    this.api.asignarUrgencia(id, this.urgenciaSeleccionada).subscribe({
      next: (res) => {
        this.procesando.set(false);
        this.mensajeExito.set(res.message);
        this.cargar(id);
      },
      error: (err) => {
        this.procesando.set(false);
        this.mensajeErrorAccion.set(err?.error?.message || 'No se pudo actualizar la urgencia.');
      }
    });
  }

  redirigirReporte(event: Event): void {
    event.preventDefault();
    const id = this.data()?.incidencia.idIncidencia;
    if (!id) return;
    this.limpiarMensajes();
    if (!this.unidadSeleccionada) {
      this.mensajeErrorAccion.set('Elija la unidad que atenderá el reporte.');
      return;
    }
    this.procesando.set(true);
    this.api.redirigir(id, this.unidadSeleccionada).subscribe({
      next: (res) => {
        this.procesando.set(false);
        this.mensajeExito.set(res.message);
        this.auth.sincronizarSesion();
        this.cargar(id);
      },
      error: (err) => {
        this.procesando.set(false);
        this.mensajeErrorAccion.set(err?.error?.message || 'No se pudo redirigir el reporte.');
      }
    });
  }

  descartarSupervisor(event: Event): void {
    event.preventDefault();
    const id = this.data()?.incidencia.idIncidencia;
    if (!id) return;
    this.limpiarMensajes();
    if (this.criterioDescarte.trim().length < 10) {
      this.mensajeErrorAccion.set('El motivo del descarte debe tener al menos 10 caracteres.');
      return;
    }
    this.procesando.set(true);
    this.api.cambiarEstado(id, 'descartada', this.criterioDescarte.trim()).subscribe({
      next: () => {
        this.procesando.set(false);
        this.criterioDescarte = '';
        this.mensajeExito.set('Reporte descartado. Como no se había redirigido a ninguna unidad, queda cerrado y no se puede reabrir.');
        this.cargar(id);
      },
      error: (err) => {
        this.procesando.set(false);
        this.mensajeErrorAccion.set(err?.error?.message || 'No se pudo descartar el reporte.');
      }
    });
  }

  enviarConformidad(event: Event): void {
    event.preventDefault();
    const id = this.data()?.incidencia.idIncidencia;
    if (!id) return;
    this.limpiarMensajes();
    if (!this.conformeValor && this.observacionConformidad.trim().length < 5) {
      this.mensajeErrorAccion.set('Indique qué falta o qué sigue mal antes de reabrir la incidencia.');
      return;
    }
    this.procesando.set(true);
    this.api.registrarConformidad(id, this.conformeValor, this.observacionConformidad).subscribe({
      next: (res) => {
        this.procesando.set(false);
        this.observacionConformidad = '';
        this.mensajeExito.set(res.message);
        this.auth.sincronizarSesion();
        this.cargar(id);
      },
      error: (err) => {
        this.procesando.set(false);
        this.mensajeErrorAccion.set(err?.error?.message || 'No se pudo registrar la conformidad.');
      }
    });
  }

  reabrirIncidencia(): void {
    const id = this.data()?.incidencia.idIncidencia;
    if (!id) return;
    this.limpiarMensajes();
    this.procesando.set(true);
    this.api.cambiarEstado(id, 'en proceso').subscribe({
      next: () => {
        this.procesando.set(false);
        this.mensajeExito.set('Incidencia reabierta en estado en proceso.');
        this.cargar(id);
      },
      error: (err) => {
        this.procesando.set(false);
        this.mensajeErrorAccion.set(err?.error?.message || 'No se pudo reabrir la incidencia.');
      }
    });
  }

  delegarAMantenimiento(): void {
    const id = this.data()?.incidencia.idIncidencia;
    if (!id) return;
    this.limpiarMensajes();
    this.procesando.set(true);
    this.api.redirigir(id, 'Mantenimiento').subscribe({
      next: () => {
        this.procesando.set(false);
        this.mensajeExito.set('Reporte delegado a Mantenimiento. Ya aparece en su panel.');
        this.auth.sincronizarSesion();
        this.cargar(id);
      },
      error: (err) => {
        this.procesando.set(false);
        this.mensajeErrorAccion.set(err?.error?.message || 'No se pudo delegar el reporte.');
      }
    });
  }

  asignarDirectoAdmin(): void {
    const id = this.data()?.incidencia.idIncidencia;
    if (!id) return;
    this.limpiarMensajes();
    this.procesando.set(true);
    this.api.cambiarEstado(id, 'asignada', undefined, 'Atendido directamente por Desarrollo Físico.').subscribe({
      next: () => {
        this.procesando.set(false);
        this.mensajeExito.set('Estado actualizado a asignada.');
        this.cargar(id);
      },
      error: (err) => {
        this.procesando.set(false);
        this.mensajeErrorAccion.set(err?.error?.message || 'No se pudo asignar el reporte.');
      }
    });
  }

  guardarEstadoAdmin(event: Event): void {
    event.preventDefault();
    const id = this.data()?.incidencia.idIncidencia;
    if (!id) return;
    this.limpiarMensajes();

    if (!this.nuevoEstadoAdmin) {
      this.mensajeErrorAccion.set('Elija el nuevo estado.');
      return;
    }

    const cierra = this.nuevoEstadoAdmin === 'finalizada' || this.nuevoEstadoAdmin === 'descartada';
    if (cierra && this.criterioAdmin.trim().length < 10) {
      this.mensajeErrorAccion.set('El criterio de cierre debe tener al menos 10 caracteres.');
      return;
    }

    this.procesando.set(true);
    this.api.cambiarEstado(
      id,
      this.nuevoEstadoAdmin,
      cierra ? this.criterioAdmin.trim() : undefined,
      this.nuevoEstadoAdmin === 'asignada' && this.notaAsignacion.trim() ? this.notaAsignacion.trim() : undefined
    ).subscribe({
      next: (res) => {
        this.procesando.set(false);
        this.mensajeExito.set(res.message);
        this.auth.sincronizarSesion();
        this.cargar(id);
      },
      error: (err) => {
        this.procesando.set(false);
        this.mensajeErrorAccion.set(err?.error?.message || 'No se pudo cambiar el estado.');
      }
    });
  }

  transicionesAdmin(estado: string): { valor: string; etiqueta: string }[] {
    switch (estado) {
      case 'recibida':
        return [
          { valor: 'asignada', etiqueta: 'Asignada' },
          { valor: 'descartada', etiqueta: 'Descartada' }
        ];
      case 'asignada':
        return [
          { valor: 'en proceso', etiqueta: 'En proceso' },
          { valor: 'descartada', etiqueta: 'Descartada' }
        ];
      case 'en proceso':
        return [
          { valor: 'finalizada', etiqueta: 'Finalizada' },
          { valor: 'descartada', etiqueta: 'Descartada' }
        ];
      default:
        return [];
    }
  }

  cambiosEstadoSolo(items: LineaTiempoItem[]): LineaTiempoItem[] {
    return items.filter((i) => i.tipo === 'estado' || i.tipo === 'conformidad');
  }

  claseLineaTiempo(h: LineaTiempoItem): string {
    if (h.tipo === 'urgencia') return 'lt--urgencia';
    if (h.tipo === 'redireccion' || h.tipo === 'delegacion') return 'lt--unidad';
    if (h.comentario?.includes('Reapertura') || h.detalle === 'No conforme') return 'lt--reapertura';
    return '';
  }

  tituloLineaTiempo(h: LineaTiempoItem): string {
    if (h.tipo === 'urgencia') {
      const partes = h.detalle.split('→');
      return `Urgencia: ${(partes[1] || h.detalle).trim()}`;
    }
    if (h.tipo === 'redireccion') {
      const partes = h.detalle.split('→');
      return `Redirigida a ${(partes[1] || h.detalle).trim()}`;
    }
    if (h.tipo === 'delegacion') {
      const partes = h.detalle.split('→');
      return `Delegada a ${(partes[1] || h.detalle).trim()}`;
    }
    if (h.tipo === 'estado') {
      const partes = h.detalle.split('→');
      const destino = (partes[1] || h.detalle).trim();
      return destino.charAt(0).toUpperCase() + destino.slice(1);
    }
    return h.detalle;
  }

  mensajeProgresoReportante(estado: string, unidad?: string | null): string {
    const u = unidad || 'Servicios Generales';
    switch (estado) {
      case 'recibida':
        return 'Su reporte fue recibido y está en revisión para asignarle urgencia y unidad de atención.';
      case 'asignada':
        return `${u} ya designó al personal que hará la reparación. Le avisaremos aquí cuando empiece el trabajo.`;
      case 'en proceso':
        return `El personal técnico de ${u} ya está trabajando en la reparación de este daño.`;
      case 'finalizada':
        return `El trabajo de reparación fue marcado como finalizado por ${u}.`;
      default:
        return '';
    }
  }
}