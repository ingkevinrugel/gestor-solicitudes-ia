import { QueryClient, QueryClientProvider } from '@tanstack/react-query';
import { cleanup, fireEvent, render, screen, waitFor } from '@testing-library/react';
import { MemoryRouter } from 'react-router';
import { afterEach, expect, test, vi } from 'vitest';
import type { Solicitud } from '../api';
import { Detalle } from './Detalle';

const base: Solicitud = {
  id: '1', canal: 'correo', contacto: 'Bar Norte', mensaje: 'Han llegado rotas', recibidaEn: '2026-12-01T10:00:00Z',
  estado: 'EnRevision', categoria: 'retraso', urgencia: 'media', motivoRevision: 'MensajeDelicado',
  responsable: null, posibleDuplicadoDe: null, cambios: [], intentos: [], mensajes: [], admiteRespuesta: true, sugerencia: null,
};
const catalogo = {
  categorias: [{ codigo: 'retraso', responsable: 'logistica' }, { codigo: 'devolucion', responsable: 'posventa' }],
  urgencias: ['alta', 'media'], respuestas: [{ codigo: 'horario', cuando: 'pregunta el horario', texto: 'Abrimos a las 9:00.' }],
};

/** Simula la API y anota los cambios que recibe. */
function mostrar(solicitud: Partial<Solicitud>, fallo?: { ruta: string; detalle: string }) {
  const enviados: string[] = [];
  vi.stubGlobal('fetch', async (ruta: string, opciones: RequestInit) => {
    if (opciones.method !== 'GET') enviados.push(`${opciones.method} ${ruta} ${opciones.body ?? ''}`.trim());
    if (fallo?.ruta === ruta) return new Response(JSON.stringify({ detail: fallo.detalle }), { status: 409 });
    return new Response(JSON.stringify(ruta === '/api/catalogo' ? catalogo : { ...base, ...solicitud }));
  });
  const alTerminar = vi.fn();
  render(
    <QueryClientProvider client={new QueryClient({ defaultOptions: { queries: { retry: false } } })}>
      <MemoryRouter><Detalle id="1" ruta="revisar" alTerminar={alTerminar} /></MemoryRouter>
    </QueryClientProvider>,
  );
  return { enviados, alTerminar };
}

afterEach(() => { cleanup(); vi.unstubAllGlobals(); });

test('corregir una revisión guarda el cambio, la asigna y pasa a la siguiente', async () => {
  const { enviados, alTerminar } = mostrar({});
  fireEvent.change(await screen.findByLabelText('Categoría'), { target: { value: 'devolucion' } });
  fireEvent.click(screen.getByRole('button', { name: 'Asignar a posventa' }));
  await waitFor(() => expect(alTerminar).toHaveBeenCalled());
  expect(enviados).toEqual([
    'PUT /api/solicitudes/1/clasificacion {"categoria":"devolucion","urgencia":"media"}',
    'POST /api/solicitudes/1/asignar',
  ]);
});

test('aceptar la propuesta de una revisión también queda registrado', async () => {
  const { enviados } = mostrar({});
  fireEvent.click(await screen.findByRole('button', { name: 'Asignar a logística' }));
  await waitFor(() => expect(enviados).toHaveLength(2));
  expect(enviados[0]).toContain('PUT');
});

test('si otra persona se adelanta, muestra el motivo y no avanza', async () => {
  const { alTerminar } = mostrar({}, { ruta: '/api/solicitudes/1/clasificacion', detalle: 'Otra persona la ha cambiado.' });
  fireEvent.click(await screen.findByRole('button', { name: 'Asignar a logística' }));
  expect((await screen.findByRole('alert')).textContent).toBe('Otra persona la ha cambiado.');
  expect(alTerminar).not.toHaveBeenCalled();
});

test('sin clasificar, no se puede asignar hasta completar la frase', async () => {
  mostrar({ estado: 'Recibida', categoria: null, urgencia: null, motivoRevision: null });
  expect((await screen.findByRole<HTMLButtonElement>('button', { name: 'Asignar' })).disabled).toBe(true);
  screen.getByRole('button', { name: 'Clasificar y contestar con IA' });
});

test('una solicitud cerrada es de solo lectura', async () => {
  mostrar({ estado: 'Cerrada', responsable: 'logistica', motivoRevision: null });
  await screen.findByText('Bar Norte');
  expect(screen.queryByRole('button')).toBeNull();
  expect(screen.queryByRole('combobox')).toBeNull();
});

test('responder envía el texto, y sin texto no deja', async () => {
  const { enviados, alTerminar } = mostrar({ estado: 'Asignada', responsable: 'logistica', motivoRevision: null });
  const boton = await screen.findByRole<HTMLButtonElement>('button', { name: 'Enviar respuesta y cerrar' });
  expect(boton.disabled).toBe(true);
  fireEvent.change(screen.getByLabelText(/Tu respuesta/), { target: { value: 'Sale mañana.' } });
  fireEvent.click(boton);
  await waitFor(() => expect(alTerminar).toHaveBeenCalled());
  expect(enviados).toEqual(['POST /api/solicitudes/1/responder {"texto":"Sale mañana."}']);
});

