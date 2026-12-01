# Design Decisions

I kept this solution focused on the assessment: validate a payment, send it to the bank simulator, return the outcome, and allow the merchant to retrieve it. The choices below explain what I implemented, the trade-offs, and what I would improve next.

## Architecture and mappings

I used a layered Clean/Hexagonal Architecture style. The domain holds payment concepts and invariants; the application layer contains use cases and interfaces; infrastructure implements the bank and repository adapters; and the API handles HTTP. This keeps the core flow independent of external systems and easier to test. The trade-off is extra projects and indirection for a small exercise.

I used MediatR to represent processing as a command and retrieval as a query. FluentValidation checks requests before the bank call, while the domain entity protects its own invariants. I chose Mapperly for compile-time mapping instead of reflection.

There are several mappings because the API, application, domain, persistence, and bank each have different responsibilities and data shapes. Keeping those contracts separate helps prevent internal fields from leaking into API responses and isolates the bank's format. It does add boilerplate; I would keep mappings where they protect a real boundary, but avoid duplicating identical models without a clear reason.

## Other decisions and trade-offs

- **Payment data:** I store the last four card digits as a string to preserve leading zeroes, and do not persist the CVV or full card number. The card data still passes through the application to the simulator, so production would need stronger controls for transport, access, retention, and any stored sensitive data.
- **Idempotency:** I added a merchant-scoped key. The in-memory repository uses a lock, returns a completed payment on retry, and returns a conflict if the key exists without a saved payment. This works only within one process; it is lost on restart and does not protect multiple instances. A database uniqueness constraint is needed to safely handle concurrent requests.
- **Failures:** A decline is a business outcome, not a software error. If the bank charges a customer but the response times out, this implementation cannot know the result. Retrying blindly could charge twice, so production needs an unknown/pending state and a provider status check or reconciliation path.
- **HTTP behavior:** I return `404` when a payment cannot be found. The existing test expected this, so I treated it as the intended behavior. The POST currently waits for the bank but returns `202`; `200` may better describe this synchronous response. I would clarify the contract before changing it.
- **Timestamps and storage:** Persistence entities have timestamps, but the in-memory repositories are not durable, so data and timestamps are lost on restart.

## Shortcomings and next steps

This is not production-ready. Merchant identity is currently a fixed demo value, there is no authentication, and payment state only covers `Authorized` and `Declined`. There is no durable storage, provider reconciliation, retry policy, circuit breaker, queue/outbox, or dead-letter handling.

Observability is also incomplete: **I have not added payment-flow or operational logs**. There is only a general exception-handler log for unhandled server errors. I would add structured logs, correlation IDs, metrics, and tracing while ensuring PAN and CVV never enter logs or telemetry.

My next priorities would be:

1. Add durable storage and a unique `(merchant, idempotency key)` constraint, with safe conflict handling.
2. Model pending/unknown outcomes and add a provider status-check or reconciliation process.
3. Add bounded retries for safe transient failures and a circuit breaker; never blindly retry an uncertain charge.
4. Add authentication, merchant authorization, and privacy-safe operational logging and metrics.
5. Protect any sensitive card data that must be retained with encryption at rest, and manage encryption keys securely. Keep non-secret configuration external to the code, and store secrets in a managed secret store.
6. Add database/provider integration tests, including concurrent idempotency requests and failure scenarios.

I would consider queues, an outbox/inbox, dead-letter handling, API versioning and a ledger as the design grows to require them. I kept them out of this assessment implementation to avoid adding complexity without a need.