import { useMutation, useQuery, useQueryClient } from '@tanstack/react-query';
import { useEffect, type FormEvent, type ReactNode } from 'react';
import { api, type Catalogo } from '../api';
import { enumerar } from '../textos';

const LONGITUD_GUIA = 4_000;

/** El catálogo tal como se escribe en pantalla, con una expresión por línea. */
export type Borrador = Omit<Catalogo, 'expresionesDeRevision'> & { expresiones: string };

const aBorrador = ({ expresionesDeRevision, ...resto }: Catalogo): Borrador => ({ ...resto, expresiones: expresionesDeRevision.join('\n') });
const aCatalogo = ({ expresiones, ...resto }: Borrador): Catalogo => ({
  ...resto,
  categorias: resto.categorias.map((c) => ({ ...c, codigo: c.codigo.trim() })),
  urgencias: resto.urgencias.map((u) => u.trim()),
  respuestas: resto.respuestas.map((r) => ({ ...r, codigo: r.codigo.trim() })),
  expresionesDeRevision: expresiones.split('\n').map((e) => e.trim()).filter(Boolean),
});

/** El borrador vive fuera de la pantalla: cambiar de página no pierde lo escrito. */
export function Configuracion({ borrador, alEditar }: { borrador: Borrador | null; alEditar: (borrador: Borrador | null) => void }) {
  const cliente = useQueryClient();
  const catalogo = useQuery({ queryKey: ['catalogo'], queryFn: api.catalogo, staleTime: 300_000 });
  const guardar = useMutation({
    mutationFn: (datos: Borrador) => api.guardarCatalogo(aCatalogo(datos)),
    onSuccess: (guardado) => { cliente.setQueryData(['catalogo'], guardado); alEditar(null); },
  });

  useEffect(() => {
    if (!borrador) return;
    const avisar = (evento: BeforeUnloadEvent) => evento.preventDefault();
    window.addEventListener('beforeunload', avisar);
    return () => window.removeEventListener('beforeunload', avisar);
  }, [borrador]);

  if (!catalogo.data)
    return <main className="trabajo hoja"><h1>Configuración</h1>{catalogo.isError && <p className="error" role="alert">{catalogo.error.message}</p>}</main>;

  const actual = borrador ?? aBorrador(catalogo.data);
  const { categorias, urgencias, respuestas } = actual;
  const sinExplicar = categorias.map((c) => c.codigo.trim()).filter((c) => c && !actual.guia.toLowerCase().includes(c.toLowerCase()));

  function editar(cambio: Partial<Borrador>) {
    guardar.reset();
    alEditar({ ...actual, ...cambio });
  }
  const editarCategoria = (i: number, cambio: Partial<Catalogo['categorias'][number]>) =>
    editar({ categorias: categorias.map((c, j) => (j === i ? { ...c, ...cambio } : c)) });

  const editarRespuesta = (i: number, cambio: Partial<Catalogo['respuestas'][number]>) =>
    editar({ respuestas: respuestas.map((r, j) => (j === i ? { ...r, ...cambio } : r)) });

  function enviar(evento: FormEvent) {
    evento.preventDefault();
    guardar.mutate(actual);
  }

  async function descartar() {
    guardar.reset();
    await cliente.invalidateQueries({ queryKey: ['catalogo'] });
    alEditar(null);
  }

  return (
    <main className="trabajo hoja">
      <form className="configuracion" onSubmit={enviar}>
        <h1>Configuración</h1>

        <Apartado titulo="Categorías y responsables" ayuda="El responsable es el nombre de su buzón, como logistica, o un correo completo.">
          <ul className="renglones">
            {categorias.map((c, i) => (
              <li key={i} className="renglon">
                <input aria-label="Categoría" value={c.codigo} required maxLength={100} onChange={(e) => editarCategoria(i, { codigo: e.target.value })} />
                <span>la atiende</span>
                <input aria-label={`Responsable de ${c.codigo || 'la categoría nueva'}`} value={c.responsable} required maxLength={200} pattern="\S+"
                  title="Sin espacios" onChange={(e) => editarCategoria(i, { responsable: e.target.value })} />
                <label><input type="checkbox" checked={c.exigeRevision} onChange={(e) => editarCategoria(i, { exigeRevision: e.target.checked })} />Siempre la revisa una persona</label>
                <Quitar nombre={c.codigo} visible={categorias.length > 1} alQuitar={() => editar({ categorias: categorias.filter((_, j) => j !== i) })} />
              </li>
            ))}
          </ul>
          <button type="button" className="boton secundario" onClick={() => editar({ categorias: [...categorias, { codigo: '', responsable: '', exigeRevision: false }] })}>Añadir categoría</button>
          <p className="ayuda">Si quitas una categoría, las solicitudes que ya la tienen la conservan. Para asignarlas habrá que elegir otra.</p>
        </Apartado>

        <Apartado titulo="Urgencias" ayuda="De la más a la menos urgente. «alta» se destaca en las listas y en los correos.">
          <ul className="renglones">
            {urgencias.map((u, i) => (
              <li key={i} className="renglon">
                <input aria-label="Urgencia" value={u} required maxLength={100} onChange={(e) => editar({ urgencias: urgencias.map((v, j) => (j === i ? e.target.value : v)) })} />
                <Quitar nombre={u} visible={urgencias.length > 1} alQuitar={() => editar({ urgencias: urgencias.filter((_, j) => j !== i) })} />
              </li>
            ))}
          </ul>
          <button type="button" className="boton secundario" onClick={() => editar({ urgencias: [...urgencias, ''] })}>Añadir urgencia</button>
        </Apartado>

        <Apartado titulo="Expresiones delicadas" ayuda="Una por línea. Si aparecen en el mensaje, decide siempre una persona.">
          <textarea aria-label="Expresiones delicadas" rows={6} value={actual.expresiones} onChange={(e) => editar({ expresiones: e.target.value })} />
        </Apartado>

        <Apartado titulo="Guía para la IA" ayuda="Explica cuándo usar cada categoría y cada urgencia. La IA la lee con cada solicitud.">
          <textarea aria-label="Guía para la IA" rows={16} maxLength={LONGITUD_GUIA} value={actual.guia} onChange={(e) => editar({ guia: e.target.value })} />
          <p className="ayuda">{actual.guia.length.toLocaleString('es')} de {LONGITUD_GUIA.toLocaleString('es')} caracteres</p>
          {sinExplicar.length > 0 && <p className="nota">La guía no menciona {enumerar(sinExplicar)}. La IA solo se guiará por el nombre.</p>}
        </Apartado>

        <Apartado titulo="Respuestas preparadas" ayuda="La IA envía una cuando contesta a todo lo que pide el cliente. Nunca cambia el texto.">
          <ul className="renglones respuestas">
            {respuestas.map((r, i) => (
              <li key={i} className="renglon">
                <input aria-label="Nombre de la respuesta" placeholder="Nombre" value={r.codigo} required maxLength={100} onChange={(e) => editarRespuesta(i, { codigo: e.target.value })} />
                <input aria-label={`Cuándo enviar ${r.codigo || 'la respuesta nueva'}`} placeholder="Cuándo enviarla: pregunta por…" value={r.cuando} required maxLength={300} onChange={(e) => editarRespuesta(i, { cuando: e.target.value })} />
                <Quitar nombre={r.codigo} visible alQuitar={() => editar({ respuestas: respuestas.filter((_, j) => j !== i) })} />
                <textarea aria-label={`Texto de ${r.codigo || 'la respuesta nueva'}`} placeholder="Texto que recibe el cliente" rows={2} value={r.texto} required maxLength={2_000} onChange={(e) => editarRespuesta(i, { texto: e.target.value })} />
              </li>
            ))}
          </ul>
          <button type="button" className="boton secundario" onClick={() => editar({ respuestas: [...respuestas, { codigo: '', cuando: '', texto: '' }] })}>Añadir respuesta</button>
          <p className="ayuda">Las preguntas sobre pedidos y productos no van aquí: se contestan con los datos de la empresa. Sin respuesta, el cliente recibe el aviso de que le contestará una persona.</p>
        </Apartado>

        {(borrador || guardar.isSuccess) && (
          <div className="guardar">
            {guardar.isError && <p className="error" role="alert">{guardar.error.message}{guardar.error.message.startsWith('Otra persona') && ' Descarta los tuyos para ver los suyos.'}</p>}
            {borrador ? (
              <>
                <button className="boton" disabled={guardar.isPending}>{guardar.isPending ? 'Guardando…' : 'Guardar cambios'}</button>
                <button type="button" className="boton secundario" disabled={guardar.isPending} onClick={descartar}>Descartar</button>
              </>
            ) : <p role="status">Cambios guardados. Se aplican a las solicitudes que se clasifiquen desde ahora.</p>}
          </div>
        )}
      </form>
    </main>
  );
}

function Apartado({ titulo, ayuda, children }: { titulo: string; ayuda: string; children: ReactNode }) {
  return (
    <section className="apartado">
      <div><h2>{titulo}</h2><p className="ayuda">{ayuda}</p></div>
      <div className="apartado-campos">{children}</div>
    </section>
  );
}

function Quitar({ nombre, visible, alQuitar }: { nombre: string; visible: boolean; alQuitar: () => void }) {
  return visible ? <button type="button" className="quitar" aria-label={`Quitar ${nombre}`} onClick={alQuitar}>Quitar</button> : null;
}
