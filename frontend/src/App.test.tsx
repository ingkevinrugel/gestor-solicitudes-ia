import { QueryClient, QueryClientProvider } from '@tanstack/react-query';
import { cleanup, fireEvent, render, screen } from '@testing-library/react';
import { MemoryRouter } from 'react-router';
import { afterEach, expect, test, vi } from 'vitest';
import { App } from './App';

afterEach(() => { cleanup(); vi.unstubAllGlobals(); });

test('entrar muestra la bandeja y salir vuelve a la entrada', async () => {
  let dentro = false;
  vi.stubGlobal('fetch', async (ruta: string, { method }: RequestInit) => {
    if (ruta === '/api/sesion') {
      if (method !== 'GET') dentro = method === 'POST';
      if (method === 'DELETE') return new Response(null, { status: 204 });
      return dentro ? Response.json({ nombre: 'Marta Ruiz' }) : new Response(null, { status: 401 });
    }
    return Response.json(ruta.endsWith('totales') ? { EnRevision: 0 } : { solicitudes: [], siguiente: null });
  });
  render(
    <QueryClientProvider client={new QueryClient()}><MemoryRouter initialEntries={['/revisar']}><App /></MemoryRouter></QueryClientProvider>,
  );

  fireEvent.change(await screen.findByLabelText('Usuario'), { target: { value: 'marta' } });
  fireEvent.change(screen.getByLabelText('Contraseña'), { target: { value: 'secreta' } });
  fireEvent.click(screen.getByRole('button', { name: 'Entrar' }));
  await screen.findByText('Marta Ruiz');

  fireEvent.click(screen.getByRole('button', { name: 'Salir' }));
  await screen.findByLabelText('Contraseña');
  expect(screen.queryByText('Marta Ruiz')).toBeNull();
});
