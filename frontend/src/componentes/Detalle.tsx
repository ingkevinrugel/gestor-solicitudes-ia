import { useMutation, useQuery, useQueryClient } from '@tanstack/react-query';
import { useState } from 'react';
import { Link } from 'react-router';
import { api, type Catalogo, type Mensaje, type RespuestaPreparada, type Solicitud } from '../api';
import { fechaCompleta, motivos, nombreEstado, segundos, texto } from '../textos';

export function Detalle({ id, ruta, alTerminar }: { id: string; ruta: string; alTerminar: () => void }) {
  const solicitud = useQuery({
    queryKey: ['solicitud', id], queryFn: () => api.ver(id),
    // El correo sale en menos de un minuto: así se ve cuándo ha salido.
    refetchInterval: (consulta) => consulta.state.data?.mensajes.some((m) => !m.enviadoEn) ? 10_000 : false,
  });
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
  const [respuesta, setRespuesta] = useState('');
  const [guardar, setGuardar] = useState<Partial<RespuestaPreparada> | null>(null);
  const responsable = catalogo.categorias.find((c) => c.codigo === categoria)?.responsable;
  const cambiada = categoria !== (s.categoria ?? '') || urgencia !== (s.urgencia ?? '');
  const porCerrar = s.estado === 'Asignada' && !cambiada;
  const porResponder = s.admiteRespuesta && ['EnRevision', 'Clasificada', 'Asignada'].includes(s.estado);
  const preparada = guardar && completar(guardar, respuesta);
  const puedeEnviar = respuesta.trim() && responsable && urgencia && (!preparada || completa(preparada));
  const escrita = s.estado === 'Cerrada' ? s.mensajes.findLast((m) => m.tipo === 'Persona') : undefined;
  const ultimo = s.intentos.at(-1);

  const accion = useMutation({
    mutationFn: (hacer: { paso: () => Promise<Solicitud>; termina: boolean }) => hacer.paso(),
    onSuccess: (_, hecho) => { if (hecho.termina) alTerminar(); },
    // También tras un error: otra persona ha podido cambiarla.
    onSettled: () => Promise.all([['lista'], ['totales'], ['solicitud', s.id], ...(guardar ? [['catalogo']] : [])].map((queryKey) => cliente.invalidateQueries({ queryKey }))),
  });

  async function asignar() {
    // Confirmar una revisión queda registrado, aunque la persona no cambie nada.
    if (s.estado !== 'Clasificada' || cambiada) await api.corregir(s.id, categoria, urgencia);
    return api.asignar(s.id);
  }

  /** Contestar una revisión también confirma su clasificación. */
  const responder = () => api.responder(s.id, {
    texto: respuesta, guardar: preparada ?? undefined, ...((s.estado === 'EnRevision' || cambiada) && { categoria, urgencia }),
  });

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
          <p className="frase">
            Categoría <strong>{texto(categoria)}</strong>, con urgencia <strong>{urgencia}</strong>.{' '}
            {s.mensajes.some((m) => m.tipo === 'Automatica') ? 'Se contestó sola.' : <>La atendió <strong>{texto(s.responsable ?? '')}</strong>.</>}
          </p>
        ) : (
          <p className="frase">
            Categoría{' '}
            <Hueco nombre="Categoría" valor={categoria} alCambiar={setCategoria} opciones={catalogo.categorias.map((c) => c.codigo)} />
            , con urgencia{' '}
            <Hueco nombre="Urgencia" valor={urgencia} alCambiar={setUrgencia} opciones={catalogo.urgencias} />.
            {responsable && <> {s.estado === 'Asignada' && !cambiada ? 'La atiende' : 'Irá a'}{'\u00a0'}<strong>{texto(responsable)}</strong>.</>}
          </p>
        )}

        {porResponder && (
          <div className="respuesta">
            {s.sugerencia && (
              <div className="sugerencia">
                <p><strong>Ya se contestó algo parecido.</strong> Se escribió para otro cliente: revísala antes de enviarla.</p>
                <p className="correo">{s.sugerencia}</p>
                <button type="button" className="boton secundario" onClick={() => setRespuesta(s.sugerencia!)}>Usar esta respuesta</button>
              </div>
            )}
            <label>
              Tu respuesta para {s.contacto}
              <textarea rows={5} maxLength={4_000} value={respuesta} onChange={(e) => setRespuesta(e.target.value)} />
            </label>
            <div className="ensenar">
              <label className="interruptor">
                <input type="checkbox" role="switch" checked={guardar !== null} onChange={(e) => setGuardar(e.target.checked ? {} : null)} />
                Enseñar a la IA
              </label>
              {guardar
                ? <CamposParaLaIA datos={guardar} texto={respuesta} alCambiar={setGuardar} />
                : <p>Enciéndelo para que la envíe sola cuando otro cliente pregunte lo mismo.</p>}
            </div>
          </div>
        )}
        {porCerrar && !s.admiteRespuesta && <p>El cliente no dejó un correo. Llámale y después cierra la solicitud.</p>}
        {escrita && <Ensenar texto={escrita.texto} sabida={catalogo.respuestas.some((r) => r.texto === escrita.texto)} />}

        {accion.isError && <p className="error" role="alert">{accion.error.message}</p>}
        <div className="acciones">
          {porResponder && (
            <button className="boton" disabled={accion.isPending || !puedeEnviar} onClick={() => accion.mutate({ paso: responder, termina: true })}>
              {guardar ? 'Enviar y enseñar a la IA' : 'Enviar respuesta y cerrar'}
            </button>
          )}
          {porCerrar && (
            <button className={s.admiteRespuesta ? 'boton secundario' : 'boton'} disabled={accion.isPending} onClick={() => accion.mutate({ paso: () => api.cerrar(s.id), termina: true })}>
              {s.admiteRespuesta ? 'Cerrar sin responder' : 'Cerrar solicitud'}
            </button>
          )}
          {s.estado !== 'Cerrada' && (s.estado !== 'Asignada' || cambiada) && (
            <button className={porResponder ? 'boton secundario' : 'boton'} disabled={accion.isPending || !responsable || !urgencia} onClick={() => accion.mutate({ paso: asignar, termina: true })}>
              {responsable ? `Asignar a ${texto(responsable)}` : 'Asignar'}
            </button>
          )}
          {s.estado === 'Recibida' && (
            <button className="boton secundario" disabled={accion.isPending} onClick={() => accion.mutate({ paso: () => api.procesar(s.id), termina: false })}>
              {accion.isPending ? 'Un momento…' : 'Clasificar y contestar con IA'}
            </button>
          )}
        </div>
      </section>

      {s.mensajes.length > 0 && (
        <section className="correos">
          <h3>Correos al cliente</h3>
          <ol>
            {s.mensajes.map((m) => (
              <li key={m.id}>
                <p><strong>{titulo(m)}</strong> <span data-enviado={m.enviadoEn !== null}>{m.enviadoEn ? `Enviado el ${fechaCompleta(m.enviadoEn)}` : 'Pendiente de enviar'}</span></p>
                <p className="correo">{m.texto}</p>
              </li>
            ))}
          </ol>
        </section>
      )}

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

