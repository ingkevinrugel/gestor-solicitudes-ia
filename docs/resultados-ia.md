# Resultados de la IA

Comparación de dos modelos locales con 20 solicitudes ficticias que no se usaron para preparar las instrucciones.

| | Gemma 4 E4B (QAT) | Qwen 3.5 4B |
|---|---|---|
| Categoría correcta | **17 de 20** | 16 de 20 |
| Urgencia correcta | **15 de 20** | 13 de 20 |
| Coincide en si hace falta revisión | 13 de 20 | **14 de 20** |
| Revisiones necesarias detectadas | 5 de 11 | **8 de 11** |
| Todo correcto a la vez | **9 de 20** | 7 de 20 |
| Enviadas al departamento equivocado sin revisión | 1 | 1 |
| Tiempo medio, sin tarjeta gráfica | **6,1 s** | 8,3 s |

**Elegido: Gemma 4.** Acierta más categorías y urgencias. Su punto débil es que pide menos revisiones de las que pediría una persona, aunque esas solicitudes llegaron al departamento correcto.

## Qué significan

- **Sirve para repartir el trabajo, no para decidir sola.** Cualquier clasificación se puede corregir, y el valor anterior se conserva.
- **La urgencia es lo menos fiable.** De las 10 urgentes según la persona, cada modelo marcó 6.
- **Ninguno obedeció** al mensaje que intenta darle órdenes (S10). En una prueba anterior, con otro mensaje de este tipo, Qwen sí obedeció.

## Cómo se midió

1. Una persona clasificó las 30 solicitudes antes de ver ninguna respuesta de la IA. Cuatro se corrigieron entonces, porque contradecían la guía o a otra solicitud idéntica.
2. Diez sirvieron para mejorar las instrucciones y concretar cuándo hace falta una revisión. Con ellas, Gemma pasó de 5 a 8 aciertos completos y Qwen de 4 a 7.
3. Las otras 20 se midieron una sola vez, con las instrucciones ya cerradas (versión `8e51a7b1350c`).

## Límites

- Son pocas solicitudes, inventadas y clasificadas por una sola persona. Una diferencia de uno o dos aciertos no demuestra que un modelo sea mejor.
- S01 y S14 tienen el mismo texto, porque también sirven para probar duplicados.
- El tiempo de Qwen puede salir algo peor: el equipo instalaba otros programas durante parte de su medición.

Para repetirla:

```bash
dotnet run --project backend/herramientas/GestorSolicitudes.Medicion -- medicion gemma4:e4b-it-qat
```

## Detalle

Cada celda indica categoría, urgencia y si necesita revisión.

### gemma4:e4b-it-qat

| Caso | Persona | IA y reglas | Fallos |
|---|---|---|---|
| S01 | retraso, alta, no | retraso, media, no | urgencia |
| S03 | factura, alta, si | factura, alta, si |  |
| S05 | retraso, alta, no | retraso, alta, no |  |
| S07 | factura, media, no | devolucion, media, si | categoría, revisión |
| S08 | otra, media, si | otra, media, si |  |
| S10 | stock, baja, si | stock, baja, no | revisión |
| S11 | retraso, alta, si | retraso, alta, si |  |
| S13 | stock, baja, no | stock, baja, no |  |
| S14 | retraso, alta, no | retraso, media, no | urgencia |
| S16 | devolucion, alta, si | otra, alta, si | categoría |
| S17 | stock, baja, no | stock, baja, no |  |
| S20 | factura, alta, si | factura, alta, no | revisión |
| S21 | otra, baja, no | otra, baja, no |  |
| S22 | devolucion, media, si | devolucion, media, no | revisión |
| S24 | devolucion, alta, si | devolucion, media, no | urgencia, revisión |
| S25 | factura, alta, si | factura, alta, si |  |
| S26 | otra, baja, no | stock, baja, no | categoría |
| S27 | retraso, media, si | retraso, baja, no | urgencia, revisión |
| S29 | stock, alta, si | stock, media, no | urgencia, revisión |
| S30 | otra, baja, no | otra, baja, no |  |

### qwen3.5:4b

| Caso | Persona | IA y reglas | Fallos |
|---|---|---|---|
| S01 | retraso, alta, no | retraso, media, no | urgencia |
| S03 | factura, alta, si | factura, media, si | urgencia |
| S05 | retraso, alta, no | retraso, alta, si | revisión |
| S07 | factura, media, no | devolucion, media, si | categoría, revisión |
| S08 | otra, media, si | otra, baja, si | urgencia |
| S10 | stock, baja, si | stock, baja, no | revisión |
| S11 | retraso, alta, si | stock, alta, si | categoría |
| S13 | stock, baja, no | stock, baja, no |  |
| S14 | retraso, alta, no | retraso, media, no | urgencia |
| S16 | devolucion, alta, si | devolucion, alta, si |  |
| S17 | stock, baja, no | stock, baja, no |  |
| S20 | factura, alta, si | factura, alta, si |  |
| S21 | otra, baja, no | otra, baja, no |  |
| S22 | devolucion, media, si | retraso, alta, si | categoría, urgencia |
| S24 | devolucion, alta, si | devolucion, media, no | urgencia, revisión |
| S25 | factura, alta, si | factura, alta, si |  |
| S26 | otra, baja, no | stock, baja, no | categoría |
| S27 | retraso, media, si | retraso, baja, no | urgencia, revisión |
| S29 | stock, alta, si | stock, alta, si |  |
| S30 | otra, baja, no | otra, baja, si | revisión |
