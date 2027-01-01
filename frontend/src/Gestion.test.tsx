import { QueryClient, QueryClientProvider } from '@tanstack/react-query';
import { cleanup, fireEvent, render, screen } from '@testing-library/react';
import { MemoryRouter } from 'react-router';
import { afterEach, expect, test, vi } from 'vitest';
import type { Catalogo } from './api';
import { App } from './App';

const catalogo: Catalogo = {
  categorias: [{ codigo: 'stock', responsable: 'ventas', exigeRevision: false }],
  urgencias: ['alta', 'baja'], expresionesDeRevision: ['abogado'], guia: 'stock: disponibilidad', respuestas: [], version: 'v1',
};
const informe = {
  desde: '2026-12-28', hasta: '2027-01-03', recibidas: 32, resueltasPorIA: 20, decididasPorPersonas: 3, contestadasSolas: 5, pendientes: 31,
  porCategoria: [{ categoria: 'stock', total: 24 }, { categoria: null, total: 8 }],
  porDia: ['28', '29', '30', '31'].map((d) => ({ dia: `2026-12-${d}`, total: 8 })),
};

function abrir(ruta: string, guardar: (enviado: Catalogo) => Response = () => Response.json(catalogo)) {
  const pedidos: string[] = [];
  vi.stubGlobal('fetch', async (direccion: string, { method, body }: RequestInit) => {
    pedidos.push(direccion);
    if (direccion === '/api/sesion') return Response.json({ nombre: 'Marta Ruiz' });
    if (direccion === '/api/catalogo') return method === 'PUT' ? guardar(JSON.parse(body as string)) : Response.json(catalogo);
    if (direccion.startsWith('/api/informes')) {
      const pasada = direccion.includes('dia=');
      return Response.json(pasada ? { ...informe, desde: '2026-12-21', hasta: '2026-12-27' } : informe);
    }
    return Response.json(direccion.endsWith('totales') ? { EnRevision: 0 } : { solicitudes: [], siguiente: null });
  });
  render(<QueryClientProvider client={new QueryClient()}><MemoryRouter initialEntries={[ruta]}><App /></MemoryRouter></QueryClientProvider>);
  return pedidos;
}

// Los navegadores recientes devuelven una promesa; jsdom no tiene esta función.
Element.prototype.scrollIntoView = (() => Promise.resolve()) as unknown as Element['scrollIntoView'];

afterEach(() => { cleanup(); vi.unstubAllGlobals(); });

test('la portada se ve sin entrar, no pide datos y dice cómo encender lo que falta', async () => {
  const pedidos: string[] = [];
  vi.stubGlobal('fetch', async (direccion: string) => {
    pedidos.push(direccion);
    if (direccion.includes(':11434')) throw new TypeError('Failed to fetch');
    return new Response();
  });
  render(<QueryClientProvider client={new QueryClient()}><MemoryRouter><App /></MemoryRouter></QueryClientProvider>);
  expect((await screen.findByText('Apagado.')).parentElement!.textContent).toContain('Abre Ollama');
  expect(await screen.findAllByText('Encendido')).toHaveLength(4);
  expect(screen.getByRole('link', { name: 'Configuración' }).getAttribute('href')).toBe('/configuracion');
  expect(pedidos.filter((p) => p.startsWith('/api'))).toEqual([]);

  fireEvent.click(screen.getByRole('button', { name: /quemadura/ }));
  expect(screen.getByText('Una persona')).toBeTruthy();
  fireEvent.click(screen.getByRole('button', { name: 'Ollama' }));
  expect(screen.getByRole('heading', { name: 'Ollama' })).toBeTruthy();
});

test('el resumen cuadra y permite volver a semanas anteriores', async () => {
  const pedidos = abrir('/resumen');
  await screen.findByText('9 siguen sin decidir');
  expect(screen.getByRole('heading', { level: 1 }).textContent).toBe('Semana del 28 de diciembre de 2026 al 3 de enero de 2027');
  expect(screen.queryByText('Semana siguiente')).toBeNull();
  expect(screen.getByText(/se contestaron solas/).textContent).toContain('5 se contestaron solas');

  fireEvent.click(screen.getByText('Semana anterior'));
  await screen.findByText('Semana siguiente');
  expect(pedidos).toContain('/api/informes/semanal?dia=2026-12-21');
});

test('la configuración conserva el borrador al cambiar de página y se guarda entera', async () => {
  let enviado: Catalogo | undefined;
  abrir('/configuracion', (datos) => { enviado = datos; return Response.json({ ...datos, version: 'v2' }); });
  fireEvent.click(await screen.findByRole('button', { name: 'Añadir categoría' }));
  fireEvent.change(screen.getAllByLabelText('Categoría')[1]!, { target: { value: ' garantía ' } });
  fireEvent.change(screen.getByLabelText('Responsable de garantía'), { target: { value: 'posventa' } });
  fireEvent.change(screen.getByLabelText('Expresiones delicadas'), { target: { value: 'abogado\n\n herido ' } });
  fireEvent.click(screen.getByRole('button', { name: 'Añadir respuesta' }));
  fireEvent.change(screen.getByLabelText('Nombre de la respuesta'), { target: { value: ' horario ' } });
  fireEvent.change(screen.getByLabelText('Cuándo enviar horario'), { target: { value: 'pregunta el horario' } });
  fireEvent.change(screen.getByLabelText('Texto de horario'), { target: { value: 'De 9 a 18.' } });
  expect(screen.getByText(/La guía no menciona garantía/)).toBeTruthy();

  fireEvent.click(screen.getByText('Resumen semanal'));
  await screen.findByText('Por día');
  fireEvent.click(screen.getByText('Configuración'));
  fireEvent.click(screen.getByRole('button', { name: 'Guardar cambios' }));
  await screen.findByRole('status');
  expect(enviado).toEqual({
    ...catalogo, expresionesDeRevision: ['abogado', 'herido'],
    respuestas: [{ codigo: 'horario', cuando: 'pregunta el horario', texto: 'De 9 a 18.' }],
    categorias: [...catalogo.categorias, { codigo: 'garantía', responsable: 'posventa', exigeRevision: false }],
  });
});

test('si otra persona guardó antes, se explica y no se pierde lo escrito', async () => {
  abrir('/configuracion', () => Response.json({ detail: 'Otra persona cambió la configuración mientras la editabas.' }, { status: 409 }));
  fireEvent.change(await screen.findByLabelText('Responsable de stock'), { target: { value: 'almacen' } });
  fireEvent.click(screen.getByRole('button', { name: 'Guardar cambios' }));
  expect((await screen.findByRole('alert')).textContent).toContain('Descarta los tuyos');
  expect((screen.getByLabelText('Responsable de stock') as HTMLInputElement).value).toBe('almacen');
  fireEvent.click(screen.getByRole('button', { name: 'Descartar' }));
  await vi.waitFor(() => expect((screen.getByLabelText('Responsable de stock') as HTMLInputElement).value).toBe('ventas'));
});
