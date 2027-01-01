export type Estado = 'Recibida' | 'Clasificada' | 'EnRevision' | 'Asignada' | 'Cerrada';

export type Motivo =
  | 'ClasificadorNoDisponible' | 'RespuestaNoValida' | 'MensajeAmbiguo'
  | 'MensajeDelicado' | 'CategoriaExigeRevision' | 'ExpresionSensible';

interface Comun {
  id: string;
  canal: string;
  contacto: string;
  recibidaEn: string;
  estado: Estado;
  categoria: string | null;
  urgencia: string | null;
  motivoRevision: Motivo | null;
  responsable: string | null;
  posibleDuplicadoDe: string | null;
}

export interface Resumen extends Comun { extracto: string }

export interface Solicitud extends Comun {
  mensaje: string;
  cambios: {
    persona: string; fecha: string;
    categoriaAnterior: string | null; urgenciaAnterior: string | null;
    categoriaNueva: string; urgenciaNueva: string;
  }[];
  intentos: { modelo: string; duracion: string; resultado: string }[];
  mensajes: Mensaje[];
  /** Falso si el cliente no dejó un correo al que escribir. */
  admiteRespuesta: boolean;
  /** Lo que se contestó a otro cliente en un caso parecido. */
  sugerencia: string | null;
}

/** Correo al cliente. «autor» es la respuesta que eligió la IA o la persona que lo escribió. */
export interface Mensaje {
  id: number;
  tipo: 'Automatica' | 'Espera' | 'Persona';
  texto: string;
  fecha: string;
  autor: string | null;
  enviadoEn: string | null;
}

export interface Pagina { solicitudes: Resumen[]; siguiente: number | null }
export interface RespuestaPreparada { codigo: string; cuando: string; texto: string }
export interface Catalogo {
  categorias: { codigo: string; responsable: string; exigeRevision: boolean }[];
  urgencias: string[];
  expresionesDeRevision: string[];
  guia: string;
  respuestas: RespuestaPreparada[];
  /** Se devuelve al guardar, para no pisar los cambios de otra persona. */
  version: string;
}
/** Las fechas llegan como «2026-12-28». */
export interface Informe {
  desde: string;
  hasta: string;
  recibidas: number;
  porCategoria: { categoria: string | null; total: number }[];
  porDia: { dia: string; total: number }[];
  resueltasPorIA: number;
  decididasPorPersonas: number;
  contestadasSolas: number;
  pendientes: number;
}
export interface Sesion { nombre: string }

export class ErrorApi extends Error {
  constructor(readonly codigo: number, mensaje: string) { super(mensaje); }
}

const mensajes: Record<number, string> = {
  401: 'La sesión ha caducado. Vuelve a entrar.',
  404: 'Esta solicitud no existe.',
  429: 'Demasiados intentos. Espera un minuto y vuelve a probar.',
};

async function pedir<T>(ruta: string, metodo = 'GET', cuerpo?: unknown): Promise<T> {
  let respuesta: Response;
  try {
    respuesta = await fetch(`/api/${ruta}`, {
      method: metodo,
      headers: cuerpo === undefined ? undefined : { 'Content-Type': 'application/json' },
      body: cuerpo === undefined ? undefined : JSON.stringify(cuerpo),
    });
  } catch {
    throw new ErrorApi(0, 'No hay conexión con el servidor.');
  }
  if (!respuesta.ok) {
    const detalle = await respuesta.json().then((d) => d?.detail as string | undefined, () => undefined);
    throw new ErrorApi(respuesta.status, detalle ?? mensajes[respuesta.status] ?? 'El servidor no ha podido completar la operación.');
  }
  return respuesta.status === 204 ? (undefined as T) : respuesta.json();
}

export const api = {
  sesion: () => pedir<Sesion>('sesion'),
  entrar: (cuenta: string, clave: string) => pedir<Sesion>('sesion', 'POST', { cuenta, clave }),
  salir: () => pedir<void>('sesion', 'DELETE'),
  totales: () => pedir<Record<Estado, number>>('solicitudes/totales'),
  listar: (estado: Estado | null, recientes: boolean, despuesDe: number) =>
    pedir<Pagina>(`solicitudes?limite=50&recientes=${recientes}&despuesDe=${despuesDe}${estado ? `&estado=${estado}` : ''}`),
  ver: (id: string) => pedir<Solicitud>(`solicitudes/${id}`),
  catalogo: () => pedir<Catalogo>('catalogo'),
  guardarCatalogo: (catalogo: Catalogo) => pedir<Catalogo>('catalogo', 'PUT', catalogo),
  informe: (dia: string | null) => pedir<Informe>(`informes/semanal?${dia ? `dia=${encodeURIComponent(dia)}` : 'actual=true'}`),
  procesar: (id: string) => pedir<Solicitud>(`solicitudes/${id}/procesar`, 'POST'),
  corregir: (id: string, categoria: string, urgencia: string) =>
    pedir<Solicitud>(`solicitudes/${id}/clasificacion`, 'PUT', { categoria, urgencia }),
  asignar: (id: string) => pedir<Solicitud>(`solicitudes/${id}/asignar`, 'POST'),
  /** Con «guardar», la IA podrá enviar ese texto a otros clientes. Con la clasificación, la confirma a la vez. */
  responder: (id: string, datos: { texto: string; guardar?: RespuestaPreparada; categoria?: string; urgencia?: string }) =>
    pedir<Solicitud>(`solicitudes/${id}/responder`, 'POST', datos),
  /** Añade un texto a los que la IA puede enviar sola. */
  ensenar: (respuesta: RespuestaPreparada) => pedir<Catalogo>('catalogo/respuestas', 'POST', respuesta),
  cerrar: (id: string) => pedir<Solicitud>(`solicitudes/${id}/cerrar`, 'POST'),
};
