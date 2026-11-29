import { Component, computed, inject, OnInit, signal } from '@angular/core';
import { CommonModule } from '@angular/common';
import { FormsModule } from '@angular/forms';
import { Router, RouterLink } from '@angular/router';
import { NavbarComponent } from '../../shared/navbar.component';
import { FooterComponent } from '../../shared/footer.component';
import { AuthService } from '../../core/auth.service';
import { ApiService } from '../../core/api.service';
import { CategoriaItem, EdificioItem, OrdenanzaItem, UbicacionItem } from '../../core/models';

interface FotoPreview {
  file: File;
  previewUrl: string;
}

@Component({
  selector: 'app-nueva-incidencia',
  standalone: true,
  imports: [CommonModule, FormsModule, RouterLink, NavbarComponent, FooterComponent],
  templateUrl: './nueva-incidencia.component.html'
})
export class NuevaIncidenciaComponent implements OnInit {
  private auth = inject(AuthService);
  private api = inject(ApiService);
  private router = inject(Router);

  esSupervisor = computed(() => this.auth.usuario()?.rolCodigo === 'supervisor');

  categorias = signal<CategoriaItem[]>([]);
  edificios = signal<EdificioItem[]>([]);
  ubicaciones = signal<UbicacionItem[]>([]);
  ordenanzas = signal<OrdenanzaItem[]>([]);

  origenSupervisor: 'propio' | 'cuenta' | 'nombre' = 'propio';
  idOrdenanzaCuenta: number | null = null;
  nombreOrdenanzaExterno = '';

  idCategoriaSeleccionada = signal<number | null>(null);
  idEdificioSeleccionado = signal<number | null>(null);
  idUbicacionSeleccionada: number | null = null;
  descripcion = '';
  departamento = '';
  fotos = signal<FotoPreview[]>([]);
  rechazosFotos = signal<string[]>([]);

  enviando = signal(false);
  resumenErrores = signal<string[]>([]);
  errCategoria = signal('');
  errEdificio = signal('');
  errEspacio = signal('');
  errDescripcion = signal('');
  errFotos = signal('');
  errDepartamento = signal('');
  errOrdenanzaCuenta = signal('');
  errOrdenanzaNombre = signal('');
  arrastrando = signal(false);
  descripcionOtros = '';
  errDescripcionOtros = signal('');

  espaciosFiltrados = computed(() => {
    const edifId = this.idEdificioSeleccionado();
    if (!edifId) return [];
    return this.ubicaciones().filter((u) => Number(u.idEdificio) === Number(edifId));
  });

  esUrgenciaAltaPropuesta = computed(() => {
    const catId = this.idCategoriaSeleccionada();
    const cat = this.categorias().find((c) => Number(c.idCategoria) === Number(catId));
    return cat?.urgenciaSugerida === 'alta';
  });

  categoriaEsOtros = computed(() => {
    const catId = this.idCategoriaSeleccionada();
    const cat = this.categorias().find((c) => Number(c.idCategoria) === Number(catId));
    return cat?.nombre?.toLowerCase() === 'otros';
  });

  onCategoriaChange(value: number | null): void {
    this.idCategoriaSeleccionada.set(value);
    this.descripcionOtros = '';
  }

  onDragOver(event: DragEvent): void {
    event.preventDefault();
    event.stopPropagation();
    this.arrastrando.set(true);
  }

  onDragLeave(event: DragEvent): void {
    event.preventDefault();
    this.arrastrando.set(false);
  }

  onDrop(event: DragEvent): void {
    event.preventDefault();
    event.stopPropagation();
    this.arrastrando.set(false);
    const files = event.dataTransfer?.files;
    if (!files) return;
    this.procesarArchivos(Array.from(files));
  }

  ngOnInit(): void {
    const u = this.auth.usuario();
    if (u) {
      this.departamento = u.departamento;
    }
    this.api.getCatalogos().subscribe({
      next: (cat) => {
        this.categorias.set(cat.categorias);
        this.edificios.set(cat.edificios);
        this.ubicaciones.set(cat.ubicaciones);
        this.ordenanzas.set(cat.ordenanzas);
      },
      error: (err) => {
        this.resumenErrores.set([err?.error?.message || 'No se pudieron cargar las categorías y edificios. Recargue la página.']);
      }
    });
  }

  onEdificioChange(nuevoId: number | null): void {
    this.idEdificioSeleccionado.set(nuevoId);
    this.idUbicacionSeleccionada = null;
  }

  onFotosSelected(event: Event): void {
    const input = event.target as HTMLInputElement;
    if (!input.files) return;
    this.procesarArchivos(Array.from(input.files));
    input.value = '';
  }