/** Mientras no se retoque, el texto para otros clientes es el mismo que recibió el primero. */
const completar = (datos: Partial<RespuestaPreparada>, texto: string): RespuestaPreparada => ({
  codigo: (datos.codigo ?? '').trim(), cuando: (datos.cuando ?? '').trim(), texto: (datos.texto ?? texto).trim(),
});
const completa = (r: RespuestaPreparada) => Boolean(r.codigo && r.cuando && r.texto);

function CamposParaLaIA({ datos, texto, alCambiar }: {
  datos: Partial<RespuestaPreparada>; texto: string; alCambiar: (datos: Partial<RespuestaPreparada>) => void;
}) {
  return (
    <>
      <p>La IA la enviará sola cuando reconozca la pregunta. Quita lo que solo valga para este cliente. El saludo y la despedida se añaden solos.</p>
      <label>Cuándo enviarla<input placeholder="pregunta por descuentos al comprar mucha cantidad" maxLength={300} value={datos.cuando ?? ''} onChange={(e) => alCambiar({ ...datos, cuando: e.target.value })} /></label>
      <label>Texto para los demás<textarea rows={3} maxLength={2_000} value={datos.texto ?? texto} onChange={(e) => alCambiar({ ...datos, texto: e.target.value })} /></label>
      <label>Nombre corto<input placeholder="descuento por cantidad" maxLength={100} value={datos.codigo ?? ''} onChange={(e) => alCambiar({ ...datos, codigo: e.target.value })} /></label>
    </>
  );
}

/** Para una respuesta que ya se envió. */
function Ensenar({ texto, sabida }: { texto: string; sabida: boolean }) {
  const cliente = useQueryClient();
  const [datos, setDatos] = useState<Partial<RespuestaPreparada> | null>(null);
  const nueva = completar(datos ?? {}, texto);
  const accion = useMutation({
    mutationFn: () => api.ensenar(nueva), onSuccess: () => cliente.invalidateQueries({ queryKey: ['catalogo'] }),
  });

  if (sabida || accion.isSuccess) return <p role="status">La IA ya puede enviar esta respuesta a otros clientes. Se cambia en <Link to="/configuracion">Configuración</Link>.</p>;
  if (!datos) return <button type="button" className="boton" onClick={() => setDatos({})}>Enseñar a la IA</button>;
  return (
    <div className="respuesta">
      <div className="ensenar"><CamposParaLaIA datos={datos} texto={texto} alCambiar={setDatos} /></div>
      {accion.isError && <p className="error" role="alert">{accion.error.message}</p>}
      <div className="acciones">
        <button type="button" className="boton" disabled={accion.isPending || !completa(nueva)} onClick={() => accion.mutate()}>Guardar para la IA</button>
        <button type="button" className="boton secundario" disabled={accion.isPending} onClick={() => setDatos(null)}>Cancelar</button>
      </div>
    </div>
  );
}

function titulo({ tipo, autor }: Mensaje) {
  if (tipo === 'Espera') return 'Aviso de que contestará una persona';
  return tipo === 'Persona' ? `Respuesta de ${autor}` : `Respuesta automática (${autor})`;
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
