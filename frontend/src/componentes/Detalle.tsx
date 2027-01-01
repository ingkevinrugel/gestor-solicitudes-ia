import { useMutation, useQuery, useQueryClient } from '@tanstack/react-query';
import { useState } from 'react';
import { Link } from 'react-router';
import { api, type Catalogo, type Solicitud } from '../api';
import { fechaCompleta, motivos, nombreEstado, segundos, texto } from '../textos';

export function Detalle({ id, ruta, alTerminar }: { id: string; ruta: string; alTerminar: () => void }) {
  const solicitud = useQuery({ queryKey: ['solicitud', id], queryFn: () => api.ver(id) });
  const catalogo = useQuery({ queryKey: ['catalogo'], queryFn: api.catalogo, staleTime: 300_000 });
  const error = solicitud.error ?? catalogo.error;

  return (
    <article className="detalle">
      <Link className="volver" to={`/${ruta}`}>Volver a la lista</Link>
      {error && <p className="error" role="alert">{error.message}</p>}
      {solicitud.data && catalogo.data && (
        // La clave reinicia la frase cuando cambia la clasificación guardada.
        <Contenido
          key={`${solicitud.data.estado}-${solicitud.data.categoria}-${solicitud.data.urgencia}`}
          solicitud={solicitud.data} catalogo={catalogo.data} ruta={ruta} alTerminar={alTerminar}
        />
      )}
    </article>
  );
}

function Contenido({ solicitud: s, catalogo, ruta, alTerminar }: {
  solicitud: Solicitud; catalogo: Catalogo; ruta: string; alTerminar: () => void;
}) {
  const cliente = useQueryClient();
  const [categoria, setCategoria] = useState(s.categoria ?? '');
  const [urgencia, setUrgencia] = useState(s.urgencia ?? '');
  const responsable = catalogo.categorias.find((c) => c.codigo === categoria)?.responsable;
  const cambiada = categoria !== (s.categoria ?? '') || urgencia !== (s.urgencia ?? '');
  const ultimo = s.intentos.at(-1);

  const accion = useMutation({
    mutationFn: (hacer: { paso: () => Promise<Solicitud>; termina: boolean }) => hacer.paso(),
    onSuccess: (_, hecho) => { if (hecho.termina) alTerminar(); },
    // También tras un error: otra persona ha podido cambiarla.
    onSettled: () => Promise.all([['lista'], ['totales'], ['solicitud', s.id]].map((queryKey) => cliente.invalidateQueries({ queryKey }))),
  });

  async function asignar() {
    // Confirmar una revisión queda registrado, aunque la persona no cambie nada.
    if (s.estado !== 'Clasificada' || cambiada) await api.corregir(s.id, categoria, urgencia);
    return api.asignar(s.id);
  }

  return (
    <>
      <header>
        <h2>{s.contacto}</h2>
        <p><time dateTime={s.recibidaEn}>{fechaCompleta(s.recibidaEn)}</time>, por {s.canal}</p>
        <p className="estado" data-estado={s.estado}>{nombreEstado[s.estado]}</p>
      </header>

      {s.posibleDuplicadoDe && (
        <p className="nota">El mismo contacto ya envió este texto. <Link to={`/${ruta}/${s.posibleDuplicadoDe}`}>Ver la anterior</Link></p>
      )}

      <blockquote className="mensaje">{s.mensaje}</blockquote>

      <section className="decision" data-espera={s.estado === 'EnRevision'} aria-label="Clasificación">
        {s.motivoRevision && <p className="motivo">{motivos[s.motivoRevision]}</p>}
        {s.estado === 'Cerrada' ? (
          <p className="frase">Categoría <strong>{texto(categoria)}</strong>, con urgencia <strong>{urgencia}</strong>. La atendió <strong>{texto(s.responsable ?? '')}</strong>.</p>
        ) : (
          <p className="frase">
            Categoría{' '}
            <Hueco nombre="Categoría" valor={categoria} alCambiar={setCategoria} opciones={catalogo.categorias.map((c) => c.codigo)} />
            , con urgencia{' '}
            <Hueco nombre="Urgencia" valor={urgencia} alCambiar={setUrgencia} opciones={catalogo.urgencias} />.
            {responsable && <> {s.estado === 'Asignada' && !cambiada ? 'La atiende' : 'Irá a'}{'\u00a0'}<strong>{texto(responsable)}</strong>.</>}
          </p>
        )}

        {accion.isError && <p className="error" role="alert">{accion.error.message}</p>}
        <div className="acciones">
          {s.estado === 'Asignada' && !cambiada && (
            <button className="boton" disabled={accion.isPending} onClick={() => accion.mutate({ paso: () => api.cerrar(s.id), termina: true })}>
              Cerrar solicitud
            </button>
          )}
          {s.estado !== 'Cerrada' && (s.estado !== 'Asignada' || cambiada) && (
            <button className="boton" disabled={accion.isPending || !responsable || !urgencia} onClick={() => accion.mutate({ paso: asignar, termina: true })}>
              {responsable ? `Asignar a ${texto(responsable)}` : 'Asignar'}
            </button>
          )}
          {s.estado === 'Recibida' && (
            <button className="boton secundario" disabled={accion.isPending} onClick={() => accion.mutate({ paso: () => api.clasificar(s.id), termina: false })}>
              {accion.isPending ? 'Clasificando…' : 'Clasificar con IA'}
            </button>
          )}
        </div>
      </section>

      {(ultimo || s.cambios.length > 0) && (
        <section className="historial">
          <h3>Historial</h3>
          <ol>
            {ultimo && (
              <li>{ultimo.resultado === 'Valido' ? `La IA la leyó en ${segundos(ultimo.duracion)} s` : 'La IA no pudo clasificarla'} ({ultimo.modelo})</li>
            )}
            {s.cambios.map((c) => (
              <li key={c.fecha}>
                {c.categoriaAnterior === c.categoriaNueva && c.urgenciaAnterior === c.urgenciaNueva
                  ? `${c.persona} confirmó la propuesta: ${texto(c.categoriaNueva)}, ${c.urgenciaNueva}`
                  : `${c.persona} la cambió a ${texto(c.categoriaNueva)}, ${c.urgenciaNueva}${c.categoriaAnterior ? ` (antes ${texto(c.categoriaAnterior)}, ${c.urgenciaAnterior})` : ''}`}
                <time dateTime={c.fecha}>{fechaCompleta(c.fecha)}</time>
              </li>
            ))}
          </ol>
        </section>
      )}
    </>
  );
}

function Hueco({ nombre, valor, opciones, alCambiar }: {
  nombre: string; valor: string; opciones: string[]; alCambiar: (valor: string) => void;
}) {
  return (
    <select className="hueco" aria-label={nombre} value={valor} onChange={(e) => alCambiar(e.target.value)}>
      <option value="" disabled>elige</option>
      {/* Una categoría que ya no está en la configuración se sigue viendo. */}
      {valor && !opciones.includes(valor) && <option value={valor} disabled>{texto(valor)}</option>}
      {opciones.map((o) => <option key={o} value={o}>{texto(o)}</option>)}
    </select>
  );
}
