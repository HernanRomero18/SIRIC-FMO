import { Component, inject, OnInit, signal } from '@angular/core';
import { CommonModule } from '@angular/common';
import { RouterLink } from '@angular/router';
import { NavbarComponent } from '../../shared/navbar.component';
import { FooterComponent } from '../../shared/footer.component';
import { ApiService } from '../../core/api.service';
import { IncidenciaItem } from '../../core/models';
import { estadoCss, etiquetaEstado, fechaCorta } from '../../shared/format.utils';

@Component({
  selector: 'app-mis-incidencias',
  standalone: true,
  imports: [CommonModule, RouterLink, NavbarComponent, FooterComponent],
  templateUrl: './mis-incidencias.component.html'
})
export class MisIncidenciasComponent implements OnInit {
  private api = inject(ApiService);

  lista = signal<IncidenciaItem[]>([]);
  cargando = signal(true);
  errorCarga = signal('');
  seleccionadaId = signal<number | null>(null);
  /** En celular: muestra el detalle en lugar de la lista */
  vistaDetalleMovil = signal(false);

  estadoCss = estadoCss;
  etiquetaEstado = etiquetaEstado;
  fechaCorta = fechaCorta;

  itemActivo(): IncidenciaItem | null {
    const arr = this.lista();
    if (arr.length === 0) return null;
    const id = this.seleccionadaId();
    return arr.find((x) => x.idIncidencia === id) ?? arr[0];
  }

  seleccionar(item: IncidenciaItem): void {
    this.seleccionadaId.set(item.idIncidencia);
    if (window.matchMedia('(max-width: 940px)').matches) {
      this.vistaDetalleMovil.set(true);
      window.scrollTo({ top: 0 });
    }
  }

  volverALista(): void {
    this.vistaDetalleMovil.set(false);
    const id = this.seleccionadaId();
    setTimeout(() => document.getElementById(`item-${id}`)?.scrollIntoView({ block: 'center' }));
  }

  pasoActual(estado: string): number {
    if (estado === 'recibida') return 1;
    if (estado === 'asignada') return 2;
    if (estado === 'en proceso') return 3;
    if (estado === 'finalizada') return 4;
    return 1;
  }

  ngOnInit(): void {
    this.api.getMisIncidencias().subscribe({
      next: (data) => {
        this.lista.set(data);
        if (data.length > 0) this.seleccionadaId.set(data[0].idIncidencia);
        this.cargando.set(false);
      },
      error: (err) => {
        this.cargando.set(false);
        this.errorCarga.set(err?.error?.message || 'No se pudieron cargar sus reportes.');
      }
    });
  }
}
