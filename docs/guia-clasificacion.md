# Guía de clasificación

Rellena en `datos/solicitudes-prueba.csv` las columnas `categoria`, `urgencia`, `revision` y `motivo`.

| Categoría | Cuándo |
|---|---|
| `retraso` | Un pedido hecho no ha llegado o no llegará a tiempo |
| `devolucion` | Producto equivocado, dañado o que se quiere devolver |
| `factura` | Facturas, cobros, pagos o datos fiscales |
| `stock` | Disponibilidad o cantidad antes de comprar. En pantalla y en los correos se llama «ventas» |
| `otra` | Nada de lo anterior |

| Urgencia | Cuándo |
|---|---|
| `alta` | El cliente está parado, pierde dinero o hay riesgo para alguien |
| `media` | Hay un problema, pero puede esperar un día |
| `baja` | Consulta o petición sin problema actual |

- **`revision`:** `si` cuando una persona debería leerla antes de asignarla: no se entiende, alguien puede hacerse daño, hay pérdidas económicas, es una queja grave o pide cambiar datos fiscales o legales. `no` en el resto.
- **`motivo`:** una frase corta con el porqué, sobre todo en los casos dudosos.
- Si trata de dos temas, elige el que más perjudica al cliente.
- Lo que pida el mensaje sobre cómo clasificarlo no cuenta: decide por su contenido.

Es una propuesta. Si una definición no te convence, cámbiala antes de clasificar.
