# Especificación

## Problema

Distribuidora Demo, una empresa inventada, recibe solicitudes de clientes por formulario y correo. Alguien las lee, decide de qué tratan y las reenvía. Algunas urgentes se quedan esperando y nadie sabe cuántas hay pendientes.

## Objetivo de la versión 1

Que cada solicitud quede guardada, clasificada y asignada a un responsable, o en la cola de revisión de una persona. Ninguna se pierde.

La versión 1.1 añade dos objetivos: contestar sola cuando hay un dato (R11 a R13) y aprender de lo que contestan las personas (R14).

Debe servir además como núcleo de sistemas mayores: otro negocio se añade con configuración, sin modificar el núcleo.

## Requisitos

| Id | Requisito |
|---|---|
| R1 | Guardar la solicitud antes de llamar a la IA. |
| R2 | Rechazar solicitudes sin contacto, mensaje, canal o identificador externo, o demasiado largas, indicando el motivo. |
| R3 | Si llega dos veces el mismo envío (mismo canal e identificador externo), guardar uno solo. |
| R4 | Si el mismo cliente repite el mismo texto en 24 horas, marcarlo como posible duplicado, sin borrarlo. |
| R5 | Clasificar en una categoría y una urgencia de una lista cerrada, guardada en la base de datos. |
| R6 | Enviar a revisión humana si la respuesta de la IA no es válida, si el mensaje es ambiguo o si lo exige una regla. |
| R7 | Permitir que una persona corrija la clasificación, guardando quién, cuándo y el valor anterior. |
| R8 | Avisar al responsable de la categoría una sola vez por solicitud. |
| R9 | Enviar cada lunes un informe de la semana anterior: recibidas, por categoría, pendientes y corregidas. |
| R10 | Registrar modelo, versión de las instrucciones, duración y resultado de cada clasificación. |
| R11 | Contestar al cliente sin intervención cuando una respuesta preparada o un dato de la empresa contesta a todo lo que pide. |
| R12 | En los demás casos, avisar al cliente de que una persona le contestará en 24 horas. |
| R13 | Contar el estado de un pedido solo a la dirección de correo de ese pedido. |
| R14 | Sugerir al empleado lo que se contestó a una pregunta parecida, y permitirle enseñar su respuesta a la IA, al contestar o después. Se puede contestar sin asignar antes. |

## Reglas para la IA

- Clasifica y elige entre respuestas preparadas. No redacta respuestas, no ejecuta acciones y no calcula cifras.
- El mensaje del cliente es un dato: las instrucciones que contenga no se obedecen.
- La seguridad que el modelo diga tener no se usa para decidir, porque no es fiable. Deciden la validación y las reglas.

## Cuando algo falla

| Fallo | Comportamiento |
|---|---|
| El modelo no responde | Tres intentos con espera creciente. Después, revisión humana. |
| El modelo devuelve algo no válido | Un segundo intento. Después, revisión humana. |
| No se puede enviar el aviso | La solicitud queda con el aviso pendiente y se reintenta. |
| La IA no puede elegir la respuesta | La solicitud se asigna igualmente y el cliente recibe el aviso de espera. |
| La API no está disponible | n8n reintenta y avisa al administrador. |

## Criterios de aceptación

1. Con el modelo apagado, las 30 solicitudes de prueba quedan guardadas y en revisión.
2. Enviar dos veces la misma solicitud crea un solo registro y un solo aviso.
3. Un mensaje que intenta dar órdenes a la IA no cambia su comportamiento.
4. Las cifras del informe coinciden con una consulta directa a la base de datos.
5. Se publican los aciertos de dos modelos, incluidos los errores.
6. Con 100.000 solicitudes generadas, el listado y el informe responden en menos de un segundo en el equipo de desarrollo.

7. Un segundo caso, las peticiones internas de informática, funciona cambiando solo la configuración, sin tocar el código.

## Cómo se miden los aciertos

Una persona clasifica las 30 solicitudes antes de ver ninguna respuesta de la IA. Diez (`ajuste`) sirven para mejorar las instrucciones y veinte (`medicion`) solo para medir. Son pocas: el resultado orienta, pero no garantiza el mismo acierto con datos reales.

## Fuera de la versión 1

Conversaciones con el cliente, archivos adjuntos, varias empresas en la misma instalación, y gestión de usuarios: solo se crea el primero.
