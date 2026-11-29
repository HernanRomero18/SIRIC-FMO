import { Component, inject, signal } from '@angular/core';
import { CommonModule } from '@angular/common';
import { FormsModule } from '@angular/forms';
import { Router } from '@angular/router';
import { ApiService } from '../../core/api.service';
import { AuthService } from '../../core/auth.service';

@Component({
  selector: 'app-cambiar-contrasena',
  standalone: true,
  imports: [CommonModule, FormsModule],
  templateUrl: './cambiar-contrasena.component.html'
})
export class CambiarContrasenaComponent {
  private api = inject(ApiService);
  private auth = inject(AuthService);
  private router = inject(Router);

  claveActual = '';
  claveNueva = '';
  claveConfirma = '';
  enviando = signal(false);
  error = signal('');

  /** Al cambiarla, el servidor cierra todas las sesiones: se vuelve al login con un aviso. */
  guardar(): void {
    this.error.set('');

    if (!this.claveActual || !this.claveNueva || !this.claveConfirma) {
      this.error.set('Complete todos los campos.');
      return;
    }
    if (this.claveNueva.length < 8) {
      this.error.set('La nueva contraseña debe tener al menos 8 caracteres.');
      return;
    }
    if (this.claveNueva !== this.claveConfirma) {
      this.error.set('La confirmación no coincide con la nueva contraseña.');
      return;
    }

    this.enviando.set(true);
    this.api.cambiarMiContrasena(this.claveActual, this.claveNueva).subscribe({
      next: () => {
        this.enviando.set(false);
        this.auth.limpiarLocal();
        this.router.navigate(['/login'], { queryParams: { clave: '1' } });
      },
      error: (err) => {
        this.enviando.set(false);
        this.error.set(err?.error?.message || 'No se pudo actualizar la contraseña.');
      }
    });
  }

  cancelar(): void {
    this.router.navigate([this.auth.rutaInicioPorRol(this.auth.usuario()?.rolCodigo)]);
  }
}
