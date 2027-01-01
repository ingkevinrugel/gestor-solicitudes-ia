# Herramientas y por qué se eligieron

[English](tools.md)

Todo funciona en local y sin servicios de pago. Las versiones son las del equipo de desarrollo.

## En uso

| Herramienta | Versión | Para qué | Por qué esta |
|---|---|---|---|
| .NET y C# | 10 (SDK 11.0.100) | Núcleo, reglas y API | Tipado, fácil de probar y habitual en empresas |
| ASP.NET Core | 10 | API HTTP | Seguridad, validación y documentación integradas |
| Entity Framework Core | 10.0.15 | Acceso a datos y migraciones | La estructura de la base se versiona junto al código |
| SQL Server Express | 2025 | Guardar solicitudes, historial y configuración | Gratis, y el mismo motor que las ediciones de empresa |
| Ollama | 0.40.26 | Ejecutar la IA en el propio equipo | Sin coste por uso, y los mensajes no salen del equipo |
| Gemma 4 E4B (QAT) y Qwen 3.5 4B | 6,1 y 3,3 GB | Proponer categoría y urgencia | Funcionan sin tarjeta gráfica. Licencia Apache 2.0 |
| React, TypeScript y Vite | 19, 7 y 8 | Pantallas | Componentes reutilizables y errores detectados al compilar |
| TanStack Query | 5 | Pedir datos a la API y mantenerlos al día | Evita escribir a mano la carga, los reintentos y la actualización |
| Vitest | 5 | Pruebas de las pantallas | Comparte la configuración de Vite |
| xUnit | 2.9.3 | Pruebas automáticas | Estándar en .NET |
| Swagger UI | 10.3.1 | Probar la API desde el navegador | Documentación que se genera sola |
| n8n | 3.7.9 | Formulario de entrada, avisos e informe semanal | Conecta formularios, correo y horarios sin programar cada conexión. Gratis para uso interno, con [licencia propia](https://docs.n8n.io/sustainable-use-license/) |
| Docker Desktop, con WSL | 4.103.0 | Ejecutar n8n | Aislado del resto del equipo y fácil de reproducir en otro. Gratis para uso personal y empresas pequeñas |
| Mailpit | 1.35.1 | Buzón de prueba | Permite ver los correos sin enviar ninguno de verdad |
| GitHub Actions | | Compilar y pasar las pruebas con cada cambio | Gratis para repositorios públicos, y comprueba el proyecto en un equipo limpio |
| Git y GitHub | | Historial y publicación del código | Cada cambio queda explicado |

## Alternativas descartadas

| Alternativa | Motivo |
|---|---|
| Una IA en la nube | Coste por uso, y los mensajes de clientes saldrían del equipo. Se puede añadir con una clase que implemente `IClasificador` |
| Poner las reglas en n8n | Serían más difíciles de probar y de versionar |
| PostgreSQL | SQL Server ya estaba disponible y cubre lo necesario |
| Microservicios | Más coste de despliegue sin una necesidad actual |

## Ajustes de seguridad

- Ollama solo escucha en el propio equipo (`127.0.0.1`), con las funciones de nube desactivadas.
- Las claves se guardan fuera del repositorio.
- Las pruebas usan una base de datos temporal, que se borra al terminar.

## Preparar la IA

```bash
winget install Ollama.Ollama
ollama pull gemma4:e4b-it-qat
dotnet user-secrets set "Ollama:Modelo" "gemma4:e4b-it-qat" -p backend/src/GestorSolicitudes.Api
```

Sin un modelo configurado, la API funciona igual y todas las solicitudes pasan a revisión humana.
