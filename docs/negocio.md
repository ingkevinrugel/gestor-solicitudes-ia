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
- Cada lunes hay un informe con cifras calculadas, no estimadas.

Los departamentos, categorías y expresiones delicadas son configuración: están en `CatalogoInicial`, dentro de `backend/src/GestorSolicitudes.Api/appsettings.json`.
