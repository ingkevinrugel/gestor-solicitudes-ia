# Tools and why they were chosen

[Español](herramientas.md)

Everything runs locally, with no paid services. Versions are those of the development machine.

## In use

| Tool | Version | Purpose | Why this one |
|---|---|---|---|
| .NET and C# | 10 (SDK 11.0.100) | Core, rules and API | Typed, easy to test and common in companies |
| ASP.NET Core | 10 | HTTP API | Built-in security, validation and documentation |
| Entity Framework Core | 10.0.15 | Data access and migrations | The database structure is versioned with the code |
| SQL Server Express | 2025 | Storing requests, history and settings | Free, and the same engine as the enterprise editions |
| Ollama | 0.40.26 | Running the AI on the machine itself | No usage cost, and messages never leave the machine |
| Gemma 4 E4B (QAT) and Qwen 3.5 4B | 6.1 and 3.3 GB | Proposing a category and an urgency | They run without a graphics card. Apache 2.0 license |
| React, TypeScript and Vite | 19, 7 and 8 | Screens | Reusable components, and errors caught at build time |
| TanStack Query | 5 | Requesting data from the API and keeping it current | Avoids hand-writing loading, retries and refreshing |
| Vitest | 5 | Screen tests | Shares the Vite configuration |
| xUnit | 2.9.3 | Automated tests | Standard in .NET |
| Swagger UI | 10.3.1 | Trying the API from the browser | Documentation that generates itself |
| n8n | 3.7.9 | Request form, notifications and weekly report | Connects forms, email and schedules without coding each connection. Free for internal use, under [its own licence](https://docs.n8n.io/sustainable-use-license/) |
| Docker Desktop, with WSL | 4.103.0 | Running n8n | Isolated from the rest of the machine and easy to reproduce elsewhere. Free for personal use and small companies |
| Mailpit | 1.35.1 | Test mailbox | Shows emails without really sending any |
| GitHub Actions | | Building and running the tests on every change | Free for public repositories, and checks the project on a clean machine |
| Git and GitHub | | Code history and publishing | Every change is explained |

## Alternatives ruled out

| Alternative | Reason |
|---|---|
| A cloud AI | Usage cost, and customer messages would leave the machine. It can be added with one class implementing `IClasificador` |
| Putting the rules in n8n | They would be harder to test and version |
| PostgreSQL | SQL Server was already available and covers the needs |
| Microservices | Higher deployment cost with no current need |

## Security settings

- Ollama only listens on the machine itself (`127.0.0.1`), with its cloud features turned off.
- Keys are stored outside the repository.
- Tests use a temporary database that is deleted when they finish.

## Set up the AI

```bash
winget install Ollama.Ollama
ollama pull gemma4:e4b-it-qat
dotnet user-secrets set "Ollama:Modelo" "gemma4:e4b-it-qat" -p backend/src/GestorSolicitudes.Api
```

With no model configured, the API still works and every request goes to human review.
