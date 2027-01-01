import { useQuery, useQueryClient } from '@tanstack/react-query';
import { useEffect } from 'react';
import { Navigate, Route, Routes } from 'react-router';
import { api, ErrorApi } from './api';
import { Bandeja } from './paginas/Bandeja';
import { Entrada } from './paginas/Entrada';

const sinSesion = (error: unknown) => error instanceof ErrorApi && error.codigo === 401;

export function App() {
  const cliente = useQueryClient();
  const sesion = useQuery({
    queryKey: ['sesion'],
    queryFn: () => api.sesion().catch((error) => { if (sinSesion(error)) return null; throw error; }),
    staleTime: Infinity,
  });

  // Si la sesión caduca mientras se trabaja, cualquier consulta rechazada lleva a la entrada.
  useEffect(() => cliente.getQueryCache().subscribe((evento) => {
    if (evento.type === 'updated' && evento.action.type === 'error' && sinSesion(evento.action.error))
      cliente.setQueryData(['sesion'], null);
  }), [cliente]);

  if (sesion.isPending) return null;
  if (sesion.isError)
    return (
      <main className="aviso-pagina">
        <h1>No hay conexión con el servidor</h1>
        <p>Comprueba que la API está en marcha y vuelve a intentarlo.</p>
        <button className="boton" onClick={() => sesion.refetch()}>Reintentar</button>
      </main>
    );
  if (!sesion.data) return <Entrada alEntrar={(nueva) => cliente.setQueryData(['sesion'], nueva)} />;

  async function salir() {
    await api.salir();
    cliente.setQueryData(['sesion'], null);
    // Borra los datos descargados, para que no los vea quien entre después.
    cliente.removeQueries({ predicate: (consulta) => consulta.queryKey[0] !== 'sesion' });
  }

  return (
    <Routes>
      <Route path="/:filtro/:id?" element={<Bandeja persona={sesion.data.nombre} alSalir={salir} />} />
      <Route path="*" element={<Navigate to="/revisar" replace />} />
    </Routes>
  );
}
