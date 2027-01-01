import { QueryClient, QueryClientProvider } from '@tanstack/react-query';
import { cleanup, fireEvent, render, screen, waitFor } from '@testing-library/react';
import { MemoryRouter } from 'react-router';
import { afterEach, expect, test, vi } from 'vitest';
import type { Solicitud } from '../api';
import { Detalle } from './Detalle';

const base: Solicitud = {
  id: '1', canal: 'correo', contacto: 'Bar Norte', mensaje: 'Han llegado rotas', recibidaEn: '2026-12-01T10:00:00Z',
  estado: 'EnRevision', categoria: 'retraso', urgencia: 'media', motivoRevision: 'MensajeDelicado',
  responsable: null, posibleDuplicadoDe: null, cambios: [], intentos: [],
};
const catalogo = {
  categorias: [{ codigo: 'retraso', responsable: 'logistica' }, { codigo: 'devolucion', responsable: 'posventa' }],
  urgencias: ['alta', 'media'],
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
  screen.getByRole('button', { name: 'Clasificar con IA' });
});

test('una solicitud cerrada es de solo lectura', async () => {
  mostrar({ estado: 'Cerrada', responsable: 'logistica', motivoRevision: null });
  await screen.findByText('Bar Norte');
  expect(screen.queryByRole('button')).toBeNull();
  expect(screen.queryByRole('combobox')).toBeNull();
});
