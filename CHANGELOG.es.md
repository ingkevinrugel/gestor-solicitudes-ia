# Versiones

[English](CHANGELOG.md) · **Español**

## 1.1.0 (1 de enero de 2027)

**Contesta sola**

- Cuando la empresa tiene el dato, el cliente recibe la respuesta por correo sin esperar a nadie: el estado de su pedido, las existencias o una respuesta preparada.
- Si no hay dato o hay dudas, el cliente recibe el aviso de que una persona le contestará en 24 horas.
- La IA solo elige la respuesta. No la escribe, y los datos salen de la base de datos.

**Aprende de las personas**

- Si llega una pregunta parecida a otra ya contestada, el empleado ve aquella respuesta como sugerencia.
- Con el interruptor «Enseñar a la IA», esa respuesta se envía sola a los siguientes clientes que pregunten lo mismo. También se puede enseñar desde una solicitud cerrada.
- El modelo no se reentrena: cambian las respuestas entre las que puede elegir. Nada se reutiliza con otro cliente sin que una persona lo apruebe.

**Más cómoda de usar**

- Se contesta desde «Por revisar», sin asignar antes.
- «Clasificar con IA» también contesta al cliente, o le avisa de la espera.
- Hay un botón «Menú principal» en todas las pantallas de gestión.

Los aciertos medidos, los fallos y los límites están en [resultados de la IA](docs/resultados-ia.md).

## 1.0.0 (1 de enero de 2027)

- Entrada por formulario. Cada solicitud se guarda antes de leerla.
- Clasificación con una IA local y gratuita, con reglas en C# que deciden si se acepta o la revisa una persona.
- Pantallas de bandeja, revisión, resumen semanal y configuración, con inicio de sesión.
- Avisos por correo e informe semanal con n8n.
- Portada con los módulos y el esquema de la aplicación.
- Pruebas automáticas en GitHub con cada cambio.
