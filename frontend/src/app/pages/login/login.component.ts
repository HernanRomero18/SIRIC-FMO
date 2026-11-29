import { Component, inject, signal, OnInit } from '@angular/core';
import { CommonModule } from '@angular/common';
import { FormsModule } from '@angular/forms';
import { ActivatedRoute, Router, RouterLink } from '@angular/router';
import { AuthService } from '../../core/auth.service';

@Component({
  selector: 'app-login',
  standalone: true,
  imports: [CommonModule, FormsModule, RouterLink],
  templateUrl: './login.component.html'
})
export class LoginComponent implements OnInit {
  private auth = inject(AuthService);
  private router = inject(Router);
  private route = inject(ActivatedRoute);

  correo = '';
  contrasena = '';
  cargando = signal(false);
  expirada = signal(false);
  registrada = signal(false);
  claveCambiada = signal(false);
  errorGeneral = signal('');
  errorCorreo = signal('');
  errorContrasena = signal('');

  cuentasDemo = [
    { correo: 'docente@prueba.ues.edu.sv', rol: 'Reportante (Docente)' },
    { correo: 'estudiante@prueba.ues.edu.sv', rol: 'Reportante (Estudiante)' },
    { correo: 'supervisor@prueba.ues.edu.sv', rol: 'Supervisor' },
    { correo: 'admin.df@prueba.ues.edu.sv', rol: 'Admin Desarrollo Físico' },
    { correo: 'admin.mant@prueba.ues.edu.sv', rol: 'Admin Mantenimiento' }
  ];

  ngOnInit(): void {
    this.route.queryParamMap.subscribe((q) => {
      this.expirada.set(q.get('expirada') === '1');
      this.registrada.set(q.get('registrada') === '1');
      this.claveCambiada.set(q.get('clave') === '1');
    });
  }

  accesoRapido(email: string): void {
    this.correo = email;
    this.contrasena = 'Incidencias2026';
    this.onSubmit();
  }

  onSubmit(): void {
    this.errorGeneral.set('');
    this.errorCorreo.set('');
    this.errorContrasena.set('');

    const emailTrim = this.correo.trim();
    let ok = true;
    if (!emailTrim) {
      this.errorCorreo.set('Escriba su correo electrónico.');
      ok = false;
    } else if (!/^[^@\s]+@[^@\s]+\.[^@\s]+$/.test(emailTrim)) {
      this.errorCorreo.set('El correo no tiene un formato válido.');
      ok = false;
    }
    if (!this.contrasena) {
      this.errorContrasena.set('Escriba su contraseña.');
      ok = false;
    }
    if (!ok) return;

    this.cargando.set(true);
    this.auth.login(emailTrim, this.contrasena).subscribe({
      next: (res) => {
        this.cargando.set(false);
        this.router.navigate([this.auth.rutaInicioPorRol(res.usuario.rolCodigo)]);
      },
      error: (err) => {
        this.cargando.set(false);
        this.contrasena = '';
        this.errorGeneral.set(err?.error?.message || 'El correo o la contraseña no son correctos. Revíselos e intente de nuevo.');
      }
    });
  }
}