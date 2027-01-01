# Preparar un equipo nuevo

Lista para seguir con el proyecto en otro PC con Windows 11. El porqué de cada herramienta está en [herramientas.md](herramientas.md).

**Equipo recomendado:** 16 GB de RAM como mínimo, 32 GB para trabajar con holgura, y 40 GB libres. No hace falta tarjeta gráfica: en un Ryzen 7 sin ella, la IA tarda unos 5 o 6 segundos por solicitud.

## 1. Instalar

| Herramienta | Versión usada | Comando |
|---|---|---|
| Git | 2.56.1 | `winget install Git.Git` |
| Visual Studio Community 2026 | 18.12 | `winget install Microsoft.VisualStudio.Community` |
| .NET SDK | 11.0.100, compila .NET 10 | `winget install Microsoft.DotNet.SDK.10` |
| SQL Server Express | 2025 (17.0.1000.7) | `winget install Microsoft.SQLServer.2025.Express` |
| SQL Server Management Studio | 22 | `winget install Microsoft.SQLServerManagementStudio.22` |
| Node.js | 26.13.1 | `winget install OpenJS.NodeJS.LTS` |
| Ollama | 0.40.26 | `winget install Ollama.Ollama` |
| Visual Studio Code, opcional | 1.151.1 | `winget install Microsoft.VisualStudioCode` |
| WSL | 3.0.5 | `wsl --install --no-distribution`, como administrador |
| Docker Desktop | 4.103.0 | `winget install Docker.DockerDesktop` |

- En Visual Studio, marca **Desarrollo de ASP.NET y web**.
- Node.js es para la pantalla; WSL y Docker, para n8n. La API funciona sin ellos.
- La instancia de SQL Server debe llamarse `SQLEXPRESS`. Con otro nombre, cambia `ConnectionStrings:Gestor` en `appsettings.Development.json`.
- Reinicia después de instalar WSL y Docker.
- Para que Docker no acapare memoria, crea `%USERPROFILE%\.wslconfig` con `[wsl2]`, `memory=4GB` y `processors=4`, una línea cada uno.
- Docker Desktop se abre al iniciar Windows. Se desactiva en *Administrador de tareas → Aplicaciones de arranque*.
- Vale una versión más nueva de cada herramienta. Las librerías del proyecto ya tienen su versión fijada en el código.

## 2. Ollama: modelos y ajustes

Para desactivar las funciones de nube, guarda esto en `%USERPROFILE%\.ollama\server.json` y reinicia Ollama:

```json
{ "disable_ollama_cloud": true }
```

```powershell
ollama pull gemma4:e4b-it-qat
ollama pull qwen3.5:4b          # solo para repetir la comparación
```

Ollama se abre al iniciar Windows. Se puede desactivar en *Administrador de tareas → Aplicaciones de arranque*.

## 3. Proyecto

```powershell
git clone https://github.com/ingkevinrugel/gestor-solicitudes-ia.git
cd gestor-solicitudes-ia
git config user.name "Tu nombre"
git config user.email "tu correo de GitHub"
dotnet tool restore
dotnet user-secrets set "Seguridad:Clave" "una-clave-larga-y-nueva" -p backend/src/GestorSolicitudes.Api
dotnet user-secrets set "Ollama:Modelo" "gemma4:e4b-it-qat" -p backend/src/GestorSolicitudes.Api
npm --prefix frontend install
```

## 4. Comprobar

```powershell
dotnet test backend/pruebas/GestorSolicitudes.Pruebas
dotnet test backend/pruebas/GestorSolicitudes.Pruebas.Integracion
npm --prefix frontend test
dotnet run --project backend/src/GestorSolicitudes.Api
npm --prefix frontend run dev          # en otra terminal
powershell -ExecutionPolicy Bypass -File automatizacion\preparar.ps1   # con Docker abierto
```

La aplicación queda en <http://localhost:5180>, con usuario `admin` y contraseña `admin`. La portada enlaza con todo lo demás e indica qué está encendido. La API crea la base de datos al arrancar. Abre <http://localhost:5100/swagger>; `http://localhost:5100/salud` debe responder `Healthy`. Para probar n8n, envía una solicitud en <http://localhost:5678/form/solicitud> y mira el aviso en <http://localhost:8025>: llega en uno o dos minutos.

## Lo que no está en GitHub

| Qué | Qué hacer |
|---|---|
| Claves (`user-secrets`) | Crear otras nuevas con el paso 3 |
| Solicitudes guardadas en la base de datos | Hacer una copia `.bak` en SSMS y restaurarla. Sin ella, la base empieza vacía |
| n8n: flujos y credenciales | Nada: `preparar.ps1` los instala. El historial de ejecuciones no se conserva |
| Modelos de IA | Descargarlos otra vez con el paso 2 |
| Conversaciones y memoria de Claude | Copiar la carpeta del proyecto dentro de `%USERPROFILE%\.claude\projects`. Su nombre depende de la ruta del proyecto |
