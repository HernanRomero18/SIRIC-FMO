/** Tipos de los datos que envía la API (mismos nombres que los DTOs del backend, en camelCase). */
export type RolCodigo = 'reportante' | 'supervisor' | 'admin-df' | 'admin-mant';

export interface UsuarioSesion {
  idUsuario: number;
  nombre: string;
  apellido: string;
  nombreCompleto: string;
  correo: string;
  departamento: string;
  rol: string;
  rolCodigo: RolCodigo;
  unidad?: string | null;
  tipoComunidad?: string | null;
}

export interface LoginResponse {
  token: string;
  usuario: UsuarioSesion;
  sinLeer: number;
}

export interface CategoriaItem {
  idCategoria: number;
  nombre: string;
  descripcion?: string;
  urgenciaSugerida?: string | null;
}

export interface EdificioItem {
  idEdificio: number;
  codigo: string;
  nombre: string;
  descripcion?: string;
}

export interface UbicacionItem {
  idUbicacion: number;
  idEdificio: number;
  codigoEdificio: string;
  edificio: string;
  nombre: string;
  nivel?: string | null;
}

export interface UnidadItem {
  idUnidad: number;
  nombre: string;
  descripcion?: string;
}

export interface TipoComunidadItem {
  idTipoComunidad: number;
  nombre: string;
}

export interface OrdenanzaItem {
  idUsuario: number;
  nombreCompleto: string;
  correo: string;
}

export interface CatalogosResponse {
  categorias: CategoriaItem[];
  edificios: EdificioItem[];
  ubicaciones: UbicacionItem[];
  unidades: UnidadItem[];
  tiposComunidad: TipoComunidadItem[];
  ordenanzas: OrdenanzaItem[];
}

export interface IncidenciaItem {
  idIncidencia: number;
  numeroReferencia: string;
  idCategoria: number;
  categoria: string;
  idEdificio: number;
  edificio: string;
  idUbicacion: number;
  espacio: string;
  ubicacion: string;
  estado: string;
  ordenEstado: number;
  urgencia?: string | null;
  urgenciaPropuesta?: string | null;
  ordenUrgencia: number;
  unidadDestino?: string | null;
  unidadMostrada?: string;
  idUsuarioReportante?: number | null;
  reportante: string;
  reportanteSinCuenta: boolean;
  idUsuarioIngreso: number;
  ingresadoPor: string;
  departamento: string;
  descripcion: string;
  fechaRegistro: string;
  criterioCierre?: string | null;
  fechaCierre?: string | null;
  fechaComprobante?: string | null;
  tiempoGeneracionMs?: number | null;
  totalFotos: number;
  conformidad?: string | null;
  pendienteConformidad: boolean;
}

export interface EvidenciaItem {
  idEvidencia: number;
  nombreArchivo: string;
  rutaArchivo: string;
  url: string;
  formato?: string;
  tipoMime: string;
  tamanoBytes: number;
  fechaSubida: string;
}

export interface LineaTiempoItem {
  fecha: string;
  tipo: string;
  detalle: string;
  usuario: string;
  comentario?: string | null;
}

export interface ConformidadItem {
  idConformidad: number;
  conforme: boolean;
  observacion?: string | null;
  usuario: string;
  fecha: string;
}

export interface ComprobanteItem {
  idComprobante: number;
  fechaHoraEmision: string;
  tiempoGeneracionMs: number;
}

export interface DetalleIncidenciaResponse {
  incidencia: IncidenciaItem;
  evidencias: EvidenciaItem[];
  lineaTiempo: LineaTiempoItem[];
  conformidades: ConformidadItem[];
  comprobante?: ComprobanteItem | null;
  accionesPermitidas: string[];
}

export interface RecurrenteItem {
  edificio: string;
  categoria: string;
  cantidad: number;
  recurrente: boolean;
}

export interface HistorialResponse {
  incidencias: IncidenciaItem[];
  recurrentes: RecurrenteItem[];
}

export interface GrupoEstadistica {
  grupo: string;
  cantidad: number;
}

export interface EstadisticasResponse {
  totales: {
    reportadas: number;
    abiertas: number;
    finalizadas: number;
    descartadas: number;
  };
  porCategoria: GrupoEstadistica[];
  porEdificio: GrupoEstadistica[];
  porUbicacion: GrupoEstadistica[];
  porEstado: GrupoEstadistica[];
  recurrentes: RecurrenteItem[];
}

export interface NotificacionItem {
  idNotificacion: number;
  idIncidencia: number;
  numeroReferencia: string;
  tipo: string;
  mensaje: string;
  leida: boolean;
  fechaCreacion: string;
}

export interface CuentaItem {
  idUsuario: number;
  nombre: string;
  apellido: string;
  nombreCompleto: string;
  correo: string;
  departamento: string;
  rol: string;
  unidad?: string | null;
  tipoComunidad?: string | null;
  activo: boolean;
  fechaRegistro: string;
}
