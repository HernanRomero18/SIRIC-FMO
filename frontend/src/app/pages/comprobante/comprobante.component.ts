import { Component, computed, inject, OnInit, signal } from '@angular/core';
import { CommonModule } from '@angular/common';
import { ActivatedRoute, RouterLink } from '@angular/router';
import { NavbarComponent } from '../../shared/navbar.component';
import { FooterComponent } from '../../shared/footer.component';
import { AuthService } from '../../core/auth.service';
import { ApiService } from '../../core/api.service';
import { DetalleIncidenciaResponse } from '../../core/models';
import { estadoCss, etiquetaEstado, fechaHoraLarga } from '../../shared/format.utils';

@Component({
  selector: 'app-comprobante',
  standalone: true,
  imports: [CommonModule, RouterLink, NavbarComponent, FooterComponent],
  templateUrl: './comprobante.component.html'
})
export class ComprobanteComponent implements OnInit {
  private route = inject(ActivatedRoute);
  private api = inject(ApiService);
  private auth = inject(AuthService);

  data = signal<DetalleIncidenciaResponse | null>(null);
  errorCarga = signal('');
  recienEnviado = signal(false);
  esSupervisor = computed(() => this.auth.usuario()?.rolCodigo === 'supervisor');

  estadoCss = estadoCss;
  etiquetaEstado = etiquetaEstado;
  fechaHoraLarga = fechaHoraLarga;

  ngOnInit(): void {
    const id = this.route.snapshot.paramMap.get('id');
    this.recienEnviado.set(this.route.snapshot.queryParamMap.get('nuevo') === '1');
    if (id) {
      this.api.getDetalle(id).subscribe({
        next: (res) => this.data.set(res),
        error: (err) => this.errorCarga.set(err?.error?.message || 'No se pudo cargar el comprobante.')
      });
    }
  }

  imprimir(): void {
    window.print();
  }
}