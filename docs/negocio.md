# El negocio de ejemplo

> Distribuidora Demo es una empresa ficticia. No hay cliente real, y los datos y mensajes son inventados.

Vende suministros a otras empresas: hostelería, limpieza, oficina y material de obra. Sus clientes escriben por formulario o por correo.

| Departamento | Responsable en el sistema | Atiende |
|---|---|---|
| Logística | `logistica` | Retrasos |
| Posventa | `posventa` | Devoluciones y productos dañados |
| Administración | `administracion` | Facturas y pagos |
| Ventas | `ventas` | Disponibilidad y cantidades |
| Atención al cliente | `atencion` | Todo lo demás |

## Situación de partida

- Una persona lee cada mensaje y lo reenvía a mano.
- Lo urgente espera en la misma bandeja que lo demás.
- Nadie sabe cuántas solicitudes hay pendientes.

## Qué debe cambiar

- Cada solicitud queda guardada y tiene responsable, o espera una revisión humana.
- Los mensajes delicados los decide siempre una persona.
- Quien pregunta algo que la empresa ya sabe recibe la respuesta al momento. Los demás saben que les contestarán en 24 horas.
- Cada lunes hay un informe con cifras calculadas, no estimadas.

## Qué se contesta solo

| Pregunta | De dónde sale la respuesta |
|---|---|
| Ofertas, horario, envíos, devoluciones y pago | Textos preparados, que se cambian en Configuración |
| Dónde está un pedido | El pedido, si es de quien pregunta y va a tiempo |
| Precio o existencias de un producto | El producto |

Todo lo demás lo contesta una persona. Si su respuesta sirve para otros clientes, puede enseñársela a la IA en ese momento o después. Los productos y pedidos de ejemplo están en `DatosDeEjemplo`, dentro de `appsettings.Development.json`, y solo se cargan en desarrollo.

Los departamentos, categorías, respuestas preparadas y expresiones delicadas son configuración: están en `CatalogoInicial`, dentro de `backend/src/GestorSolicitudes.Api/appsettings.json`.
