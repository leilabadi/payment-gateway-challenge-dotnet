# ADR-001: Payment Gateway Design

## 1. Context and scope

The gateway accepts a merchant payment request, validates it, forwards valid requests to an acquiring-bank simulator, returns the outcome, and allows the merchant to retrieve a payment by ID.

The required outcomes are **Authorized** and **Declined** when the bank is called, or **Rejected** when gateway validation fails and the bank is not called. The assessment permits an in-memory/test-double repository, so the solution focuses on clear boundaries, testability and the required flow rather than production infrastructure.

## 2. Architecture decision

I chose a layered Clean/Hexagonal Architecture style:

- **API:** HTTP contracts, status codes and transport concerns.
- **Application:** payment and retrieval use cases, plus interfaces required from infrastructure.
- **Domain:** payment concepts and invariants.
- **Infrastructure:** bank-simulator client and repository implementations.

This keeps the core payment flow independent of HTTP, storage and the bank implementation. The trade-off is extra projects and mappings for a relatively small exercise; I kept the use cases themselves simple.

MediatR provides a command for processing and a query for retrieval. FluentValidation checks request rules before the bank call, while the domain protects its own invariants. Mapperly generates mappings at compile time. I keep separate models at boundaries where they have different responsibilities or data shapes, but would avoid duplicating identical models without a clear reason.

## 3. Key decisions

### API contract and validation

The API validates required fields, card-number length and numeric content, the expiry month/year combination, the supported currency allow-list (up to three ISO codes), integer minor-unit amount, and numeric CVV length. Invalid requests are rejected before calling the bank. A valid request is forwarded and returns the bank's authorization or decline outcome. Retrieval returns the payment status and permitted card details, including only the last four digits.

The implementation returns **404** when a payment is not found, following the existing test expectation. I treated that test as the intended contract, although it should be clarified if it conflicts with product expectations.

The processing endpoint currently waits for the bank response but returns **202 Accepted**. Since the result is returned immediately, **200 OK** may better describe the synchronous flow; 202 would be more appropriate if processing continued asynchronously. I would confirm the API contract before changing it.

### Payment data and storage

Repositories are behind an abstraction so storage can be replaced. The assessment uses in-memory test doubles, so records and timestamps are lost on restart. The implementation stores the last four card digits as a string (preserving leading zeroes) and does not persist the full card number or CVV. Card data still passes through the application to the simulator; production would require stricter controls over handling, transmission, access and retention.

### Idempotency and concurrency

I added a merchant-scoped idempotency key so a retried request does not create another payment. The in-memory implementation uses a lock, returns the completed payment on retry, and returns a conflict if a key exists without a saved payment.

This only coordinates requests within one process and is not durable. Production storage should enforce uniqueness on **(merchant ID, idempotency key)** and handle concurrent uniqueness conflicts safely. It should also reject reuse of the same key with a different request payload.

### Bank integration and failure handling

The bank simulator is isolated behind an infrastructure adapter, keeping its contract out of the API and domain. A decline is a business outcome, not a software exception. Invalid input is a gateway rejection; a bank communication failure, such as the simulator's 503 response, is a technical failure and should be handled differently.

A key production risk is an uncertain outcome: the bank may have processed a payment but the gateway times out before receiving the response. Blindly retrying could charge the customer twice. Production should represent this as pending/unknown and resolve it through a provider status lookup, provider-supported idempotency or reconciliation. Retries should be bounded and used only when safe.

## 4. Testing approach

The solution includes automated tests; the original notes do not provide a complete coverage inventory. The key behaviours to demonstrate or verify are:

- Validation boundaries and confirmation that rejected requests do not call the bank.
- Authorized, declined and bank-communication-failure outcomes.
- Payment retrieval, including not-found behaviour.
- Repeated and concurrent idempotent requests, including reuse of a key with a different payload.
- Uncertain bank outcomes and confirmation that PAN/CVV are not persisted or logged.

The in-memory repository is sufficient for this exercise. When real storage or a bank adapter is introduced, add integration tests against those dependencies (for example, Testcontainers for the database), rather than relying only on mocks.

## 5. Production readiness

This is an assessment implementation, not a production-ready payment service. The main gaps and direction are:

| Area | Current position | Production direction |
|---|---|---|
| Identity | Fixed demo merchant identity; no authentication or authorization. | Authenticate merchants and enforce merchant-level access to payments. |
| Persistence and audit | In-memory storage; no durable audit trail or ledger. | Durable storage, database-enforced idempotency and auditable payment state changes/provider interactions. |
| Observability | General exception-handler logging only; no payment-flow telemetry. | Structured logs, correlation IDs, distributed tracing and metrics for outcomes, bank latency, failures and retries. Never log PAN/CVV. |
| Resilience | No production retry/circuit-breaker policy or resolution of unknown outcomes. | Bounded safe retries, circuit breaking, provider status checks and reconciliation. Never blindly retry an uncertain charge. |
| Security and configuration | Production card-data controls and external secret/configuration management are not implemented. | TLS, least-privilege access, managed secrets and appropriate protection of any sensitive data retained. Keep CVV out of storage and telemetry. |
| Packaging and hosting | The supplied simulator runs with `docker-compose up`; production application packaging and hosting are not defined. | Containerise the API, externalise configuration/secrets, add health checks and deploy through the standard CI/CD and managed runtime. |

I would not add queues, an outbox, dead-letter handling, a separate ledger service or API versioning solely for this synchronous exercise. They become relevant as requirements grow—for example, if processing becomes asynchronous or reliable event delivery and richer reconciliation are needed.

## 6. Assumptions and open points

- The supplied simulator represents the acquiring-bank boundary; no real bank integration is required.
- The test-double repository is acceptable for the assessment.
- The existing not-found test is treated as authoritative for 404, subject to clarification.
- The synchronous POST returning 202 is an API-contract question; 200 is likely clearer when the outcome is returned immediately.
- Merchant authentication, production hosting, data retention, reconciliation and service-level objectives are outside the exercise and are not implemented.

## 7. Conclusion

The implementation covers the requested payment and retrieval flows with clear separation of responsibilities. The main production priorities are durable merchant-scoped idempotency, merchant authentication/authorization, safe handling of unknown bank outcomes, and end-to-end observability.
