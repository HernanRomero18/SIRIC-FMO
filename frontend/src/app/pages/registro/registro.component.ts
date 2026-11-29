import { Component, inject, signal } from '@angular/core';
import { CommonModule } from '@angular/common';
import { FormsModule } from '@angular/forms';
import { Router, RouterLink } from '@angular/router';
import { AuthService } from '../../core/auth.service';

@Component({
  selector: 'app-registro',
  standalone: true,
  imports: [CommonModule, FormsModule, RouterLink],
  templateUrl: './registro.component.html'
})
export class RegistroComponent {
  private auth = inject(AuthService);
  private router = inject(Router);

  nombre = '';
  apellido = '';
  correo = '';
  tipoComunidad = '';
  departamento = '';
  contrasena = '';
  confirmar = '';

  cargando = signal(false);
  resumenErrores = signal<string[]>([]);
  errNombre = signal('');
  errApellido = signal('');
  errCorreo = signal('');
  errTipo = signal('');
  errDepto = signal('');
  errClave = signal('');
  errConfirmar = signal('');

  onSubmit(): void {
    const errores: string[] = [];
    this.errNombre.set('');
    this.errApellido.set('');
    this.errCorreo.set('');
    this.errTipo.set('');
    this.errDepto.set('');
    this.errClave.set('');
    this.errConfirmar.set('');

    if (!this.nombre.trim()) {
      this.errNombre.set('Escriba su nombre.');
      errores.push('Escriba su nombre.');
    }
    if (!this.apellido.trim()) {
      this.errApellido.set('Escriba su apellido.');
      errores.push('Escriba su apellido.');
    }
    if (!this.correo.trim()) {
      this.errCorreo.set('Escriba su correo electrónico.');
      errores.push('Escriba su correo electrónico.');
    } else if (!/^[^@\s]+@[^@\s]+\.[^@\s]+$/.test(this.correo.trim())) {
      this.errCorreo.set('El correo no tiene un formato válido.');
      errores.push('El correo no tiene un formato válido.');
    }
    if (!this.tipoComunidad) {
      this.errTipo.set('Seleccione si es docente, estudiante, personal administrativo u ordenanza.');
      errores.push('Seleccione su vínculo con la Facultad.');
    }
    if (!this.departamento.trim()) {
      this.errDepto.set('Escriba su departamento o unidad.');
      errores.push('Escriba su departamento o unidad.');
    }
    if (!this.contrasena) {
      this.errClave.set('Escriba una contraseña.');
      errores.push('Escriba una contraseña.');
    } else if (this.contrasena.length < 8) {
      this.errClave.set('La contraseña debe tener al menos 8 caracteres.');
      errores.push('La contraseña debe tener al menos 8 caracteres.');
    }
    if (this.confirmar !== this.contrasena) {
      this.errConfirmar.set('Las contraseñas no coinciden.');
      errores.push('Las contraseñas no coinciden.');
    }

    this.resumenErrores.set(errores);
    if (errores.length > 0) return;

    this.cargando.set(true);
    this.auth.register({
      nombre: this.nombre.trim(),
      apellido: this.apellido.trim(),
      correo: this.correo.trim(),
      tipoComunidad: this.tipoComunidad,
      departamento: this.departamento.trim(),
      contrasena: this.contrasena
    }).subscribe({
      next: () => {
        this.cargando.set(false);
        this.router.navigate(['/login'], { queryParams: { registrada: '1' } });
      },
      error: (err) => {
        this.cargando.set(false);
        const msg = err?.error?.message || 'No se pudo crear la cuenta.';
        this.errCorreo.set(msg);
        this.resumenErrores.set([msg]);
      }
    });
  }
}
