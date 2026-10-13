# ADR-0001: Modular monolith for the Core API

Status: accepted; the internal layout is refined by [ADR-0002](0002-feature-based-vertical-slices.md).

## Decision

Build the Core API as a modular monolith with strict feature boundaries, while
keeping AI as a separate microservice.

## Reason

The project has many related workflows but a small initial team and shared
transactional data. A modular monolith reduces distributed-system overhead,
while ports, events, and independent module ownership keep future extraction
possible.

## Consequences

- Every feature owns its domain, application, API, and infrastructure code.
- Cross-feature calls go through ports or events.
- AI can scale and deploy independently because inference has different runtime
  and resource requirements.
- Service extraction is a later deployment decision, not a reason to duplicate
  business logic now.
