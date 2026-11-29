import { Component, computed, inject, OnInit, signal } from '@angular/core';
import { CommonModule } from '@angular/common';
import { FormsModule } from '@angular/forms';
import { RouterLink } from '@angular/router';
import { NavbarComponent } from '../../shared/navbar.component';
import { FooterComponent } from '../../shared/footer.component';
import { AuthService } from '../../core/auth.service';
import { ApiService } from '../../core/api.service';
import { IncidenciaItem } from '../../core/models';
import { estadoCss, etiquetaEstado, etiquetaUrgencia, fechaCorta, horaCorta, urgenciaCss } from '../../shared/format.utils';

@Component({
  selector: 'app-panel',
  standalone: true,
  imports: [CommonModule, FormsModule, RouterLink, NavbarComponent, FooterComponent],
  templateUrl: './panel.component.html'
})
export class PanelComponent implements OnInit {
  private auth = inject(AuthService);
  private api = inject(ApiService);

  rol = computed(() => this.auth.usuario()?.rolCodigo ?? 'supervisor');
  todas = signal<IncidenciaItem[]>([]);
  cargando = signal(true);
  errorCarga = signal('');
  seleccionadaId = signal<number | null>(null);

  chipActivo = signal<string | null>(null);
  /** En celular: muestra el detalle en lugar de la lista */
  vistaDetalleMovil = signal(false);
  /** En celular: muestra los filtros además de la búsqueda */
  filtrosAbiertos = signal(false);
  buscar = '';
  filtroEstado = '';
  filtroUrgencia = '';
  filtroUnidad = '';
  filtroDesde = '';
  filtroHasta = '';

  ordenColumna = signal<'urgencia' | 'fecha' | 'estado' | 'ref'>('urgencia');
  ordenAsc = signal(true);

  estadoCss = estadoCss;
  etiquetaEstado = etiquetaEstado;
  urgenciaCss = urgenciaCss;
  etiquetaUrgencia = etiquetaUrgencia;
  fechaCorta = fechaCorta;
  horaCorta = horaCorta;

  countAbiertas = computed(() => this.todas().filter((i) => i.estado !== 'finalizada' && i.estado !== 'descartada').length);
  countSinUnidad = computed(() => this.todas().filter((i) => !i.unidadDestino && i.estado !== 'descartada').length);
  countAlta = computed(() => this.todas().filter((i) => this.esUrgenciaAlta(i)).length);
  countConformidad = computed(() => this.todas().filter((i) => i.pendienteConformidad).length);

  filtradas(): IncidenciaItem[] {
    const q = this.buscar.trim().toLowerCase();
    const chip = this.chipActivo();

    const lista = this.todas().filter((i) => {
      if (this.filtroEstado && i.estado !== this.filtroEstado) return false;
      if (this.filtroUrgencia === 'sin' && i.urgencia) return false;
      if (this.filtroUrgencia && this.filtroUrgencia !== 'sin' && i.urgencia !== this.filtroUrgencia) return false;
      if (this.filtroUnidad === 'sin' && i.unidadDestino) return false;
      if (this.filtroUnidad && this.filtroUnidad !== 'sin' && i.unidadDestino !== this.filtroUnidad) return false;

      const fechaIso = i.fechaRegistro.slice(0, 10);
      if (this.filtroDesde && fechaIso < this.filtroDesde) return false;
      if (this.filtroHasta && fechaIso > this.filtroHasta) return false;

      if (q) {
        const blob = `${i.numeroReferencia} ${i.categoria} ${i.edificio} ${i.espacio} ${i.reportante}`.toLowerCase();
        if (!blob.includes(q)) return false;
      }

      if (chip === 'abiertas' && (i.estado === 'finalizada' || i.estado === 'descartada')) return false;
      if (chip === 'sin-unidad' && (i.unidadDestino || i.estado === 'descartada')) return false;
      if (chip === 'alta' && !this.esUrgenciaAlta(i)) return false;
      if (chip === 'conformidad' && !i.pendienteConformidad) return false;

      return true;
    });

    const col = this.ordenColumna();
    const asc = this.ordenAsc();
    return [...lista].sort((a, b) => {
      let cmp = 0;
      if (col === 'urgencia') {
        cmp = b.ordenUrgencia - a.ordenUrgencia || a.fechaRegistro.localeCompare(b.fechaRegistro);
      } else if (col === 'fecha') {
        cmp = a.fechaRegistro.localeCompare(b.fechaRegistro);
      } else if (col === 'estado') {
        cmp = a.ordenEstado - b.ordenEstado || a.fechaRegistro.localeCompare(b.fechaRegistro);
      } else {
        cmp = a.numeroReferencia.localeCompare(b.numeroReferencia);
      }
      return asc ? cmp : -cmp;
    });
  }