test('una respuesta se puede guardar para otros clientes, con otro texto', async () => {
  const { enviados } = mostrar({ estado: 'Asignada', responsable: 'logistica', motivoRevision: null });
  const boton = await screen.findByRole<HTMLButtonElement>('button', { name: 'Enviar respuesta y cerrar' });
  fireEvent.change(screen.getByLabelText(/Tu respuesta/), { target: { value: 'Ana, te hago un 10 %.' } });
  fireEvent.click(screen.getByRole('switch', { name: 'Enseñar a la IA' }));
  expect(boton.textContent).toBe('Enviar y enseñar a la IA');
  expect(boton.disabled).toBe(true);
  expect(screen.getByLabelText<HTMLTextAreaElement>('Texto para los demás').value).toBe('Ana, te hago un 10 %.');
  fireEvent.change(screen.getByLabelText('Texto para los demás'), { target: { value: 'Hacemos un 10 %.' } });
  fireEvent.change(screen.getByLabelText('Cuándo enviarla'), { target: { value: 'pregunta por cantidad' } });
  fireEvent.change(screen.getByLabelText('Nombre corto'), { target: { value: ' cantidad ' } });
  fireEvent.click(boton);
  await waitFor(() => expect(enviados).toHaveLength(1));
  expect(JSON.parse(enviados[0]!.slice(enviados[0]!.indexOf('{')))).toEqual({
    texto: 'Ana, te hago un 10 %.', guardar: { codigo: 'cantidad', cuando: 'pregunta por cantidad', texto: 'Hacemos un 10 %.' },
  });
});

test('contestar una revisión confirma su clasificación en el mismo envío', async () => {
  const { enviados, alTerminar } = mostrar({});
  fireEvent.change(await screen.findByLabelText(/Tu respuesta/), { target: { value: 'Las cambiamos.' } });
  fireEvent.change(screen.getByLabelText('Categoría'), { target: { value: 'devolucion' } });
  fireEvent.click(screen.getByRole('button', { name: 'Enviar respuesta y cerrar' }));
  await waitFor(() => expect(alTerminar).toHaveBeenCalled());
  expect(enviados).toEqual(['POST /api/solicitudes/1/responder {"texto":"Las cambiamos.","categoria":"devolucion","urgencia":"media"}']);
});

const enviada = (texto: string): Partial<Solicitud> => ({
  estado: 'Cerrada', responsable: 'logistica', motivoRevision: null,
  mensajes: [{ id: 1, tipo: 'Persona', autor: 'Marta', texto, fecha: '2026-12-01T10:00:00Z', enviadoEn: '2026-12-01T10:01:00Z' }],
});

test('una respuesta ya enviada se puede enseñar después a la IA', async () => {
  const { enviados } = mostrar(enviada('Hacemos un 10 %.'));
  fireEvent.click(await screen.findByRole('button', { name: 'Enseñar a la IA' }));
  const guardar = screen.getByRole<HTMLButtonElement>('button', { name: 'Guardar para la IA' });
  expect(guardar.disabled).toBe(true);
  fireEvent.change(screen.getByLabelText('Cuándo enviarla'), { target: { value: 'pregunta por cantidad' } });
  fireEvent.change(screen.getByLabelText('Nombre corto'), { target: { value: 'cantidad' } });
  fireEvent.click(guardar);
  await screen.findByRole('status');
  expect(enviados).toEqual(['POST /api/catalogo/respuestas {"codigo":"cantidad","cuando":"pregunta por cantidad","texto":"Hacemos un 10 %."}']);
});

test('lo que la IA ya sabe no se vuelve a pedir', async () => {
  mostrar(enviada('Abrimos a las 9:00.'));
  await screen.findByText(/La IA ya puede enviar/);
  expect(screen.queryByRole('button', { name: 'Enseñar a la IA' })).toBeNull();
});

test('la sugerencia se puede usar y cambiar antes de enviarla', async () => {
  mostrar({ estado: 'Asignada', responsable: 'logistica', motivoRevision: null, sugerencia: 'Es de un metro.' });
  fireEvent.click(await screen.findByRole('button', { name: 'Usar esta respuesta' }));
  expect(screen.getByLabelText<HTMLTextAreaElement>(/Tu respuesta/).value).toBe('Es de un metro.');
});

test('sin un correo del cliente solo se puede llamar y cerrar', async () => {
  mostrar({ estado: 'Asignada', responsable: 'logistica', motivoRevision: null, admiteRespuesta: false });
  await screen.findByRole('button', { name: 'Cerrar solicitud' });
  expect(screen.queryByLabelText(/Tu respuesta/)).toBeNull();
});

test('muestra lo que recibió el cliente y si ya ha salido', async () => {
  const comun = { fecha: '2026-12-01T10:00:00Z', texto: 'Abrimos a las 9:00.' };
  mostrar({ estado: 'Cerrada', responsable: 'logistica', motivoRevision: null, mensajes: [
    { id: 1, tipo: 'Automatica', autor: 'horario', enviadoEn: '2026-12-01T10:01:00Z', ...comun },
    { id: 2, tipo: 'Espera', autor: null, enviadoEn: null, ...comun },
  ] });
  await screen.findByText('Respuesta automática (horario)');
  expect(screen.getByText(/^Enviado el/)).toBeTruthy();
  expect(screen.getByText('Pendiente de enviar')).toBeTruthy();
  expect(screen.getByText(/Se contestó sola/)).toBeTruthy();
});
