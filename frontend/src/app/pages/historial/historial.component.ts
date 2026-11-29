import { Component, inject, OnInit, signal } from '@angular/core';
import { CommonModule } from '@angular/common';
import { FormsModule } from '@angular/forms';
import { RouterLink } from '@angular/router';
import { NavbarComponent } from '../../shared/navbar.component';
import { FooterComponent } from '../../shared/footer.component';
import { ApiService } from '../../core/api.service';
import { CategoriaItem, EdificioItem, IncidenciaItem, RecurrenteItem } from '../../core/models';
import { estadoCss, etiquetaEstado, fechaCorta } from '../../shared/format.utils';

@Component({
  selector: 'app-historial',
  standalone: true,
  imports: [CommonModule, FormsModule, RouterLink, NavbarComponent, FooterComponent],
  templateUrl: './historial.component.html'
})
export class HistorialComponent implements OnInit {
  private api = inject(ApiService);

  edificios = signal<EdificioItem[]>([]);
  categorias = signal<CategoriaItem[]>([]);
  incidencias = signal<IncidenciaItem[]>([]);
  recurrentes = signal<RecurrenteItem[]>([]);
  cargando = signal(true);

  idEdificio: number | null = null;
  idCategoria: number | null = null;
  desde = `${new Date().getFullYear()}-01-01`;
  hasta = `${new Date().getFullYear()}-12-31`;
  errorCarga = signal('');
  idEdificioConsultado: number | null = null;

  estadoCss = estadoCss;
  etiquetaEstado = etiquetaEstado;
  fechaCorta = fechaCorta;

  nombreEdificioSeleccionado(): string {
    if (!this.idEdificioConsultado) return '';
    return this.edificios().find((e) => e.idEdificio === this.idEdificioConsultado)?.nombre || '';
  }

  recurrentesVisibles() {
    const edifNombre = this.nombreEdificioSeleccionado();
    if (!edifNombre) return this.recurrentes().slice(0, 6);
    return this.recurrentes().filter((r) => r.edificio === edifNombre);
  }

  ngOnInit(): void {
    this.api.getCatalogos().subscribe({
      next: (cat) => {
        this.edificios.set(cat.edificios);
        this.categorias.set(cat.categorias);
      }
    });
    this.consultar();
  }

  consultar(): void {
    this.cargando.set(true);
    this.errorCarga.set('');
    this.api.getHistorial({
      idEdificio: this.idEdificio,
      idCategoria: this.idCategoria,
      desde: this.desde || undefined,
      hasta: this.hasta || undefined
    }).subscribe({
      next: (res) => {
        this.idEdificioConsultado = this.idEdificio;
        this.incidencias.set(res.incidencias);
        this.recurrentes.set(res.recurrentes);
        this.cargando.set(false);
      },
      error: (err) => {
        this.cargando.set(false);
        this.errorCarga.set(err?.error?.message || 'No se pudo consultar el historial.');
      }
    });
  }
}