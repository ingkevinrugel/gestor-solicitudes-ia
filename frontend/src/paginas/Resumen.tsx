import { keepPreviousData, useQuery } from '@tanstack/react-query';
import type { ReactNode } from 'react';
import { Link, useSearchParams } from 'react-router';
import { api, type Informe } from '../api';
import { dia, numero, porcentaje, semana, sumarDias, texto } from '../textos';

export function Resumen() {
  const [parametros] = useSearchParams();
  const elegida = parametros.get('semana');
  // La API decide cuál es la semana actual, con la zona horaria del negocio.
  const actual = useQuery({ queryKey: ['informe', null], queryFn: () => api.informe(null), refetchInterval: 60_000 });
  const informe = useQuery({
    queryKey: ['informe', elegida], queryFn: () => api.informe(elegida), refetchInterval: 60_000, placeholderData: keepPreviousData,
  });
  const datos = informe.data;
  const haySiguiente = datos && actual.data && datos.desde < actual.data.desde;

  return (
    <main className="trabajo hoja">
      <header className="hoja-cabecera">
        <h1>{datos ? semana(datos.desde, datos.hasta) : 'Resumen semanal'}</h1>
        {datos && (
          <nav className="semanas" aria-label="Cambiar de semana">
            <Link className="boton secundario" to={`?semana=${sumarDias(datos.desde, -7)}`}>Semana anterior</Link>
            {haySiguiente && <Link className="boton secundario" to={`?semana=${sumarDias(datos.desde, 7)}`}>Semana siguiente</Link>}
          </nav>
        )}
      </header>
      {informe.isError && <p className="error" role="alert">{informe.error.message}</p>}
      {datos && <Cifras informe={datos} cargando={informe.isPlaceholderData} />}
    </main>
  );
}

function Cifras({ informe: i, cargando }: { informe: Informe; cargando: boolean }) {
  const sinDecidir = i.recibidas - i.resueltasPorIA - i.decididasPorPersonas;
  const abiertas = <p className="nota">Ahora mismo hay {numero(i.pendientes, 'solicitud', 'solicitudes')} sin cerrar, contando todas las semanas.</p>;
  if (i.recibidas === 0) return <div data-cargando={cargando}><p className="resumen-frase">No llegó ninguna solicitud.</p>{abiertas}</div>;

  return (
    <div className="resumen" data-cargando={cargando}>
      <p className="resumen-frase">
        {i.recibidas === 1 ? 'Ha llegado' : 'Han llegado'} <strong>{numero(i.recibidas, 'solicitud', 'solicitudes')}</strong>.
        La IA clasificó <strong>{i.resueltasPorIA.toLocaleString('es')}</strong> sin ayuda,
        las personas decidieron <strong>{i.decididasPorPersonas.toLocaleString('es')}</strong> y{' '}
        {sinDecidir > 0
          ? <mark>{sinDecidir.toLocaleString('es')} {sinDecidir === 1 ? 'sigue' : 'siguen'} sin decidir</mark>
          : 'no queda ninguna sin decidir'}.
        {i.contestadasSolas > 0 && <> <strong>{i.contestadasSolas.toLocaleString('es')}</strong> {i.contestadasSolas === 1 ? 'se contestó sola' : 'se contestaron solas'}.</>}
      </p>
      <div className="graficos">
        <Barras titulo="Por día" forma="columnas" total={i.recibidas} filas={i.porDia.map((d) => ({
          clave: d.dia, nombre: dia(d.dia, 'corto'), completo: dia(d.dia, 'largo'), total: d.total,
        }))} />
        <Barras titulo="Por categoría" forma="filas" total={i.recibidas} filas={i.porCategoria.map((c) => ({
          clave: c.categoria ?? '', nombre: c.categoria ? texto(c.categoria) : 'sin clasificar', total: c.total, apagada: c.categoria === null,
        }))} />
      </div>
      {abiertas}
    </div>
  );
}

interface FilaDeBarras { clave: string; nombre: string; completo?: string; total: number; apagada?: boolean }

/** Cada valor está escrito junto a su barra, así que el gráfico se lee igual sin verlo. */
function Barras({ titulo, forma, total, filas }: { titulo: ReactNode; forma: 'columnas' | 'filas'; total: number; filas: FilaDeBarras[] }) {
  const mayor = Math.max(1, ...filas.map((f) => f.total));
  return (
    <section className="grafico">
      <h2>{titulo}</h2>
      <ol className={forma}>
        {filas.map((f) => (
          <li key={f.clave} tabIndex={0}>
            <span className="barra-nombre">{f.nombre}</span>
            <span className="barra-hueco">
              <span className="barra" data-apagada={f.apagada} style={{ '--parte': f.total / mayor }} />
              <span className="barra-total">{f.total.toLocaleString('es')}</span>
            </span>
            <span className="pista"><strong>{porcentaje(f.total / total)}</strong> de la semana{f.completo && <><br />{f.completo}</>}</span>
          </li>
        ))}
      </ol>
    </section>
  );
}
