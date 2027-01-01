import { useQuery } from '@tanstack/react-query';
import { Link } from 'react-router';
import { Estructura } from '../componentes/Estructura';
import { Recorrido } from '../componentes/Recorrido';
import '../portada.css';

interface Modulo { nombre: string; utilidad: string; flexibilidad: string }
interface Programa extends Modulo { comprobar: string; abrir?: string; encender: string }

const FORMULARIO = 'http://localhost:5678/form/solicitud';

const pantallas: (Modulo & { ruta: string })[] = [
  {
    nombre: 'Solicitudes', ruta: '/revisar',
    utilidad: 'Reúne todo lo que piden los clientes. Aquí decides lo que la IA no tiene claro y respondes lo que no pudo contestar sola, con sugerencias de casos parecidos.',
    flexibilidad: 'Una persona puede corregir cualquier decisión de la IA mientras la solicitud siga abierta. Queda anotado quién lo hizo.',
  },
  {
    nombre: 'Resumen semanal', ruta: '/resumen',
    utilidad: 'Muestra cuántas solicitudes llegan, de qué tratan y cuántas se contestan solas.',
    flexibilidad: 'Las categorías nuevas aparecen solas, y se puede consultar cualquier semana anterior.',
  },
  {
    nombre: 'Configuración', ruta: '/configuracion',
    utilidad: 'Define las categorías, quién atiende cada una y las respuestas que puede enviar la IA.',
    flexibilidad: 'Sirve para otro negocio sin programar, y crece con las respuestas que guarda el equipo. Los cambios se aplican a las siguientes solicitudes.',
  },
];

/** Direcciones de este equipo: la versión final no las incluye. */
const programas: Programa[] = import.meta.env.DEV ? [
  {
    nombre: 'Formulario del cliente',
    utilidad: 'Es la puerta de entrada. Envía una solicitud como si fueras un cliente.',
    flexibilidad: 'Una web u otro programa pueden enviar solicitudes a la misma API, sin cambiar las reglas.',
    comprobar: 'http://localhost:5678/healthz', abrir: FORMULARIO, encender: 'Abre Docker Desktop.',
  },
  {
    nombre: 'Correos de prueba',
    utilidad: 'Guarda las respuestas a los clientes y los avisos a los departamentos. Ninguno sale a una dirección real.',
    flexibilidad: 'Para enviar correos de verdad se cambia la cuenta de correo en n8n, sin tocar el código.',
    comprobar: 'http://localhost:8025/livez', abrir: 'http://localhost:8025', encender: 'Abre Docker Desktop.',
  },
  {
    nombre: 'Automatización (n8n)',
    utilidad: 'Hace el trabajo repetitivo: recibe, pide la clasificación, responde al cliente, avisa y envía el informe de los lunes.',
    flexibilidad: 'Los horarios, los destinatarios y los pasos nuevos se cambian en un dibujo, sin tocar la API.',
    comprobar: 'http://localhost:5678/healthz', abrir: 'http://localhost:5678', encender: 'Abre Docker Desktop.',
  },
  {
    nombre: 'API (Swagger)',
    utilidad: 'Contiene las reglas y guarda los datos. Desde aquí se prueba cada operación por separado.',
    flexibilidad: 'Cualquier programa autorizado puede usarla con una clave.',
    comprobar: 'http://localhost:5100/salud', abrir: 'http://localhost:5100/swagger', encender: 'Arranca el backend.',
  },
  {
    nombre: 'Inteligencia artificial (Ollama)',
    utilidad: 'Lee cada mensaje y propone categoría y urgencia. Después elige una respuesta preparada, si alguna sirve. Funciona en este equipo, sin pagar. No tiene pantalla propia.',
    flexibilidad: 'El modelo se cambia con un ajuste. Para usar otro proveedor se añade una clase y las reglas siguen igual.',
    comprobar: 'http://localhost:11434', encender: 'Abre Ollama. Mientras tanto, las solicitudes pasan a Por revisar.',
  },
] : [];

/** Pública: explica el sistema y enlaza con cada parte, pero no pide ningún dato a la API. */
export function Portada() {
  return (
    <div className="portada">
      <header className="portada-barra">
        <p className="marca"><img src="/icono.svg" alt="" width="32" height="32" />Gestor de solicitudes</p>
        <nav aria-label="Secciones">
          <a href="#modulos">Módulos</a>
          <a href="#estructura">Estructura</a>
          <Link className="boton claro" to="/revisar">Entrar</Link>
        </nav>
      </header>
      <main>
        <section className="apertura">
          <h1>Cada mensaje llega a quien puede resolverlo</h1>
          <div className="apertura-texto">
            <p>La IA lee lo que pide el cliente. Si la empresa tiene el dato, le contesta al momento. Si no lo tiene o hay dudas, decide una persona.</p>
            <div className="acciones">
              {import.meta.env.DEV && <a className="boton amarillo" href={FORMULARIO} target="_blank" rel="noopener">Enviar una solicitud</a>}
              <Link className="boton claro" to="/revisar">Abrir solicitudes</Link>
            </div>
          </div>
          <Recorrido />
        </section>

        <section className="modulos" id="modulos">
          <h2>Qué hace cada módulo</h2>
          <ul className="pantallas">
            {pantallas.map((p) => (
              <li key={p.nombre}>
                <h3><Link to={p.ruta}>{p.nombre}</Link></h3>
                <Explicacion modulo={p} />
                <span className="boton" aria-hidden="true">Abrir</span>
              </li>
            ))}
          </ul>
          {programas.length > 0 && (
            <>
              <h3 className="programas-titulo">Programas que los acompañan</h3>
              <p className="ayuda">Se abren en otra pestaña. Solo se muestran durante el desarrollo.</p>
              <ul className="programas">{programas.map((p) => <FilaDePrograma key={p.nombre} programa={p} />)}</ul>
            </>
          )}
        </section>

        <Estructura />
      </main>
      <footer className="portada-pie">
        <p>Proyecto de Kevin Rugel. Código abierto, con licencia MIT.</p>
        <a href="https://github.com/ingkevinrugel/gestor-solicitudes-ia" target="_blank" rel="noopener">Ver el código en GitHub</a>
      </footer>
    </div>
  );
}

function Explicacion({ modulo: m }: { modulo: Modulo }) {
  return (
    <div className="explicacion">
      <p>{m.utilidad}</p>
      <p className="ayuda"><strong>Se adapta:</strong> {m.flexibilidad}</p>
    </div>
  );
}

function FilaDePrograma({ programa: p }: { programa: Programa }) {
  const estado = useQuery({
    queryKey: ['encendido', p.comprobar],
    // Sin CORS no se puede leer la respuesta, pero sí saber si alguien contesta.
    queryFn: () => fetch(p.comprobar, { mode: 'no-cors', signal: AbortSignal.timeout(4_000) }).then(() => true, () => false),
    refetchInterval: 10_000, staleTime: 0, networkMode: 'always',
  });
  return (
    <li>
      <h4>{p.nombre}</h4>
      <p className="encendido" data-encendido={estado.data}>
        {estado.data === undefined ? 'Comprobando…' : estado.data ? 'Encendido' : <><strong>Apagado.</strong> {p.encender}</>}
      </p>
      <Explicacion modulo={p} />
      {p.abrir && <a className="boton" href={p.abrir} target="_blank" rel="noopener" aria-label={`Abrir ${p.nombre}`}>Abrir</a>}
    </li>
  );
}
