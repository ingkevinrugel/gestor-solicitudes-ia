<div align="center">

# Gestor de Solicitudes IA

[English](README.md) · **Español**

### Clasificación de solicitudes con ayuda de IA

**Un núcleo reutilizable en .NET que valida solicitudes, las clasifica con IA y las pasa a una persona cuando la IA falla o duda.**

![.NET](https://img.shields.io/badge/.NET-10-512BD4?logo=dotnet&logoColor=white)
![Pruebas](https://img.shields.io/badge/pruebas-xUnit-5E1F87)
![Estado](https://img.shields.io/badge/estado-en_desarrollo-F59E0B)

[Estado](#estado) · [Cómo funciona](#cómo-funciona) · [Arquitectura](#arquitectura) · [Decisiones](#decisiones) · [Ejecutar las pruebas](#ejecutar-las-pruebas)

</div>

## Sobre el proyecto

Las empresas reciben solicitudes por formulario y correo. Alguien lee cada una, decide de qué trata y la reenvía. Las urgentes esperan y nadie sabe cuántas hay pendientes.

Este proyecto automatiza ese trabajo sin dejar la última palabra a la IA: el modelo **propone** una categoría y una urgencia, y unas reglas escritas en C# **deciden** si se aceptan o si la solicitud pasa a una persona.

El primer caso de uso es la atención al cliente de una distribuidora inventada. Para añadir otro negocio se cambia la configuración, no el núcleo. Todas las empresas, personas y mensajes son ficticios.

## Estado

| Parte | Tecnología | Estado |
|---|---|---|
| Núcleo: validación, estados, reglas, reintentos e historial de cambios | C# / .NET 10 | ✅ Hecho |
| Pruebas automáticas | xUnit | ✅ Hecho |
| Almacenamiento, protegido contra duplicados y ediciones simultáneas | SQL Server, Entity Framework Core 10 | ✅ Hecho |
| API | ASP.NET Core | Previsto |
| Modelo de IA local | Ollama | Previsto |
| Entrada, avisos e informe semanal | n8n | Previsto |
| Pantalla de revisión | React | Previsto, después de la versión 1 |

Todo está pensado para funcionar en local y sin servicios de pago.

## Cómo funciona

1. Llega una solicitud, se valida y se guarda **antes** de llamar a la IA.
2. El modelo propone una categoría y una urgencia de una lista cerrada.
3. El núcleo comprueba la propuesta.
4. Si es válida, la solicitud se asigna a su responsable. Si no, pasa a revisión humana.

Una persona revisa la solicitud cuando:

- el modelo no responde después de tres intentos;
- devuelve dos veces una respuesta no válida;
- el mensaje es ambiguo;
- lo exige la categoría o el mensaje contiene una expresión sensible.

La seguridad que el modelo dice tener nunca se usa para decidir, porque no es fiable.

## Arquitectura

Diseño previsto para la versión 1:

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
| Categorías, responsables o expresiones sensibles | La configuración |
| El modelo de IA | Una clase que implementa `IClasificador` |
| La base de datos | La capa de infraestructura |
| Un canal de entrada o de aviso | El flujo de n8n |

## Decisiones

| Decisión | Motivo |
|---|---|
| Guardar primero y clasificar después | Un fallo de la IA nunca pierde una solicitud |
| Reglas en C#, no en n8n | Se pueden probar y versionar |
| Filas ordenadas físicamente por un número creciente, no por un Guid | Evita que la tabla se fragmente al crecer |
| Modelo local | Sin coste, y los datos no salen del equipo |
| Una sola API por capas | Fácil de desplegar y posible de dividir después |
| Crecimiento documentado, no construido por adelantado | Cada cambio se hace cuando hay una necesidad real |

## Ejecutar las pruebas

Requiere un SDK capaz de compilar .NET 10. Las pruebas de integración necesitan además SQL Server.

```bash
git clone https://github.com/ingkevinrugel/gestor-solicitudes-ia.git
cd gestor-solicitudes-ia
dotnet test pruebas/GestorSolicitudes.Pruebas               # núcleo, sin base de datos
dotnet test pruebas/GestorSolicitudes.Pruebas.Integracion   # con SQL Server
```

Las pruebas de integración crean una base temporal y la borran al terminar. Usan `localhost\SQLEXPRESS`, salvo que la variable de entorno `GESTOR_SQL` contenga otra cadena de conexión.

Las pruebas cubren la validación, los cambios de estado, las correcciones humanas, los reintentos, la cancelación, un segundo negocio, los duplicados simultáneos y dos personas editando la misma solicitud.

Para crear la base de desarrollo:

```bash
dotnet ef database update -p src/GestorSolicitudes.Infraestructura -s src/GestorSolicitudes.Infraestructura
```

## Repositorio

| Carpeta | Contenido |
|---|---|
| [`src`](src) | El núcleo y la capa de acceso a datos |
| [`pruebas`](pruebas) | Pruebas automáticas |
| [`datos`](datos) | 30 solicitudes ficticias para medir la IA |
| [`docs`](docs) | [Especificación](docs/especificacion.md), [arquitectura](docs/arquitectura.md) y [guía de clasificación](docs/guia-clasificacion.md) |

## Autor

**Kevin Rugel** · [GitHub](https://github.com/ingkevinrugel)