  private procesarArchivos(archivos: File[]): void {
    const tiposPermitidos = ['image/jpeg', 'image/png', 'image/webp'];
    const maxBytes = 5 * 1024 * 1024;
    const rechazos: string[] = [];
    const actuales = [...this.fotos()];

    archivos.forEach((archivo) => {
      if (!tiposPermitidos.includes(archivo.type)) {
        rechazos.push(`${archivo.name}: solo se aceptan fotos JPG, PNG o WebP.`);
      } else if (archivo.size > maxBytes) {
        rechazos.push(`${archivo.name}: pesa más de 5 MB.`);
      } else if (actuales.length >= 5) {
        rechazos.push(`${archivo.name}: ya agregó el máximo de 5 fotografías.`);
      } else {
        actuales.push({
          file: archivo,
          previewUrl: URL.createObjectURL(archivo)
        });
      }
    });

    this.rechazosFotos.set(rechazos);
    this.fotos.set(actuales);
    if (actuales.length > 0) this.errFotos.set('');
  }

  quitarFoto(index: number): void {
    const actuales = [...this.fotos()];
    const [removed] = actuales.splice(index, 1);
    if (removed) URL.revokeObjectURL(removed.previewUrl);
    this.fotos.set(actuales);
  }

  onSubmit(): void {
    const errores: string[] = [];
    this.errCategoria.set('');
    this.errEdificio.set('');
    this.errEspacio.set('');
    this.errDescripcion.set('');
    this.errFotos.set('');
    this.errDepartamento.set('');
    this.errOrdenanzaCuenta.set('');
    this.errOrdenanzaNombre.set('');

    if (!this.idCategoriaSeleccionada()) {
      this.errCategoria.set('Seleccione el tipo de daño.');
      errores.push('Seleccione el tipo de daño.');
    }
    this.errDescripcionOtros.set('');
    if (this.categoriaEsOtros() && !this.descripcionOtros.trim()) {
      this.errDescripcionOtros.set('Especifique qué tipo de daño es.');
      errores.push('Especifique el tipo de daño (categoría "Otros").');
    }
    if (!this.idEdificioSeleccionado()) {
      this.errEdificio.set('Seleccione el edificio.');
      errores.push('Seleccione el edificio.');
    } else if (!this.idUbicacionSeleccionada) {
      this.errEspacio.set('Seleccione el espacio dentro del edificio.');
      errores.push('Seleccione el espacio dentro del edificio.');
    }
    if (!this.descripcion.trim()) {
      this.errDescripcion.set('Describa qué está dañado.');
      errores.push('Describa qué está dañado.');
    }
    if (this.fotos().length === 0) {
      this.errFotos.set('Agregue al menos una fotografía del daño.');
      errores.push('Agregue al menos una fotografía del daño.');
    }
    if (!this.departamento.trim()) {
      this.errDepartamento.set('Indique su departamento o unidad.');
      errores.push('Indique su departamento o unidad.');
    }
    if (this.esSupervisor()) {
      if (this.origenSupervisor === 'cuenta' && !this.idOrdenanzaCuenta) {
        this.errOrdenanzaCuenta.set('Seleccione la cuenta del ordenanza.');
        errores.push('Seleccione la cuenta del ordenanza.');
      }
      if (this.origenSupervisor === 'nombre' && !this.nombreOrdenanzaExterno.trim()) {
        this.errOrdenanzaNombre.set('Escriba el nombre del ordenanza que reportó el daño.');
        errores.push('Escriba el nombre del ordenanza.');
      }
    }

    this.resumenErrores.set(errores);
    if (errores.length > 0) {
      window.scrollTo({ top: 0, behavior: 'smooth' });
      return;
    }

    const formData = new FormData();
    formData.append('idCategoria', String(this.idCategoriaSeleccionada()));
    formData.append('idUbicacion', String(this.idUbicacionSeleccionada));
    const descripcionFinal = this.categoriaEsOtros()
      ? `Tipo de daño: ${this.descripcionOtros.trim()}. ${this.descripcion.trim()}`
      : this.descripcion.trim();
    formData.append('descripcion', descripcionFinal);
    formData.append('departamento', this.departamento.trim());

    if (this.esSupervisor()) {
      if (this.origenSupervisor === 'cuenta' && this.idOrdenanzaCuenta) {
        formData.append('idUsuarioReportante', String(this.idOrdenanzaCuenta));
      } else if (this.origenSupervisor === 'nombre' && this.nombreOrdenanzaExterno.trim()) {
        formData.append('nombreExterno', this.nombreOrdenanzaExterno.trim());
      }
    }

    for (const f of this.fotos()) {
      formData.append('fotos', f.file, f.file.name);
    }

    this.enviando.set(true);
    this.api.crearIncidencia(formData).subscribe({
      next: (res) => {
        this.enviando.set(false);
        this.auth.sincronizarSesion();
        this.router.navigate(['/comprobante', res.idIncidencia], { queryParams: { nuevo: '1' } });
      },
      error: (err) => {
        this.enviando.set(false);
        const msg = err?.error?.message || 'No se pudo registrar el reporte. Verifique los datos e intente nuevamente.';
        this.resumenErrores.set([msg]);
        window.scrollTo({ top: 0, behavior: 'smooth' });
      }
    });
  }
}
