import { useQuery } from '@tanstack/react-query';
import { useEffect, useRef } from 'react';
import { Link, NavLink, Outlet, useLocation } from 'react-router';
import { api } from '../api';
import { filtros } from '../textos';

/** El menú y el hueco donde se abre cada pantalla. */
export function Marco({ persona, alSalir }: { persona: string; alSalir: () => void }) {
  const totales = useQuery({ queryKey: ['totales'], queryFn: api.totales, refetchInterval: 30_000 });
  const total = (estado: (typeof filtros)[number]['estado']) =>
    totales.data && (estado ? totales.data[estado] : Object.values(totales.data).reduce((a, b) => a + b, 0));

  // En el móvil el menú se desliza: la sección abierta tiene que quedar a la vista.
  const menu = useRef<HTMLUListElement>(null);
  const { pathname } = useLocation();
  useEffect(() => {
    menu.current?.querySelector('[aria-current]')?.scrollIntoView?.({ block: 'nearest', inline: 'center' });
  }, [pathname, totales.isSuccess]); // Los contadores, al llegar, ensanchan el menú.

  return (
    <div className="marco">
      <nav className="menu" aria-label="Principal">
        <p className="marca"><img src="/icono.svg" alt="" width="28" height="28" />Gestor de solicitudes</p>
        <Link className="boton claro" to="/">Menú principal</Link>
        <ul ref={menu}>
          {filtros.map((f) => (
            <li key={f.ruta}>
              <NavLink to={`/${f.ruta}`} data-espera={f.estado === 'EnRevision' && !!total(f.estado)}>
                <span>{f.nombre}</span><span className="cuenta">{total(f.estado)?.toLocaleString('es')}</span>
              </NavLink>
            </li>
          ))}
          <li className="aparte"><NavLink to="/resumen">Resumen semanal</NavLink></li>
          <li><NavLink to="/configuracion">Configuración</NavLink></li>
        </ul>
        <div className="persona"><span>{persona}</span><button onClick={alSalir}>Salir</button></div>
      </nav>
      <Outlet />
    </div>
  );
}
