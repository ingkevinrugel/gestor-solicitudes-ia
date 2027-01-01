<div align="center">

# Gestor de Solicitudes IA

**English** · [Español](README.es.md)

### AI-assisted request triage

**A reusable .NET core that validates requests, classifies them with AI and hands them to a person whenever the AI fails or is unsure.**

![.NET](https://img.shields.io/badge/.NET-10-512BD4?logo=dotnet&logoColor=white)
![Tests](https://img.shields.io/badge/tests-xUnit-5E1F87)
![Status](https://img.shields.io/badge/status-in_development-F59E0B)

[Status](#status) · [How it works](#how-it-works) · [Architecture](#architecture) · [Design decisions](#design-decisions) · [Run the tests](#run-the-tests)

</div>

## About the project

Companies receive requests through forms and email. Someone reads each one, works out what it is about and forwards it. Urgent ones wait, and nobody knows how many are pending.

This project automates that work without giving the AI the final say: the model **proposes** a category and an urgency, and rules written in C# **decide** whether to accept them or send the request to a person.

The first use case is customer service at a fictional distributor. Another business can be added by changing the configuration, not the core. All companies, people and messages are fictitious.

## Status

| Part | Technology | Status |
|---|---|---|
| Core: validation, states, rules, retries and change history | C# / .NET 10 | ✅ Done |
| Automated tests | xUnit | ✅ Done |
| Storage, with duplicate and edit-conflict protection | SQL Server, Entity Framework Core 10 | ✅ Done |
| API | ASP.NET Core | Planned |
| Local AI model | Ollama | Planned |
| Intake, notifications and weekly report | n8n | Planned |
| Review screen | React | Planned, after version 1 |

Everything is designed to run locally, with no paid services.

## How it works

1. A request arrives and is validated and stored **before** calling the AI.
2. The model proposes a category and an urgency from a closed list.
3. The core checks the proposal.
4. If it is valid, the request is assigned to the person in charge. Otherwise, it goes to human review.

A person reviews the request when:

- the model does not respond after three attempts;
- it returns an invalid answer twice;
- the message is ambiguous;
- the category requires it, or the message contains a sensitive expression.

The confidence reported by the model is never used to decide, because it is not reliable.

## Architecture

Planned design for version 1:

```mermaid
flowchart LR
  C[Form or email] --> N[n8n]
  N --> A[ASP.NET Core API]
  A --> K[Core]
  A --> B[(SQL Server)]
  A --> O[Ollama]
  N --> R[Person in charge]
  K -.->|failure or doubt| H[Human review]
```

The core depends only on .NET. It does not know about the database, the AI provider or n8n, and a test checks its dependencies.

| To change | What you touch |
|---|---|
| Categories, people in charge or sensitive expressions | Configuration |
| The AI model | One class implementing `IClasificador` |
| The database | The infrastructure layer |
| An intake or notification channel | The n8n flow |

## Design decisions

| Decision | Reason |
|---|---|
| Store first, classify later | An AI failure never loses a request |
| Rules in C#, not in n8n | They can be tested and versioned |
| Rows physically ordered by an increasing number, not by a Guid | Avoids fragmentation as the table grows |
| A local model | No cost, and the data stays on the machine |
| A single layered API | Simple to deploy, and possible to split later |
| Growth documented, not built in advance | Each change is made when there is a real need |

## Run the tests

Requires an SDK that can build .NET 10. The integration tests also need SQL Server.

```bash
git clone https://github.com/ingkevinrugel/gestor-solicitudes-ia.git
cd gestor-solicitudes-ia
dotnet test pruebas/GestorSolicitudes.Pruebas               # core, no database
dotnet test pruebas/GestorSolicitudes.Pruebas.Integracion   # with SQL Server
```

The integration tests create a temporary database and delete it when they finish. They use `localhost\SQLEXPRESS` unless the `GESTOR_SQL` environment variable contains another connection string.

The tests cover validation, state changes, human corrections, retries, cancellation, a second business, simultaneous duplicates and two people editing the same request.

To create the development database:

```bash
dotnet ef database update -p src/GestorSolicitudes.Infraestructura -s src/GestorSolicitudes.Infraestructura
```

## Repository

| Folder | Contents |
|---|---|
| [`src`](src) | The core and the data access layer |
| [`pruebas`](pruebas) | Automated tests |
| [`datos`](datos) | 30 fictitious requests to measure the AI |
| [`docs`](docs) | Specification, architecture and classification guide, in Spanish |

The code uses Spanish names because that is the language of the business it models.

## Author

**Kevin Rugel** · [GitHub](https://github.com/ingkevinrugel)
