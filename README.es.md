<div align="center">

# Gestor de Solicitudes IA

[English](README.md) · **Español**

### Clasifica las solicitudes de clientes, las contesta sola y aprende de las personas

**Un núcleo reutilizable en .NET que clasifica cada solicitud, contesta al cliente cuando la empresa tiene el dato y la pasa a una persona cuando no lo tiene o hay dudas.**

![.NET](https://img.shields.io/badge/.NET-10-512BD4?logo=dotnet&logoColor=white)
[![Pruebas](https://github.com/ingkevinrugel/gestor-solicitudes-ia/actions/workflows/pruebas.yml/badge.svg)](https://github.com/ingkevinrugel/gestor-solicitudes-ia/actions/workflows/pruebas.yml)
[![Licencia](https://img.shields.io/badge/licencia-MIT-05323A)](LICENSE)
[![Versión](https://img.shields.io/badge/versi%C3%B3n-1.1.0-FFC91F)](CHANGELOG.es.md)

[Novedades](#novedades-de-la-versión-11) · [Estado](#estado) · [Cómo funciona](#cómo-funciona) · [Arquitectura](#arquitectura) · [Decisiones](#decisiones) · [Ejecutar la API](#ejecutar-la-api) · [Ejecutar las pruebas](#ejecutar-las-pruebas)

</div>

![Recorrido en vídeo: un cliente pregunta por su pedido y recibe la fecha; cuando falta el dato, una persona contesta con ayuda de una sugerencia, enseña la respuesta a la IA y el siguiente cliente la recibe sin esperar](docs/demo/demo.es.gif)

Grabado con la aplicación en marcha y solicitudes ficticias. [Ver el vídeo con más calidad](docs/demo/demo.es.mp4)

## Sobre el proyecto

Las empresas reciben solicitudes por formulario y correo. Alguien lee cada una, decide de qué trata y la reenvía. Las urgentes esperan y nadie sabe cuántas hay pendientes.

Este proyecto automatiza ese trabajo sin dejar la última palabra a la IA: el modelo **propone** una categoría y una urgencia, y unas reglas escritas en C# **deciden** si se aceptan o si la solicitud pasa a una persona.

Si la pregunta tiene respuesta, el cliente la recibe por correo en un par de minutos. La IA solo **elige** entre respuestas preparadas: nunca las escribe. Los datos, como el estado de un pedido o las existencias, salen de la base de datos. Si no hay respuesta, el cliente recibe el aviso de que una persona le contestará en 24 horas.

**Mejora con lo que contestan las personas.** Cuando llega una pregunta parecida a otra ya contestada, el empleado la encuentra escrita como sugerencia. Si activa «Enseñar a la IA», la IA puede enviarla sola la próxima vez.

El primer caso de uso es la atención al cliente de **Distribuidora Demo**, una [empresa ficticia](docs/negocio.md) que vende suministros a otros negocios. Para añadir otro negocio se cambia la configuración, no el núcleo. Todas las empresas, personas y mensajes son ficticios.

## Novedades de la versión 1.1

- **Contesta sola.** Si la empresa tiene el dato, el cliente recibe la respuesta por correo. Si no, sabe que una persona le contestará en 24 horas.
- **Aprende de las respuestas.** Lo que contesta una persona se sugiere en casos parecidos. Con el interruptor «Enseñar a la IA», la siguiente vez se envía solo.

[Todos los cambios, por versión](CHANGELOG.es.md)

## Pantallas

![Portada: una cinta amarilla muestra el recorrido de un mensaje hasta el departamento que lo atiende](docs/imagenes/portada.png)

La portada es pública. Al elegir un mensaje, la cinta muestra qué pasa con él en cada paso.

![Esquema interactivo: pantallas, automatización, API, núcleo, infraestructura, SQL Server y Ollama](docs/imagenes/estructura.png)

Cada pieza del esquema explica qué hace, por qué está ahí y cómo se cambia.

![Revisión de una solicitud: la persona completa una frase con la categoría y la urgencia](docs/imagenes/revision.png)

Revisar es completar una frase. La IA la trae rellena, la persona la corrige si hace falta y el cambio queda a su nombre.

![Resumen de la semana: una frase con las cifras y dos gráficos](docs/imagenes/resumen.png)

El resumen también es una frase. En amarillo, lo que espera a una persona.

![Solicitud que se contestó sola: el mensaje del cliente, su clasificación y el correo que recibió](docs/imagenes/respuesta.png)

Cada solicitud muestra los correos que ha recibido el cliente y si ya han salido.

![Respuesta de una persona: la sugerencia, el texto y la opción de enseñárselo a la IA](docs/imagenes/aprender.png)

Al contestar, el interruptor «Enseñar a la IA» decide si la IA podrá enviar ese texto a otros clientes. También se puede enseñar después, desde la solicitud cerrada.

![Entrada a la aplicación](docs/imagenes/entrada.png)

![Flujo de n8n que envía los avisos y marca los que han salido](docs/imagenes/automatizacion.png)

n8n envía los avisos. Una solicitud se marca como avisada solo cuando su correo ha salido.

## Estado

| Parte | Tecnología | Estado |
|---|---|---|
| Núcleo: validación, estados, reglas, reintentos e historial de cambios | C# / .NET 10 | ✅ Hecho |
| Pruebas automáticas, también en GitHub con cada cambio | xUnit, Vitest, GitHub Actions | ✅ Hecho |
| Almacenamiento, protegido contra duplicados y ediciones simultáneas | SQL Server, Entity Framework Core 10 | ✅ Hecho |
| API: solicitudes, configuración e informe semanal, protegida con una clave | ASP.NET Core | ✅ Hecho |
| Conexión con un modelo de IA local. Sin modelo configurado, todo pasa a revisión humana | Ollama | ✅ Hecho. [Resultados](docs/resultados-ia.md) |
| Respuesta automática al cliente, o aviso de espera si no hay dato | C#, Ollama, n8n | ✅ Hecho |
| Aprendizaje: sugerencias y respuestas que una persona enseña a la IA | C#, Ollama, React | ✅ Hecho |
| Formulario de entrada, avisos por correo e informe semanal | n8n en Docker | ✅ Hecho. [Cómo funciona](docs/automatizacion.md) |
| Entrada por correo | n8n | Previsto |
| Pantallas de bandeja y revisión, con inicio de sesión | React, TypeScript | ✅ Hecho |
| Pantallas de resumen semanal y configuración | React, TypeScript | ✅ Hecho |

Todo está pensado para funcionar en local y sin servicios de pago.

## Cómo funciona

1. Llega una solicitud, se valida y se guarda **antes** de llamar a la IA.
2. El modelo propone una categoría y una urgencia de una lista cerrada.
3. El núcleo comprueba la propuesta.
4. Si no es válida o hay dudas, la solicitud pasa a revisión humana.
5. Si es válida, la IA elige entre las respuestas preparadas. Cuando una contesta a todo y hay un dato, el cliente la recibe y la solicitud se cierra.
6. Si no, se asigna a su responsable, que contesta desde la aplicación. Mientras, el cliente recibe el aviso de espera.
7. Lo que contesta esa persona se sugiere en las siguientes solicitudes parecidas. Con su permiso, pasa a ser una respuesta preparada.

Una persona revisa la solicitud cuando:

- el modelo no responde después de tres intentos;
- devuelve dos veces una respuesta no válida;
- el mensaje es ambiguo o delicado, según la guía;
- lo exige la categoría o el mensaje contiene una expresión sensible.

La seguridad que el modelo dice tener nunca se usa para decidir, porque no es fiable.

Aunque haya una respuesta, contesta una persona cuando la solicitud es de la urgencia más alta, el pedido va con retraso o el número de pedido no corresponde al correo de quien escribe.

## Resultados de la IA

Dos modelos gratuitos, sin tarjeta gráfica, con 20 solicitudes que no se usaron para preparar las instrucciones:

| | Gemma 4 E4B | Qwen 3.5 4B |
|---|---|---|
| Categoría correcta | 17 de 20 | 16 de 20 |
| Urgencia correcta | 15 de 20 | 13 de 20 |
| Revisiones necesarias detectadas | 5 de 11 | 8 de 11 |
| Enviadas al departamento equivocado sin revisión | 1 | 1 |
| Tiempo medio | 6,1 s | 8,3 s |

Después, Gemma eligió bien la respuesta al cliente en 44 de 48 mensajes. De los cuatro fallos, dos pasaron a una persona y dos recibieron un texto público que no tocaba. Las sugerencias para el empleado fueron correctas en 11 de 12.

Son pocas solicitudes: orientan, pero no garantizan el mismo acierto con datos reales. [Detalle, fallos y límites](docs/resultados-ia.md).

## Arquitectura

Así está montada la versión 1.1. La entrada por correo está prevista:

```mermaid
flowchart LR
  C[Formulario o correo] --> N[n8n]
  N --> A[API ASP.NET Core]
  A --> K[Núcleo]
  A --> B[(SQL Server)]
  A --> O[Ollama]
  N --> R[Responsable]
  K -.->|fallo o duda| H[Revisión humana]
```

El núcleo solo depende de .NET. No conoce la base de datos, el proveedor de IA ni n8n, y una prueba comprueba sus dependencias.

| Para cambiar | Qué se toca |
|---|---|
| Categorías, responsables, respuestas preparadas, expresiones sensibles o la guía para la IA | La configuración |
| El modelo de IA | Una clase que implementa `IClasificador` |
| La base de datos | La capa de infraestructura |
| De dónde salen los pedidos y las existencias | Una clase que implementa `IFuenteDeRespuestas` |
| Un canal de entrada o de aviso | El flujo de n8n |

## Decisiones

| Decisión | Motivo |
|---|---|
| Guardar primero y clasificar después | Un fallo de la IA nunca pierde una solicitud |
| La IA elige la respuesta, no la escribe | No puede inventar un precio, una fecha ni una promesa |
| Aprende de las personas guardando sus respuestas, no reentrenando el modelo | El cambio es inmediato, se ve en Configuración y se puede borrar |
| Una persona aprueba lo que se envía solo | Una respuesta puede llevar datos o condiciones de un único cliente |
| Reglas en C#, no en n8n | Se pueden probar y versionar |
| Filas ordenadas físicamente por un número creciente, no por un Guid | Evita que la tabla se fragmente al crecer |
| La API sabe qué avisos faltan; n8n solo los envía | Si n8n o el correo caen, los avisos esperan en la base de datos |
| Modelo local | Sin coste, y los datos no salen del equipo |
| Una sola API por capas | Fácil de desplegar y posible de dividir después |
| Crecimiento documentado, no construido por adelantado | Cada cambio se hace cuando hay una necesidad real |

## Ejecutar la aplicación

Requiere un SDK capaz de compilar .NET 10 y SQL Server en `localhost\SQLEXPRESS`. En desarrollo, la API crea su base de datos al arrancar.

```bash
dotnet user-secrets set "Seguridad:Clave" "elige-una-clave-larga" -p backend/src/GestorSolicitudes.Api
dotnet run --project backend/src/GestorSolicitudes.Api
```

En desarrollo se entra con el usuario `admin` y la contraseña `admin`. Fuera de desarrollo hay que definir `UsuarioInicial:Cuenta`, `UsuarioInicial:Nombre` y `UsuarioInicial:Clave`, de 12 caracteres o más. El usuario se crea al arrancar, solo si no hay ninguno.

En otra terminal, con Node.js:

```bash
cd frontend
npm install
npm run dev
```

La aplicación queda en <http://localhost:5180>. Se abre en una portada pública que explica para qué sirve cada módulo y cómo está construido. Para ver las solicitudes hay que entrar. En desarrollo también enlaza con el formulario del cliente, el buzón de prueba, n8n y Swagger, e indica cuáles están encendidos. Para probar la API directamente:

Abre <http://localhost:5100/swagger>, pulsa **Authorize** y escribe la clave.

En desarrollo, la API carga doce productos y cuatro pedidos ficticios. Para probar una respuesta automática, pregunta en el formulario por el pedido `4471` con el correo `compras@barpuerto.test`.

Para el formulario, los correos y el informe, abre Docker Desktop y ejecuta `automatizacion\preparar.ps1`. Está explicado en [automatización](docs/automatizacion.md).

Las personas entran con usuario y contraseña; los programas, como n8n, con la clave.

| Operación | Para qué sirve |
|---|---|
| `POST /api/solicitudes` | Guardar una solicitud. Repetir el envío devuelve la que ya existe |
| `GET /api/solicitudes` | Listar por estado, página a página |
| `POST /api/solicitudes/{id}/clasificar` | Pedir la clasificación a la IA |
| `POST /api/solicitudes/{id}/procesar` | Clasificar y, según el caso, contestar, asignar o pasar a revisión. Repetirlo no cambia nada |
| `POST /api/solicitudes/{id}/responder` | Contestar al cliente y cerrar. Con `categoria` y `urgencia`, confirma la clasificación a la vez; con `guardar`, la IA podrá usar ese texto con otros |
| `PUT /api/solicitudes/{id}/clasificacion` | Corregir la clasificación, conservando el valor anterior |
| `POST /api/solicitudes/{id}/asignar` y `/cerrar` | Asignar y cerrar |
| `POST /api/catalogo/respuestas` | Añadir un texto a los que la IA puede enviar sola |
| `GET` y `PUT /api/catalogo` | Ver y cambiar categorías, urgencias, respuestas preparadas, expresiones delicadas y la guía para la IA. Si dos personas editan a la vez, no se pisan |
| `GET /api/avisos` y `POST /api/avisos/{id}/enviado` | Avisos pendientes de enviar, y marcarlos cuando han salido |
| `GET /api/respuestas` y `POST /api/respuestas/{id}/enviada` | Correos a clientes pendientes de enviar, y marcarlos cuando han salido |
| `GET /api/informes/semanal` | Informe semanal |

## Ejecutar las pruebas

Las pruebas de integración necesitan SQL Server; las del núcleo, no.

```bash
git clone https://github.com/ingkevinrugel/gestor-solicitudes-ia.git
cd gestor-solicitudes-ia
dotnet test backend/pruebas/GestorSolicitudes.Pruebas               # núcleo, sin base de datos
dotnet test backend/pruebas/GestorSolicitudes.Pruebas.Integracion   # con SQL Server
npm --prefix frontend install && npm --prefix frontend test        # pantallas
```

Las pruebas de integración crean una base temporal y la borran al terminar. Usan `localhost\SQLEXPRESS`, salvo que la variable de entorno `GESTOR_SQL` contenga otra cadena de conexión.

Las pruebas cubren la validación, los cambios de estado, las correcciones humanas, las respuestas automáticas, que un pedido solo se cuente a su dueño, lo que se aprende de las personas, los reintentos, la cancelación, un segundo negocio, los duplicados simultáneos, dos personas editando la misma solicitud y la API de principio a fin. Una prueba carga 100.000 solicitudes y exige que el listado y el informe semanal respondan en menos de un segundo cada uno.

Para crear la base de desarrollo:

```bash
dotnet ef database update -p backend/src/GestorSolicitudes.Infraestructura -s backend/src/GestorSolicitudes.Infraestructura
```

## Repositorio

| Carpeta | Contenido |
|---|---|
| [`backend/src`](backend/src) | El núcleo, la capa de acceso a datos y la API |
| [`backend/pruebas`](backend/pruebas) | Pruebas automáticas |
| [`backend/herramientas`](backend/herramientas) | Programa que mide los aciertos de la IA |
| [`frontend`](frontend) | Las pantallas |
| [`automatizacion`](automatizacion) | Los flujos de n8n y su instalación con Docker |
| [`datos`](datos) | Solicitudes ficticias para medir la clasificación y la elección de respuestas |
| [`docs`](docs) | [Negocio de ejemplo](docs/negocio.md), [especificación](docs/especificacion.md), [arquitectura](docs/arquitectura.md), [guía de clasificación](docs/guia-clasificacion.md), [resultados de la IA](docs/resultados-ia.md), [automatización](docs/automatizacion.md), [herramientas y motivos](docs/herramientas.md) y [preparar un equipo nuevo](docs/equipo-nuevo.md) |

## Licencia

[MIT](LICENSE): puedes usar y modificar el código si conservas el aviso de autoría. n8n y las demás herramientas tienen su propia licencia.

## Autor

**Kevin Rugel** · [GitHub](https://github.com/ingkevinrugel)
