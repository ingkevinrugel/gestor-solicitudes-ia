import { useInfiniteQuery, useQuery } from '@tanstack/react-query';
import { Link, Navigate, NavLink, useNavigate, useParams } from 'react-router';
import { api, type Resumen } from '../api';
import { Detalle } from '../componentes/Detalle';
import { fechaCompleta, filtros, haceCuanto, nombreEstado, texto } from '../textos';

export function Bandeja({ persona, alSalir }: { persona: string; alSalir: () => void }) {
  const { filtro: ruta, id } = useParams();
  const navegar = useNavigate();
  const filtro = filtros.find((f) => f.ruta === ruta);
  const totales = useQuery({ queryKey: ['totales'], queryFn: api.totales, refetchInterval: 30_000 });
  const lista = useInfiniteQuery({
    queryKey: ['lista', filtro?.estado],
    queryFn: ({ pageParam }) => api.listar(filtro!.estado, pageParam),
    initialPageParam: 0,
    getNextPageParam: (pagina) => pagina.siguiente,
    refetchInterval: 30_000,
    enabled: filtro !== undefined,
  });
  if (!filtro) return <Navigate to="/revisar" replace />;

  const solicitudes = lista.data?.pages.flatMap((p) => p.solicitudes) ?? [];
  const total = (estado: (typeof filtros)[number]['estado']) =>
    totales.data && (estado ? totales.data[estado] : Object.values(totales.data).reduce((a, b) => a + b, 0));

  /** Al terminar una solicitud se abre la siguiente, para revisar sin volver a la lista. */
  function avanzar() {
    if (filtro!.estado === null) return;
    const posicion = solicitudes.findIndex((s) => s.id === id);
    const otra = solicitudes[posicion + 1] ?? solicitudes[posicion - 1];
    navegar(otra ? `/${filtro!.ruta}/${otra.id}` : `/${filtro!.ruta}`);
  }

  return (
    <div className="marco" data-abierta={id !== undefined}>
      <nav className="menu" aria-label="Solicitudes por estado">
        <p className="marca"><img src="/icono.svg" alt="" width="28" height="28" />Gestor de solicitudes</p>
        <ul>
          {filtros.map((f) => (
            <li key={f.ruta}>
              <NavLink to={`/${f.ruta}`} data-espera={f.estado === 'EnRevision' && !!total(f.estado)}>
                <span>{f.nombre}</span><span className="cuenta">{total(f.estado)?.toLocaleString('es')}</span>
              </NavLink>
            </li>
          ))}
        </ul>
        <div className="persona"><span>{persona}</span><button onClick={alSalir}>Salir</button></div>
      </nav>

      <main className="trabajo">
        <section className="lista" aria-label={filtro.nombre}>
          <h1>{filtro.nombre}</h1>
          {lista.isError && <p className="error" role="alert">{lista.error.message}</p>}
          {lista.isSuccess && solicitudes.length === 0 && <p className="vacio">{filtro.vacio}</p>}
          <ul>
            {solicitudes.map((s) => <Fila key={s.id} solicitud={s} ruta={filtro.ruta} actual={s.id === id} conEstado={filtro.estado === null} />)}
          </ul>
          {lista.hasNextPage && (
            <button className="boton secundario" onClick={() => lista.fetchNextPage()} disabled={lista.isFetchingNextPage}>
              {lista.isFetchingNextPage ? 'Cargando…' : 'Cargar más'}
            </button>
          )}
        </section>
        {id
          ? <Detalle key={id} id={id} ruta={filtro.ruta} alTerminar={avanzar} />
          : <p className="sin-elegir">{solicitudes.length > 0 ? 'Elige una solicitud para leerla.' : ''}</p>}
      </main>
    </div>
  );
}

function Fila({ solicitud: s, ruta, actual, conEstado }: { solicitud: Resumen; ruta: string; actual: boolean; conEstado: boolean }) {
  return (
    <li>
      <Link to={`/${ruta}/${s.id}`} className="fila" aria-current={actual || undefined}>
        <span className="fila-contacto">{s.contacto}</span>
        <time dateTime={s.recibidaEn} title={fechaCompleta(s.recibidaEn)}>{haceCuanto(s.recibidaEn)}</time>
        <span className="fila-extracto">{s.extracto}</span>
        <span className="fila-datos">
          {conEstado && <span>{nombreEstado[s.estado]}</span>}
          {s.categoria && <span>{texto(s.categoria)}</span>}
          {s.urgencia && <span data-urgencia={s.urgencia}>{s.urgencia}</span>}
          {s.posibleDuplicadoDe && <span>posible duplicado</span>}
        </span>
      </Link>
    </li>
  );
}
