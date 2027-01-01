import type { Estado, Motivo } from './api';

export interface Filtro { ruta: string; estado: Estado | null; nombre: string; vacio: string; recientes?: boolean }

/** Lo que espera una decisión va de lo más antiguo a lo más nuevo. El resto, con lo último primero. */
export const filtros: Filtro[] = [
  { ruta: 'revisar', estado: 'EnRevision', nombre: 'Por revisar', vacio: 'Nada por revisar. Las solicitudes que la IA no pueda resolver aparecerán aquí.' },
  { ruta: 'nuevas', estado: 'Recibida', nombre: 'Sin clasificar', vacio: 'No hay solicitudes sin clasificar.' },
  { ruta: 'clasificadas', estado: 'Clasificada', nombre: 'Por asignar', vacio: 'No hay solicitudes esperando a que las asignes.' },
  { ruta: 'asignadas', estado: 'Asignada', nombre: 'Asignadas', recientes: true, vacio: 'Ningún departamento tiene solicitudes abiertas.' },
  { ruta: 'cerradas', estado: 'Cerrada', nombre: 'Cerradas', recientes: true, vacio: 'Todavía no se ha cerrado ninguna solicitud.' },
  { ruta: 'todas', estado: null, nombre: 'Todas', recientes: true, vacio: 'Todavía no ha llegado ninguna solicitud.' },
];

export const nombreEstado: Record<Estado, string> = {
  Recibida: 'Sin clasificar', Clasificada: 'Por asignar', EnRevision: 'Por revisar', Asignada: 'Asignada', Cerrada: 'Cerrada',
};

export const motivos: Record<Motivo, string> = {
  ClasificadorNoDisponible: 'La IA no respondió. Clasifícala tú.',
  RespuestaNoValida: 'La IA no dio una respuesta válida. Clasifícala tú.',
  MensajeAmbiguo: 'La IA no tiene claro qué pide el cliente.',
  MensajeDelicado: 'La IA cree que el mensaje es delicado y pide que lo leas.',
  CategoriaExigeRevision: 'Esta categoría siempre la revisa una persona.',
  ExpresionSensible: 'El mensaje contiene una expresión delicada.',
};

// Los códigos del catálogo no llevan tilde, y «stock» incluye más que existencias. Uno que no esté aquí se muestra tal cual.
const nombres: Record<string, string> = {
  devolucion: 'devolución', logistica: 'logística', administracion: 'administración', atencion: 'atención', stock: 'ventas',
};
export const texto = (codigo: string) => nombres[codigo] ?? codigo;

const relativo = new Intl.RelativeTimeFormat('es', { numeric: 'auto', style: 'short' });
const completo = new Intl.DateTimeFormat('es', { dateStyle: 'long', timeStyle: 'short' });
export const fechaCompleta = (fecha: string) => completo.format(new Date(fecha));
export function haceCuanto(fecha: string, ahora = Date.now()) {
  const minutos = Math.round((new Date(fecha).getTime() - ahora) / 60_000);
  if (minutos > -1) return 'ahora';
  if (minutos > -60) return relativo.format(minutos, 'minute');
  if (minutos > -60 * 24) return relativo.format(Math.round(minutos / 60), 'hour');
  return relativo.format(Math.round(minutos / 60 / 24), 'day');
}

// Las fechas sin hora se tratan en UTC: con la hora local podrían caer en el día anterior.
const enUtc = (fecha: string) => new Date(`${fecha}T00:00:00Z`);
const diaCorto = new Intl.DateTimeFormat('es', { weekday: 'short', timeZone: 'UTC' });
const diaLargo = new Intl.DateTimeFormat('es', { weekday: 'long', day: 'numeric', month: 'long', timeZone: 'UTC' });
const rango = new Intl.DateTimeFormat('es', { day: 'numeric', month: 'long', year: 'numeric', timeZone: 'UTC' });
export const dia = (fecha: string, forma: 'corto' | 'largo') => (forma === 'corto' ? diaCorto : diaLargo).format(enUtc(fecha));
export const semana = (desde: string, hasta: string) => `Semana del ${rango.formatRange(enUtc(desde), enUtc(hasta)).replace(/\s*[–-]\s*/, ' al ')}`;
export function sumarDias(fecha: string, dias: number) {
  const nueva = enUtc(fecha);
  nueva.setUTCDate(nueva.getUTCDate() + dias);
  return nueva.toISOString().slice(0, 10);
}

export const numero = (total: number, singular: string, plural: string) => `${total.toLocaleString('es')} ${total === 1 ? singular : plural}`;
export const porcentaje = (parte: number) => parte.toLocaleString('es', { style: 'percent', maximumFractionDigits: 0 });
export const enumerar = (palabras: string[]) => new Intl.ListFormat('es', { type: 'conjunction' }).format(palabras);

/** La API envía la duración como «00:00:04.8120000». */
export function segundos(duracion: string) {
  const [h, m, s] = duracion.split(':').map(Number);
  return (h * 3600 + m * 60 + s).toLocaleString('es', { maximumFractionDigits: 1 });
}
