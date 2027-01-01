import { useState } from 'react';

interface Pieza { nombre: string; que: string; tecnologia: string; carpeta: string; porque: string; cambio: string }

const piezas = {
  pantallas: {
    nombre: 'Pantallas', que: 'Lo que ve la persona: solicitudes, resumen y configuración.',
    tecnologia: 'React y TypeScript', carpeta: 'frontend',
    porque: 'Solo habla con la API. No contiene reglas de negocio.', cambio: 'Se puede sustituir por otra web o una aplicación móvil.',
  },
  automatizacion: {
    nombre: 'Automatización', que: 'Recibe el formulario, marca el ritmo y envía los correos, también los del cliente.',
    tecnologia: 'n8n en Docker', carpeta: 'automatizacion',
    porque: 'Conecta programas sin escribir código. No decide nada.', cambio: 'Un canal nuevo se añade en el flujo, sin tocar la API.',
  },
  api: {
    nombre: 'API', que: 'La única puerta de entrada. Comprueba quién llama y conecta las piezas.',
    tecnologia: 'ASP.NET Core', carpeta: 'backend/src/GestorSolicitudes.Api',
    porque: 'Una sola aplicación por capas es más sencilla de publicar que varios servicios.', cambio: 'Otros programas pueden usarla con una clave.',
  },
  nucleo: {
    nombre: 'Núcleo', que: 'Las reglas: qué se acepta, qué se contesta solo, qué revisa una persona y por qué estados pasa una solicitud.',
    tecnologia: 'C#, sin librerías externas', carpeta: 'backend/src/GestorSolicitudes.Nucleo',
    porque: 'No conoce la base de datos, la IA ni n8n. Una prueba automática lo vigila.', cambio: 'Se reutiliza en otro negocio cambiando la configuración.',
  },
  infraestructura: {
    nombre: 'Infraestructura', que: 'Cumple lo que pide el núcleo: guardar datos, consultar a la IA y buscar pedidos y existencias.',
    tecnologia: 'Entity Framework Core', carpeta: 'backend/src/GestorSolicitudes.Infraestructura',
    porque: 'Reúne en un sitio todo lo que depende de otro programa.', cambio: 'Otro proveedor de IA es una clase nueva. El programa de ventas real, también.',
  },
  datos: {
    nombre: 'SQL Server', que: 'Guarda las solicitudes, su historial, los usuarios y la configuración.',
    tecnologia: 'SQL Server Express', carpeta: 'backend/src/GestorSolicitudes.Infraestructura/Migraciones',
    porque: 'Es gratuito y calcula los informes sin cargar las solicitudes en memoria.', cambio: 'Cambiar de base solo afecta a Infraestructura.',
  },
  ia: {
    nombre: 'Ollama', que: 'Lee el mensaje y propone una categoría y una urgencia. Después elige entre respuestas preparadas.',
    tecnologia: 'Gemma 4, en este equipo', carpeta: 'backend/src/GestorSolicitudes.Infraestructura/ClasificadorOllama.cs',
    porque: 'No cuesta dinero y los mensajes no salen del equipo.', cambio: 'El modelo se cambia con un ajuste.',
  },
} satisfies Record<string, Pieza>;

type Clave = keyof typeof piezas;

export function Estructura() {
  const [elegida, setElegida] = useState<Clave>('nucleo');
  const p: Pieza = piezas[elegida];
  const pieza = (clave: Clave) => (
    <button className="pieza" data-pieza={clave} aria-pressed={clave === elegida} onClick={() => setElegida(clave)}>{piezas[clave].nombre}</button>
  );
  return (
    <section className="estructura" id="estructura">
      <div className="estructura-intro">
        <h2>El núcleo no depende de nadie</h2>
        <p>Cada flecha va de quien usa a quien es usado. Del núcleo no sale ninguna: por eso se puede cambiar lo demás sin tocar las reglas. Pulsa una pieza para conocerla.</p>
      </div>
      <div className="plano">
        <div className="par">{pieza('pantallas')}{pieza('automatizacion')}</div>
        <div className="par" aria-hidden="true"><i className="flecha" /><i className="flecha" /></div>
        <div className="backend">
          <p>Backend en .NET</p>
          {pieza('api')}
          <i className="flecha" aria-hidden="true" />
          {pieza('nucleo')}
          <i className="flecha arriba" aria-hidden="true" />
          {pieza('infraestructura')}
        </div>
        <div className="par" aria-hidden="true"><i className="flecha" /><i className="flecha" /></div>
        <div className="par">{pieza('datos')}{pieza('ia')}</div>
      </div>
      <div className="ficha" aria-live="polite">
        <h3>{p.nombre}</h3>
        <p className="ficha-que">{p.que}</p>
        <dl>
          <dt>Hecho con</dt><dd>{p.tecnologia}</dd>
          <dt>Por qué así</dt><dd>{p.porque}</dd>
          <dt>Si hay que cambiarlo</dt><dd>{p.cambio}</dd>
          <dt>Dónde está</dt><dd className="ruta">{p.carpeta.split('/').map((parte, i) => <span key={i}>{i > 0 && '/'}<wbr />{parte}</span>)}</dd>
        </dl>
      </div>
    </section>
  );
}
