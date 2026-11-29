import { Component, inject, OnInit, signal } from '@angular/core';
import { CommonModule } from '@angular/common';
import { FormsModule } from '@angular/forms';
import { NavbarComponent } from '../../shared/navbar.component';
import { FooterComponent } from '../../shared/footer.component';
import { ApiService } from '../../core/api.service';
import { EstadisticasResponse, GrupoEstadistica } from '../../core/models';
import { etiquetaEstado } from '../../shared/format.utils';

@Component({
  selector: 'app-estadisticas',
  standalone: true,
  imports: [CommonModule, FormsModule, NavbarComponent, FooterComponent],
  templateUrl: './estadisticas.component.html'
})
export class EstadisticasComponent implements OnInit {
  private api = inject(ApiService);

  stats = signal<EstadisticasResponse | null>(null);
  cargando = signal(true);

  desde = `${new Date().getFullYear()}-01-01`;
  hasta = `${new Date().getFullYear()}-12-31`;
  errorCarga = signal('');

  etiquetaEstado = etiquetaEstado;

  ngOnInit(): void {
    this.cargar();
  }

  cargar(): void {
    this.cargando.set(true);
    this.errorCarga.set('');
    this.api.getEstadisticas(this.desde || undefined, this.hasta || undefined).subscribe({
      next: (res) => {
        this.stats.set(res);
        this.cargando.set(false);
      },
      error: (err) => {
        this.cargando.set(false);
        this.errorCarga.set(err?.error?.message || 'No se pudieron cargar las estadísticas.');
      }
    });
  }

  porcentaje(valor: number, lista: GrupoEstadistica[]): number {
    const max = Math.max(...lista.map((x) => x.cantidad), 1);
    return Math.round((valor / max) * 100);
  }

  imprimir(): void {
    window.print();
  }
}