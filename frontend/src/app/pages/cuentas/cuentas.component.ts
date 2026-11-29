import { Component, computed, inject, OnInit, signal } from '@angular/core';
import { CommonModule } from '@angular/common';
import { FormsModule } from '@angular/forms';
import { NavbarComponent } from '../../shared/navbar.component';
import { FooterComponent } from '../../shared/footer.component';
import { ApiService } from '../../core/api.service';
import { AuthService } from '../../core/auth.service';
import { CuentaItem, UnidadItem } from '../../core/models';

@Component({
  selector: 'app-cuentas',
  standalone: true,
  imports: [CommonModule, FormsModule, NavbarComponent, FooterComponent],
  templateUrl: './cuentas.component.html'
})
export class CuentasComponent implements OnInit {
  private api = inject(ApiService);
  private auth = inject(AuthService);

  miIdUsuario = computed(() => this.auth.usuario()?.idUsuario ?? 0);
  cuentas = signal<CuentaItem[]>([]);
  unidades = signal<UnidadItem[]>([]);

  buscar = '';
  filtroRol = '';
  filtroEstado = '';

  editandoId = signal<number | null>(null);
  formNombre = '';
  formApellido = '';
  formCorreo = '';
  formRol = 'administrador';
  formUnidad: string | null = 'Mantenimiento';
  formTipoComunidad = 'ordenanza';
  formDepto = 'Unidad de Mantenimiento';
  formClave = 'Temporal-4821';

  guardando = signal(false);
  mensajeExito = signal('');
  mensajeAviso = signal('');
  mensajeError = signal('');

  filtradas(): CuentaItem[] {
    const q = this.buscar.trim().toLowerCase();
    return this.cuentas().filter((c) => {
      if (this.filtroRol && c.rol !== this.filtroRol) return false;
      if (this.filtroEstado === 'activas' && !c.activo) return false;
      if (this.filtroEstado === 'desactivadas' && c.activo) return false;
      if (q && !`${c.nombreCompleto} ${c.correo}`.toLowerCase().includes(q)) return false;
      return true;
    });
  }

  ngOnInit(): void {
    this.api.getCatalogos().subscribe({
      next: (cat) => {
        this.unidades.set(cat.unidades);
        if (cat.unidades.length > 0 && !this.formUnidad) {
          this.formUnidad = cat.unidades[0].nombre;
        }
      }
    });
    this.cargarCuentas();
  }

  cargarCuentas(): void {
    this.api.getCuentas().subscribe({
      next: (data) => this.cuentas.set(data),
      error: (err) => this.mensajeError.set(err?.error?.message || 'No se pudo cargar la lista de cuentas.')
    });
  }

  prepararNueva(): void {
    this.editandoId.set(null);
    this.formNombre = '';
    this.formApellido = '';
    this.formCorreo = '';
    this.formRol = 'administrador';
    this.formUnidad = 'Mantenimiento';
    this.formTipoComunidad = 'ordenanza';
    this.formDepto = 'Unidad de Mantenimiento';
    this.formClave = 'Temporal-' + Math.floor(1000 + Math.random() * 9000);
    document.getElementById('nueva-cuenta')?.scrollIntoView({ behavior: 'smooth' });
  }

  cargarEdicion(c: CuentaItem): void {
    this.editandoId.set(c.idUsuario);
    this.formNombre = c.nombre;
    this.formApellido = c.apellido;
    this.formCorreo = c.correo;
    this.formRol = c.rol;
    this.formUnidad = c.unidad || 'Mantenimiento';
    this.formTipoComunidad = c.tipoComunidad || 'personal administrativo';
    this.formDepto = c.departamento;
    this.formClave = '';
    document.getElementById('nueva-cuenta')?.scrollIntoView({ behavior: 'smooth' });
  }

  guardarCuenta(): void {
    this.mensajeExito.set('');
    this.mensajeAviso.set('');
    this.mensajeError.set('');

    if (!this.formNombre.trim() || !this.formApellido.trim() || !this.formCorreo.trim() || !this.formDepto.trim()) {
      this.mensajeError.set('Complete nombre, apellido, correo y departamento.');
      return;
    }

    const idEdicion = this.editandoId();
    this.guardando.set(true);

    if (idEdicion) {
      this.api.editarCuenta(idEdicion, {
        nombre: this.formNombre.trim(),
        apellido: this.formApellido.trim(),
        correo: this.formCorreo.trim(),
        rol: this.formRol,
        unidad: this.formRol === 'administrador' ? this.formUnidad : null,
        tipoComunidad: this.formRol === 'reportante' ? this.formTipoComunidad : null,
        departamento: this.formDepto.trim(),
        nuevaContrasena: this.formClave.trim() || undefined
      }).subscribe({
        next: (res) => {
          this.guardando.set(false);
          this.mensajeExito.set(res.message);
          this.prepararNueva();
          this.cargarCuentas();
          window.scrollTo({ top: 0, behavior: 'smooth' });
        },
        error: (err) => {
          this.guardando.set(false);
          this.mensajeError.set(err?.error?.message || 'No se pudo actualizar la cuenta.');
        }
      });
    } else {
      if (this.formClave.trim().length < 8) {
        this.guardando.set(false);
        this.mensajeError.set('La contraseña temporal debe tener al menos 8 caracteres.');
        return;
      }
      this.api.crearCuenta({
        nombre: this.formNombre.trim(),
        apellido: this.formApellido.trim(),
        correo: this.formCorreo.trim(),
        rol: this.formRol,
        unidad: this.formRol === 'administrador' ? this.formUnidad : null,
        tipoComunidad: this.formRol === 'reportante' ? this.formTipoComunidad : null,
        departamento: this.formDepto.trim(),
        contrasenaTemporal: this.formClave.trim()
      }).subscribe({
        next: (res) => {
          this.guardando.set(false);
          this.mensajeExito.set(res.message);
          this.prepararNueva();
          this.cargarCuentas();
          window.scrollTo({ top: 0, behavior: 'smooth' });
        },
        error: (err) => {
          this.guardando.set(false);
          this.mensajeError.set(err?.error?.message || 'No se pudo crear la cuenta.');
        }
      });
    }
  }

  cambiarActivo(c: CuentaItem, activo: boolean): void {
    this.mensajeExito.set('');
    this.mensajeAviso.set('');
    this.mensajeError.set('');

    this.api.cambiarEstadoCuenta(c.idUsuario, activo).subscribe({
      next: () => {
        if (activo) {
          this.mensajeExito.set('Cuenta activada.');
        } else {
          this.mensajeAviso.set('Cuenta desactivada.');
        }
        this.cargarCuentas();
        window.scrollTo({ top: 0, behavior: 'smooth' });
      },
      error: (err) => {
        this.mensajeError.set(err?.error?.message || 'No se pudo cambiar el estado de la cuenta.');
      }
    });
  }

  capitalizar(s: string): string {
    return s ? s.charAt(0).toUpperCase() + s.slice(1) : '';
  }
}