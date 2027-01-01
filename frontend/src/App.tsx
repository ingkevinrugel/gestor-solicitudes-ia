import { useQuery, useQueryClient } from '@tanstack/react-query';
import { useEffect, useState } from 'react';
import { Navigate, Route, Routes } from 'react-router';
import { api, ErrorApi } from './api';
import { Marco } from './componentes/Marco';
import { Bandeja } from './paginas/Bandeja';
import { Configuracion, type Borrador } from './paginas/Configuracion';
import { Entrada } from './paginas/Entrada';
import { Portada } from './paginas/Portada';
import { Resumen } from './paginas/Resumen';

const sinSesion = (error: unknown) => error instanceof ErrorApi && error.codigo === 401;

export function App() {
  return (
    <Routes>
      <Route path="/" element={<Portada />} />
      <Route path="*" element={<ConSesion />} />
    </Routes>
  );
}

/** Todo lo que no es la portada exige haber entrado. */
function ConSesion() {
  const cliente = useQueryClient();
  const [borrador, setBorrador] = useState<Borrador | null>(null);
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
    setBorrador(null);
    // Borra los datos descargados, para que no los vea quien entre después.
    cliente.removeQueries({ predicate: (consulta) => consulta.queryKey[0] !== 'sesion' });
  }

  return (
    <Routes>
      <Route element={<Marco persona={sesion.data.nombre} alSalir={salir} />}>
        <Route path="/resumen" element={<Resumen />} />
        <Route path="/configuracion" element={<Configuracion borrador={borrador} alEditar={setBorrador} />} />
        <Route path="/:filtro/:id?" element={<Bandeja />} />
      </Route>
      <Route path="*" element={<Navigate to="/" replace />} />
    </Routes>
  );
}
