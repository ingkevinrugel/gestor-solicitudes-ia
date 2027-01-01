# Changelog

**English** · [Español](CHANGELOG.es.md)

## 1.1.0 (January 1, 2027)

**It answers by itself**

- When the company has the data, the customer receives the answer by email without waiting for anyone: the status of their order, the stock or a prepared answer.
- If there is no data, or any doubt, the customer is told that a person will reply within 24 hours.
- The AI only chooses the answer. It does not write it, and the data comes from the database.

**It learns from people**

- When a question resembles one already answered, the employee sees that reply as a suggestion.
- With the "Enseñar a la IA" (teach the AI) switch, that reply is sent automatically to the next customers who ask the same. It can also be taught from a closed request.
- The model is not retrained: what changes is the set of answers it can choose from. Nothing is reused with another customer unless a person approves it.

**Easier to use**

- People reply from the review queue, without assigning the request first.
- "Classify with AI" also answers the customer, or tells them they will have to wait.
- Every management screen has a main menu button.

Measured accuracy, errors and limits are in [AI results, in Spanish](docs/resultados-ia.md).

## 1.0.0 (January 1, 2027)

- Intake through a form. Every request is saved before it is read.
- Classification with a free, local AI model, and C# rules that decide whether to accept it or send it to a person.
- Inbox, review, weekly summary and settings screens, with login.
- Email notifications and weekly report with n8n.
- Home page with the modules and a diagram of the application.
- Automated tests on GitHub on every change.
