# Automatización con n8n

n8n recibe las solicitudes, marca el ritmo y envía los correos. No decide nada: las reglas están en la API, donde se pueden probar.

## Ponerlo en marcha

Con Docker Desktop abierto, SQL Server en marcha y la API configurada como explica el [README](../README.es.md#ejecutar-la-aplicación):

```powershell
powershell -ExecutionPolicy Bypass -File automatizacion\preparar.ps1
```

Tarda alrededor de un minuto, más la descarga de la primera vez. Crea la clave de cifrado, guarda las credenciales en n8n, instala los flujos y los activa. Se puede repetir: los flujos de la carpeta sustituyen a los instalados.

| Dirección | Qué es |
|---|---|
| <http://localhost:5678/form/solicitud> | Formulario del cliente |
| <http://localhost:8025> | Buzón de prueba. Recoge todos los correos y no envía ninguno fuera |
| <http://localhost:5678> | n8n. En desarrollo, `admin@distribuidora.test` y `admin` |

Después basta con abrir Docker Desktop y arrancar la API. Para pararlo: `docker compose -f automatizacion/docker-compose.yml stop`.

## Los flujos

| Flujo | Cuándo | Qué hace |
|---|---|---|
| 1. Entrada | Al enviar el formulario | Guarda la solicitud y solo entonces confirma al cliente |
| 2. Clasificación | Cada minuto | Pide a la API que procese hasta cinco solicitudes nuevas, de una en una. La API contesta, asigna o pasa a revisión |
| 3. Avisos | Cada minuto, en el segundo 30 | Escribe al responsable, o a revisión si hace falta una persona |
| 4. Informe semanal | Lunes a las 8:00 | Envía las cifras de la semana anterior |
| 5. Errores | Cuando falla otro flujo | Avisa al administrador, una vez por hora y fallo |
| 6. Respuestas | Cada minuto, en el segundo 45 | Envía al cliente la respuesta o el aviso de espera que la API tiene preparado |

## Qué pasa si algo falla

Cada caso se ha probado provocando el fallo.

| Fallo | Resultado |
|---|---|
| La API está apagada | El cliente ve que su solicitud no se ha guardado. El administrador recibe un aviso |
| El correo está caído | Los avisos y las respuestas quedan pendientes y salen cuando vuelve |
| Falla un solo destinatario | Los demás reciben su correo. El que falló se reintenta cada minuto |
| n8n se reinicia a mitad | La solicitud sigue guardada y se procesa en la siguiente vuelta |
| Dos ejecuciones coinciden en la misma solicitud | La IA se llama una sola vez |

## Límites conocidos

- **Un correo puede repetirse** si el correo sale y la API cae justo antes de marcarlo. Se prefiere repetirlo a perderlo.
- Si el equipo está apagado el lunes a las 8:00, el informe de esa semana no se envía solo. Se puede lanzar desde n8n.
- Si el correo está caído, el aviso de ese error tampoco llega. El fallo queda en el historial de n8n.
- Todavía no se reciben solicitudes por correo.

## Seguridad

- n8n y el buzón solo se abren desde el propio equipo.
- La clave de la API se guarda cifrada en n8n, y n8n solo la puede enviar a la API.
- La clave de cifrado está en `automatizacion/.env`, fuera de Git. Si se pierde, basta con borrar el volumen y repetir la instalación.
- El historial de n8n contiene mensajes de clientes: se borra a los 7 días.
- Antes de abrir n8n a otros equipos hay que cambiar el usuario de desarrollo y usar HTTPS.

## Adaptarlo

Las direcciones de la API, de la aplicación y de los correos están en el paso **Ajustes** de cada flujo. Para enviar correos reales, cambia la credencial **Correo**.

Si editas un flujo en n8n, descárgalo y sustituye el archivo de `automatizacion/flujos`; si no, la próxima instalación deshará el cambio.
