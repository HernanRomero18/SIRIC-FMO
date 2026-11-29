import { Injectable } from '@angular/core';
import { HttpClient, HttpParams } from '@angular/common/http';
import {
  CatalogosResponse,
  CuentaItem,
  DetalleIncidenciaResponse,
  EstadisticasResponse,
  HistorialResponse,
  IncidenciaItem,
  NotificacionItem
} from './models';

/** Llamadas a la API REST (una función por endpoint). */
@Injectable({ providedIn: 'root' })
export class ApiService {
  constructor(private http: HttpClient) {}

  getCatalogos() {
    return this.http.get<CatalogosResponse>('/api/catalogos');
  }

  getPanel() {
    return this.http.get<IncidenciaItem[]>('/api/incidencias/panel');
  }

  getMisIncidencias() {
    return this.http.get<IncidenciaItem[]>('/api/incidencias/mias');
  }

  getHistorial(filtros: { idEdificio?: number | null; idCategoria?: number | null; desde?: string; hasta?: string }) {
    let params = new HttpParams();
    if (filtros.idEdificio) params = params.set('idEdificio', String(filtros.idEdificio));
    if (filtros.idCategoria) params = params.set('idCategoria', String(filtros.idCategoria));
    if (filtros.desde) params = params.set('desde', filtros.desde);
    if (filtros.hasta) params = params.set('hasta', filtros.hasta);
    return this.http.get<HistorialResponse>('/api/incidencias/historial', { params });
  }

  getDetalle(idOrRef: string | number) {
    return this.http.get<DetalleIncidenciaResponse>(`/api/incidencias/${encodeURIComponent(String(idOrRef))}`);
  }

  crearIncidencia(formData: FormData) {
    return this.http.post<{ idIncidencia: number; numeroReferencia: string; message: string }>('/api/incidencias', formData);
  }

  /** Descarga una foto con el token de sesión (no son archivos públicos). */
  getEvidencia(url: string) {
    return this.http.get(url, { responseType: 'blob' });
  }

  asignarUrgencia(idIncidencia: number, nivel: string) {
    return this.http.patch<{ message: string }>(`/api/incidencias/${idIncidencia}/urgencia`, { nivel });
  }

  redirigir(idIncidencia: number, unidad: string) {
    return this.http.patch<{ message: string }>(`/api/incidencias/${idIncidencia}/unidad`, { unidad });
  }

  cambiarEstado(idIncidencia: number, estadoNuevo: string, criterio?: string, comentario?: string) {
    return this.http.patch<{ message: string }>(`/api/incidencias/${idIncidencia}/estado`, {
      estadoNuevo,
      criterio: criterio || null,
      comentario: comentario || null
    });
  }

  registrarConformidad(idIncidencia: number, conforme: boolean, observacion?: string) {
    return this.http.post<{ message: string }>(`/api/incidencias/${idIncidencia}/conformidad`, {
      conforme,
      observacion: observacion || null
    });
  }

  getEstadisticas(desde?: string, hasta?: string) {
    let params = new HttpParams();
    if (desde) params = params.set('desde', desde);
    if (hasta) params = params.set('hasta', hasta);
    return this.http.get<EstadisticasResponse>('/api/estadisticas', { params });
  }

  getNotificaciones() {
    return this.http.get<NotificacionItem[]>('/api/notificaciones');
  }

  marcarNotificacionLeida(id: number) {
    return this.http.patch<{ message: string }>(`/api/notificaciones/${id}/leer`, {});
  }

  marcarTodasLeidas() {
    return this.http.patch<{ message: string }>('/api/notificaciones/leer-todas', {});
  }

  getCuentas() {
    return this.http.get<CuentaItem[]>('/api/cuentas');
  }

  crearCuenta(payload: {
    nombre: string;
    apellido: string;
    correo: string;
    rol: string;
    unidad: string | null;
    tipoComunidad?: string | null;
    departamento: string;
    contrasenaTemporal: string;
  }) {
    return this.http.post<{ idUsuario: number; message: string }>('/api/cuentas', payload);
  }

  editarCuenta(id: number, payload: {
    nombre: string;
    apellido: string;
    correo: string;
    rol: string;
    unidad: string | null;
    tipoComunidad?: string | null;
    departamento: string;
    nuevaContrasena?: string;
  }) {
    return this.http.put<{ message: string }>(`/api/cuentas/${id}`, payload);
  }

  cambiarEstadoCuenta(id: number, activo: boolean) {
    return this.http.patch<{ message: string }>(`/api/cuentas/${id}/estado`, { activo });
  }

  cambiarMiContrasena(contrasenaActual: string, contrasenaNueva: string) {
    return this.http.patch<{ message: string }>('/api/auth/cambiar-contrasena', {
      contrasenaActual,
      contrasenaNueva
    });
  }
}
