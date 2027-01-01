# Arquitectura y crecimiento

```mermaid
flowchart LR
  C[Formulario o correo] --> N[n8n]
  N -->|1. registrar| A[API ASP.NET Core]
  N -->|2. procesar| A
  A --> B[(SQL Server)]
  A --> O[Ollama]
  N -->|3. avisar| R[Responsable]
  N -->|4. contestar| E[Cliente]
  A -.->|duda o fallo| H[Revisión humana]
```

n8n conecta canales, avisos y horarios. La API contiene las reglas y es la única que accede a la base de datos y al modelo.

## Núcleo reutilizable

El proyecto es una base para construir otros sistemas que reciben, clasifican y asignan trabajo. La atención al cliente de Distribuidora Demo es solo su primer uso.

| Proyecto | Contiene | Puede depender de |
|---|---|---|
| `Nucleo` | Solicitudes, estados, reglas, revisión humana e historial | Nada externo |
| `Infraestructura` | SQL Server y Ollama | `Nucleo` |
| `Api` | Entradas HTTP, seguridad y configuración | `Nucleo`, `Infraestructura` |
| `Pruebas` | Pruebas unitarias, de integración y de dependencias | Todos |

`Nucleo` no menciona SQL Server, Ollama, n8n ni el negocio. Una prueba automática lo comprueba.

| Para cambiar | Se toca | No se toca |
|---|---|---|
| Categorías, responsables o instrucciones de la IA | Datos de configuración | Código |
| El modelo de IA | Una clase que implementa `IClasificador` | `Nucleo` |
| La base de datos | `Infraestructura` | `Nucleo` |
| Un canal de entrada o de aviso | El flujo de n8n | La API |
| De dónde salen los pedidos y las existencias | Una clase que implementa `IFuenteDeRespuestas` | `Nucleo` |

Solo se crea una interfaz donde hay un cambio previsible. Lo demás se generaliza cuando aparezca un segundo caso real.

## Estados de una solicitud

`Recibida` → `Clasificada` o `EnRevision` → `Asignada` → `Cerrada`

## Respuestas al cliente

Después de clasificar, una segunda consulta al modelo elige una respuesta de una lista cerrada o ninguna. Después, C# busca el dato y compone el correo.

| Parte | Quién la pone |
|---|---|
| Qué se pregunta | La IA, eligiendo un código de la lista |
| El texto | Una persona, en Configuración, o una plantilla del código |
| Precio, existencias, estado y fecha | La base de datos |
| Si se envía | Las reglas del núcleo |

La solicitud se cierra sola si hay respuesta. En cualquier otro caso el cliente recibe el aviso de espera y la atiende una persona: sin respuesta elegida, sin dato, con la IA apagada, en revisión o con la urgencia más alta. Si el contacto no es un correo, no se escribe a nadie.

**Aprende de las personas en dos niveles.** El modelo no se reentrena: cambia lo que recibe con cada mensaje.

| Nivel | Cómo funciona | Quién lo ve |
|---|---|---|
| Sugerencia | La IA busca un caso parecido entre las 20 últimas respuestas de personas | Solo el empleado, que la revisa |
| Respuesta guardada | Al contestar, o después desde la solicitud cerrada, el empleado se la enseña a la IA y ajusta el texto | El cliente, sin esperar |

Nada que haya escrito una persona para un cliente llega a otro sin que alguien lo apruebe. La respuesta al cliente y la que se guarda van en la misma transacción.

**El estado de un pedido solo se cuenta a su dueño.** El número del mensaje debe coincidir con un pedido del correo que escribe, y la respuesta va a ese correo. Quien pregunte por un pedido ajeno recibe el aviso de espera, sin saber si el pedido existe. Los pedidos con retraso, los entregados y los mensajes con varios números pasan a una persona.

Los productos y los pedidos son tablas de ejemplo. En una empresa real se sustituyen por su programa de ventas.

## Decisiones

| Decisión | Motivo | Alternativa descartada |
|---|---|---|
| Reglas en C#, no en n8n | Se pueden probar y versionar | Código JavaScript dentro del flujo |
| Una sola API, separada por capas | Sencilla de desplegar y de dividir después | Microservicios: coste alto sin necesidad actual |
| SQL Server Express, en una base propia | Conocido por el equipo y ya disponible | PostgreSQL |
| Modelo local detrás de una interfaz `IClasificador` | Sin coste, los datos no salen y se puede sustituir | Depender de un proveedor concreto |
| Categorías en tablas | Se añaden sin publicar una versión nueva | Lista fija en el código |
| La API sabe qué avisos faltan; n8n solo los envía | Si n8n o el correo caen, los avisos esperan en la base | Avisar justo después de clasificar: un fallo perdería el aviso |
| n8n pregunta cada minuto | No hay que abrir la API a llamadas ni montar una cola | Cola de mensajes: se añadirá si el volumen lo pide |
| La IA elige una respuesta, no la redacta | No puede inventar un precio ni una promesa | Que escriba la respuesta: suena mejor, pero habría que revisarlas todas |
| El correo se guarda con la decisión y n8n lo envía después | Si el correo falla, la respuesta espera en la base | Enviarlo al decidir: un fallo lo perdería |
| Guardar primero, clasificar después | Un fallo de la IA no pierde solicitudes | Clasificar antes de guardar |

## Seguridad

- n8n se identifica ante la API con una clave, guardada fuera del repositorio.
- Las personas entran con usuario y contraseña. De la contraseña solo se guarda un resumen, y hay un límite de 10 intentos por minuto.
- La sesión va en una cookie que el código de la página no puede leer y que el navegador no envía desde otras webs.
- Los cambios se guardan a nombre de quien inició la sesión, no del nombre que envíe la petición.
- El formulario no comprueba que el correo sea de quien escribe. Por eso las respuestas solo van a esa dirección. Antes de publicarlo hay que limitar los envíos, para que nadie lo use para mandar correos a terceros.
- Los registros técnicos no incluyen el mensaje ni los datos de contacto.
- Con datos reales habría que definir cuánto tiempo se conservan y quién accede.

## Preparado desde la versión 1

- Índices para los listados por estado y fecha.
- Paginación por cursor, que no se vuelve lenta en las últimas páginas.
- Informes calculados en SQL, sin cargar las solicitudes en memoria.
- Operaciones repetibles sin duplicar datos.

## Qué cambiar al crecer

| Señal | Cambio |
|---|---|
| Se acumulan solicitudes sin clasificar | Procesarlas desde una cola con varios procesos en paralelo |
| El modelo local no da abasto | Servidor con GPU u otro proveedor mediante `IClasificador` |
| Hay más de 100 productos, o decenas de respuestas guardadas | Buscar antes las parecidas al mensaje, porque ahora van todas en las instrucciones del modelo |
| Las sugerencias necesitan más que las 20 últimas respuestas | Búsqueda por significado, con vectores |
| La base se acerca al límite de Express | Otra edición de SQL Server y archivo de solicitudes antiguas |
| Los informes frenan el trabajo diario | Tablas de resumen o una réplica de lectura |
| Varias empresas usan el sistema | Separar los datos por empresa, antes de cargar la segunda |

No se construyen ahora: cada cambio se hace cuando aparece su señal.
