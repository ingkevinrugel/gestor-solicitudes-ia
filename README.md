<div align="center">

# Gestor de Solicitudes IA

**English** · [Español](README.es.md)

### Classifies customer requests, answers them by itself and learns from people

**A reusable .NET core that classifies each request, answers the customer when the company has the data, and hands it to a person when it does not or when there is any doubt.**

![.NET](https://img.shields.io/badge/.NET-10-512BD4?logo=dotnet&logoColor=white)
[![Tests](https://github.com/ingkevinrugel/gestor-solicitudes-ia/actions/workflows/pruebas.yml/badge.svg)](https://github.com/ingkevinrugel/gestor-solicitudes-ia/actions/workflows/pruebas.yml)
[![License](https://img.shields.io/badge/license-MIT-05323A)](LICENSE)
[![Version](https://img.shields.io/badge/version-1.1.0-FFC91F)](CHANGELOG.md)

[What's new](#whats-new-in-version-11) · [Status](#status) · [How it works](#how-it-works) · [Architecture](#architecture) · [Design decisions](#design-decisions) · [Run the API](#run-the-api) · [Run the tests](#run-the-tests)

</div>

![Video tour: a customer asks about an order and receives the date; when there is no data, a person replies with the help of a suggestion, teaches the reply to the AI, and the next customer gets it without waiting](docs/demo/demo.en.gif)

Recorded from the running application with fictitious requests. The screens are in Spanish. [Watch in higher quality](docs/demo/demo.en.mp4)

## About the project

Companies receive requests through forms and email. Someone reads each one, works out what it is about and forwards it. Urgent ones wait, and nobody knows how many are pending.

This project automates that work without giving the AI the final say: the model **proposes** a category and an urgency, and rules written in C# **decide** whether to accept them or send the request to a person.

If the question has an answer, the customer gets it by email within a couple of minutes. The AI only **chooses** among prepared answers; it never writes them. The data, such as the status of an order or the stock, comes from the database. If there is no answer, the customer is told that a person will reply within 24 hours.

**It improves with what people reply.** When a question resembles one already answered, the employee finds that reply ready as a suggestion. If they switch on "Enseñar a la IA" (teach the AI), the AI can send it by itself next time.

The first use case is customer service at **Distribuidora Demo**, a [fictional company](docs/negocio.md) that sells supplies to other businesses. Another business can be added by changing the configuration, not the core. All companies, people and messages are fictitious.

## What's new in version 1.1

- **It answers by itself.** If the company has the data, the customer receives the answer by email. If not, they know a person will reply within 24 hours.
- **It learns from the replies.** What a person replies is suggested in similar cases. With the "Enseñar a la IA" (teach the AI) switch, it is sent automatically next time.

[All changes, by version](CHANGELOG.md)

## Screens

![Home page: a yellow tape shows a message travelling to the department that handles it](docs/imagenes/portada.png)

The home page is public. Choose a message and the tape shows what happens to it at each step.

![Interactive diagram: screens, automation, API, core, infrastructure, SQL Server and Ollama](docs/imagenes/estructura.png)

Each piece of the diagram explains what it does, why it is there and how to change it.

![Reviewing a request: the person completes a sentence with the category and the urgency](docs/imagenes/revision.png)

Reviewing means completing a sentence. The AI fills it in, the person corrects it if needed, and the change is recorded under their name.

![Weekly summary: a sentence with the figures and two charts](docs/imagenes/resumen.png)

The summary is a sentence too. Whatever is waiting for a person is in yellow.

![A request that was answered automatically: the customer's message, its classification and the email they received](docs/imagenes/respuesta.png)

Each request shows the emails the customer has received and whether they have gone out.

![A person's reply: the suggestion, the text and the option to teach it to the AI](docs/imagenes/aprender.png)

When replying, the "Enseñar a la IA" switch decides whether the AI may send that text to other customers. It can also be taught later, from the closed request.

![Login screen](docs/imagenes/entrada.png)

![n8n flow that sends notifications and marks the ones that went out](docs/imagenes/automatizacion.png)

n8n sends the notifications. A request is marked as notified only once its email has gone out.

## Status

| Part | Technology | Status |
|---|---|---|
| Core: validation, states, rules, retries and change history | C# / .NET 10 | ✅ Done |
| Automated tests, also run on GitHub on every change | xUnit, Vitest, GitHub Actions | ✅ Done |
| Storage, with duplicate and edit-conflict protection | SQL Server, Entity Framework Core 10 | ✅ Done |
| API: requests, settings and weekly report, protected by a key | ASP.NET Core | ✅ Done |
| Connection to a local AI model. With no model configured, every request goes to human review | Ollama | ✅ Done. [Results, in Spanish](docs/resultados-ia.md) |
| Automatic answer to the customer, or a waiting notice if there is no data | C#, Ollama, n8n | ✅ Done |
| Learning: suggestions, and replies a person teaches to the AI | C#, Ollama, React | ✅ Done |
| Request form, email notifications and weekly report | n8n on Docker | ✅ Done. [How it works, in Spanish](docs/automatizacion.md) |
| Intake by email | n8n | Planned |
| Inbox and review screens, with login | React, TypeScript | ✅ Done |
| Weekly summary and settings screens | React, TypeScript | ✅ Done |

Everything is designed to run locally, with no paid services.

## How it works

1. A request arrives and is validated and stored **before** calling the AI.
2. The model proposes a category and an urgency from a closed list.
3. The core checks the proposal.
4. If it is not valid or there is any doubt, the request goes to human review.
5. If it is valid, the AI chooses among the prepared answers. When one covers everything and the data exists, the customer receives it and the request is closed.
6. Otherwise it is assigned to the person in charge, who replies from the application. Meanwhile, the customer gets the waiting notice.
7. What that person replies is suggested in later, similar requests. With their approval, it becomes a prepared answer.

A person reviews the request when:

- the model does not respond after three attempts;
- it returns an invalid answer twice;
- the message is ambiguous, or sensitive according to the guide;
- the category requires it, or the message contains a sensitive expression.

The confidence reported by the model is never used to decide, because it is not reliable.

Even when an answer exists, a person replies if the request has the highest urgency, the order is late, or the order number does not belong to the sender's email address.

## AI results

Two free models, without a graphics card, on 20 requests that were not used to prepare the instructions:

| | Gemma 4 E4B | Qwen 3.5 4B |
|---|---|---|
| Correct category | 17 of 20 | 16 of 20 |
| Correct urgency | 15 of 20 | 13 of 20 |
| Necessary reviews detected | 5 of 11 | 8 of 11 |
| Sent to the wrong department without review | 1 | 1 |
| Average time | 6.1 s | 8.3 s |

Gemma then chose the right customer answer for 44 of 48 messages. Of the four misses, two went to a person and two received a public text that did not apply. Its suggestions for the employee were right in 11 of 12.

The sample is small: it gives an indication, but does not guarantee the same accuracy with real data. [Details, errors and limits, in Spanish](docs/resultados-ia.md).

## Architecture

This is how version 1.1 is built. Intake by email is planned:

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
| Categories, people in charge, prepared answers, sensitive expressions or the guide for the AI | Configuration |
| The AI model | One class implementing `IClasificador` |
| The database | The infrastructure layer |
| Where orders and stock come from | One class implementing `IFuenteDeRespuestas` |
| An intake or notification channel | The n8n flow |

## Design decisions

| Decision | Reason |
|---|---|
| Store first, classify later | An AI failure never loses a request |
| The AI chooses the answer, it does not write it | It cannot invent a price, a date or a promise |
| It learns from people by storing their replies, not by retraining the model | The change is immediate, visible in the settings and can be deleted |
| A person approves anything sent automatically | A reply may contain data or terms meant for a single customer |
| Rules in C#, not in n8n | They can be tested and versioned |
| Rows physically ordered by an increasing number, not by a Guid | Avoids fragmentation as the table grows |
| The API tracks which notifications are pending; n8n only sends them | If n8n or the email server is down, they wait in the database |
| A local model | No cost, and the data stays on the machine |
| A single layered API | Simple to deploy, and possible to split later |
| Growth documented, not built in advance | Each change is made when there is a real need |

## Run the application

Requires an SDK that can build .NET 10 and SQL Server at `localhost\SQLEXPRESS`. In development, the API creates its database on startup.

```bash
dotnet user-secrets set "Seguridad:Clave" "choose-a-long-key" -p backend/src/GestorSolicitudes.Api
dotnet run --project backend/src/GestorSolicitudes.Api
```

In development, sign in with user `admin` and password `admin`. Outside development, set `UsuarioInicial:Cuenta` (user), `UsuarioInicial:Nombre` (name) and `UsuarioInicial:Clave` (password, 12 characters or more). The user is created on startup, only if there are none.

In another terminal, with Node.js:

```bash
cd frontend
npm install
npm run dev
```

The application runs at <http://localhost:5180>. It opens on a public home page that explains what each module is for and how the system is built. Viewing requests requires signing in. In development it also links to the customer form, the test mailbox, n8n and Swagger, and shows which ones are running. To try the API directly:

Open <http://localhost:5100/swagger>, select **Authorize** and enter the key.

In development, the API loads twelve fictitious products and four orders. To try an automatic answer, use the form to ask about order `4471` with the address `compras@barpuerto.test`.

For the form, emails and report, open Docker Desktop and run `automatizacion\preparar.ps1`. It installs the flows and prints the addresses. Emails go to a local test mailbox; none are really sent.

People sign in with a user and password; programs such as n8n use the key.

| Operation | Purpose |
|---|---|
| `POST /api/solicitudes` | Store a request. Sending it again returns the existing one |
| `GET /api/solicitudes` | List requests by state, page by page |
| `POST /api/solicitudes/{id}/clasificar` | Ask the AI to classify it |
| `POST /api/solicitudes/{id}/procesar` | Classify and then answer, assign or send to review. Repeating it changes nothing |
| `POST /api/solicitudes/{id}/responder` | Reply to the customer and close. With `categoria` and `urgencia` it also confirms the classification; with `guardar`, the AI may use that text with others |
| `PUT /api/solicitudes/{id}/clasificacion` | Correct the classification, keeping the previous value |
| `POST /api/solicitudes/{id}/asignar` and `/cerrar` | Assign and close |
| `POST /api/catalogo/respuestas` | Add a text the AI may send by itself |
| `GET` and `PUT /api/catalogo` | View and change categories, urgencies, prepared answers, sensitive expressions and the guide for the AI. Two people editing at once cannot overwrite each other |
| `GET /api/avisos` and `POST /api/avisos/{id}/enviado` | Notifications still to be sent, and marking them once they are |
| `GET /api/respuestas` and `POST /api/respuestas/{id}/enviada` | Customer emails still to be sent, and marking them once they are |
| `GET /api/informes/semanal` | Weekly report |

## Run the tests

The integration tests need SQL Server; the core tests do not.

```bash
git clone https://github.com/ingkevinrugel/gestor-solicitudes-ia.git
cd gestor-solicitudes-ia
dotnet test backend/pruebas/GestorSolicitudes.Pruebas               # core, no database
dotnet test backend/pruebas/GestorSolicitudes.Pruebas.Integracion   # with SQL Server
npm --prefix frontend install && npm --prefix frontend test        # screens
```

The integration tests create a temporary database and delete it when they finish. They use `localhost\SQLEXPRESS` unless the `GESTOR_SQL` environment variable contains another connection string.

The tests cover validation, state changes, human corrections, automatic answers, that an order is only disclosed to its owner, learning from people's replies, retries, cancellation, a second business, simultaneous duplicates, two people editing the same request, and the API from end to end. One test loads 100,000 requests and requires the list and the weekly report to answer in under a second each.

To create the development database:

```bash
dotnet ef database update -p backend/src/GestorSolicitudes.Infraestructura -s backend/src/GestorSolicitudes.Infraestructura
```

## Repository

| Folder | Contents |
|---|---|
| [`backend/src`](backend/src) | The core, the data access layer and the API |
| [`backend/pruebas`](backend/pruebas) | Automated tests |
| [`backend/herramientas`](backend/herramientas) | Program that measures the accuracy of the AI |
| [`frontend`](frontend) | The screens |
| [`automatizacion`](automatizacion) | The n8n flows and their Docker setup |
| [`datos`](datos) | Fictitious requests to measure classification and the choice of answers |
| [`docs`](docs) | [Tools and why they were chosen](docs/tools.md). In Spanish: specification, architecture, classification guide, AI results and setting up a new machine |

The code uses Spanish names because that is the language of the business it models.

## License

[MIT](LICENSE): you may use and modify the code as long as you keep the copyright notice. n8n and the other tools have their own licences.

## Author

**Kevin Rugel** · [GitHub](https://github.com/ingkevinrugel)
