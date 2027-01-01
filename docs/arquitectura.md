# Arquitectura y crecimiento

```mermaid
flowchart LR
  C[Formulario o correo] --> N[n8n]
  N -->|1. registrar| A[API ASP.NET Core]
  N -->|2. procesar| A
  A --> B[(SQL Server)]
  A --> O[Ollama]
  N -->|3. avisar| R[Responsable]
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

Solo se crea una interfaz donde hay un cambio previsible. Lo demás se generaliza cuando aparezca un segundo caso real.

## Estados de una solicitud

`Recibida` → `Clasificada` o `EnRevision` → `Asignada` → `Cerrada`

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
| Guardar primero, clasificar después | Un fallo de la IA no pierde solicitudes | Clasificar antes de guardar |

## Seguridad

- n8n se identifica ante la API con una clave, guardada fuera del repositorio.
- Las personas entran con usuario y contraseña. De la contraseña solo se guarda un resumen, y hay un límite de 10 intentos por minuto.
- La sesión va en una cookie que el código de la página no puede leer y que el navegador no envía desde otras webs.
- Los cambios se guardan a nombre de quien inició la sesión, no del nombre que envíe la petición.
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
| La base se acerca al límite de Express | Otra edición de SQL Server y archivo de solicitudes antiguas |
| Los informes frenan el trabajo diario | Tablas de resumen o una réplica de lectura |
| Varias empresas usan el sistema | Separar los datos por empresa, antes de cargar la segunda |

No se construyen ahora: cada cambio se hace cuando aparece su señal.