  itemActivo(): IncidenciaItem | null {
    const lista = this.filtradas();
    if (lista.length === 0) return null;
    const id = this.seleccionadaId();
    return lista.find((x) => x.idIncidencia === id) ?? lista[0];
  }

  esSeleccionada(item: IncidenciaItem): boolean {
    return this.itemActivo()?.idIncidencia === item.idIncidencia;
  }

  seleccionar(item: IncidenciaItem): void {
    this.seleccionadaId.set(item.idIncidencia);
    if (this.esPantallaAngosta()) {
      this.vistaDetalleMovil.set(true);
      window.scrollTo({ top: 0 });
    }
  }

  volverALista(): void {
    this.vistaDetalleMovil.set(false);
    const id = this.seleccionadaId();
    setTimeout(() => document.getElementById(`item-${id}`)?.scrollIntoView({ block: 'center' }));
  }

  /** Cantidad de filtros con valor, para el botón "Filtros" en celular */
  filtrosActivos(): number {
    return [this.filtroEstado, this.filtroUrgencia, this.filtroUnidad, this.filtroDesde, this.filtroHasta]
      .filter((valor) => !!valor).length;
  }

  /** Mismo ancho que usa styles.css para separar lista y detalle */
  private esPantallaAngosta(): boolean {
    return window.matchMedia('(max-width: 940px)').matches;
  }

  pasoActual(estado: string): number {
    if (estado === 'recibida') return 1;
    if (estado === 'asignada') return 2;
    if (estado === 'en proceso') return 3;
    if (estado === 'finalizada') return 4;
    return 1;
  }

  ngOnInit(): void {
    this.cargar();
  }

  cargar(): void {
    this.cargando.set(true);
    this.errorCarga.set('');
    this.api.getPanel().subscribe({
      next: (data) => {
        this.todas.set(data);
        if (data.length > 0 && !this.seleccionadaId()) {
          this.seleccionadaId.set(data[0].idIncidencia);
        }
        this.cargando.set(false);
      },
      error: (err) => {
        this.cargando.set(false);
        this.errorCarga.set(err?.error?.message || 'No se pudieron cargar las incidencias.');
      }
    });
  }

  esUrgenciaAlta(i: IncidenciaItem): boolean {
    return i.urgencia === 'alta' || (!i.urgencia && i.urgenciaPropuesta === 'alta');
  }

  toggleChip(chip: string): void {
    this.chipActivo.set(this.chipActivo() === chip ? null : chip);
  }

  ordenarPor(col: 'urgencia' | 'fecha' | 'estado' | 'ref'): void {
    if (this.ordenColumna() === col) {
      this.ordenAsc.set(!this.ordenAsc());
    } else {
      this.ordenColumna.set(col);
      this.ordenAsc.set(true);
    }
  }

  limpiarFiltros(): void {
    this.buscar = '';
    this.filtroEstado = '';
    this.filtroUrgencia = '';
    this.filtroUnidad = '';
    this.filtroDesde = '';
    this.filtroHasta = '';
    this.chipActivo.set(null);
  }
}
