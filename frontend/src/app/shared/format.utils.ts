export function estadoCss(estado: string): string {
  switch (estado.toLowerCase()) {
    case 'recibida':
      return 'estado--recibida';
    case 'asignada':
      return 'estado--asignada';
    case 'en proceso':
      return 'estado--proceso';
    case 'finalizada':
      return 'estado--finalizada';
    case 'descartada':
      return 'estado--descartada';
    default:
      return 'estado--recibida';
  }
}

export function etiquetaEstado(estado: string): string {
  if (!estado) return '';
  return estado.charAt(0).toUpperCase() + estado.slice(1);
}

export function urgenciaCss(urgencia?: string | null): string {
  switch ((urgencia || '').toLowerCase()) {
    case 'alta':
      return 'urgencia--alta';
    case 'media':
      return 'urgencia--media';
    case 'baja':
      return 'urgencia--baja';
    default:
      return 'urgencia--sin';
  }
}

export function etiquetaUrgencia(urgencia?: string | null): string {
  if (!urgencia) return 'Sin asignar';
  return urgencia.charAt(0).toUpperCase() + urgencia.slice(1);
}

export function fechaCorta(iso?: string | null): string {
  if (!iso) return '';
  const d = new Date(iso);
  return d.toLocaleDateString('es-SV', { day: 'numeric', month: 'short', year: 'numeric' });
}

export function horaCorta(iso?: string | null): string {
  if (!iso) return '';
  const d = new Date(iso);
  return d.toLocaleTimeString('es-SV', { hour: '2-digit', minute: '2-digit', hour12: false });
}

export function fechaHoraLarga(iso?: string | null): string {
  if (!iso) return '';
  const d = new Date(iso);
  const f = d.toLocaleDateString('es-SV', { day: 'numeric', month: 'long', year: 'numeric' });
  const h = d.toLocaleTimeString('es-SV', { hour: '2-digit', minute: '2-digit', hour12: false });
  return `${f}, ${h}`;
}

export function fechaHoraCorta(iso?: string | null): string {
  if (!iso) return '';
  const d = new Date(iso);
  const f = d.toLocaleDateString('es-SV', { day: 'numeric', month: 'short' });
  const h = d.toLocaleTimeString('es-SV', { hour: '2-digit', minute: '2-digit', hour12: false });
  return `${f}, ${h}`;
}
