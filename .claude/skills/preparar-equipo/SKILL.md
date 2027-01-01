---
name: preparar-equipo
description: Prepara un PC nuevo para trabajar en gestor-solicitudes-ia, o comprueba qué falta en el actual. Usar cuando se pida instalar el entorno, cambiar de equipo, saber qué versiones hacen falta o averiguar por qué el proyecto no arranca en otro PC.
---

# Preparar el equipo

La lista de herramientas, versiones y pasos está en `docs/equipo-nuevo.md`. Léela antes de empezar; es la única fuente de versiones.

1. **Comprueba lo que ya hay** sin cambiar nada: `git --version`, `dotnet --list-sdks`, `node -v`, `ollama --version`, `docker --version`, `wsl --status` y la conexión a `localhost\SQLEXPRESS`.
2. **Enseña una tabla** con lo instalado, lo que falta y lo que ocupa. Pide permiso antes de instalar, y avisa de lo que necesita administrador o reiniciar.
3. **Instala solo lo que falta.** No actualices ni quites herramientas que usen otros proyectos del equipo, en especial SQL Server, los SDK de .NET y el `dotnet-ef` global. El proyecto lleva su propia versión: `dotnet tool restore`.
4. **Genera claves nuevas** con `dotnet user-secrets`. No las muestres ni las guardes en el repositorio.
5. **Comprueba el resultado** con el paso 4 del documento. No des el equipo por preparado hasta que pasen las pruebas y `/salud` responda.
6. Si una versión o un paso ha cambiado, **actualiza `docs/equipo-nuevo.md`**.
