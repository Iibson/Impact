# Architecture & design decisions

This document explains *why* the code is shaped the way it is. The brief looked
like "wrap an API", but the interesting engineering is in compensating for what
the upstream API **doesn't** do.

## The core problem

The WolneLektury API is deliberately minimal:

| Requirement | Upstream support | Consequence for us |
|---|---|---|
| Pagination (page + size) | ❌ none — returns the whole array | We must page in-app |
| Order by title / author / … | ❌ none | We must sort in-app |
| Filter by kind / genre / epoch | ✅ via nestable URL segments | Delegate upstream |
| `description` on a book | ❌ absent on lists; only an excerpt on detail | We must enrich |
| Single book by slug | ✅ `/api/books/{slug}/` | Reshape |
| Books by author | ✅ `/api/authors/{slug}/books/` | Reshape |

A naive implementation that proxies each request straight through would download
7,600+ records on every "list books" call and still couldn't satisfy the
`description` requirement. So the design centres on **caching**, **doing the
paging/sorting ourselves**, and **enriching efficiently**.

## Layering

A conventional, dependency-inverted layout keeps the moving parts testable and
swappable:

```
Impact.Api  ─────▶  Impact.Core  ◀─────  Impact.Infrastructure
(controllers)       (contracts, ports)    (adapters: HTTP, cache, mapping)
```

- **Impact.Core** has no external dependencies. It holds the public DTOs
  (`BookDto`, `AuthorDto`), the paging/ordering/query primitives, and the service
  *ports* (`IBookService`, `IAuthorService`). Because it is pure, the trickiest
  logic — pagination maths and culture-aware ordering — is unit-tested with zero
  ceremony.
- **Impact.Infrastructure** implements those ports. It owns the upstream JSON
  shapes, the typed `HttpClient`, resilience, the `HybridCache` usage, and the
  mapping from upstream → public DTOs. Nothing upstream-specific escapes it.
- **Impact.Api** is a thin host: controllers translate query strings into query
  objects, call a service, and return the result. Cross-cutting concerns
  (correlation id, ProblemDetails, Swagger, health) live here.

### Why keep upstream DTOs separate from response DTOs?

The upstream payload leaks fields like `full_sort_key`, `cover_color` and
`liked` and encodes authors as a comma-joined string on lists but as structured
objects on detail. Mapping to our own DTOs means the **public contract is stable
and clean** regardless of upstream quirks, and we choose exactly which fields to
expose.

## Caching strategy

`HybridCache` (in-memory by default) fronts every upstream read:

- **Book lists** are cached per filter-combination key
  (`wl:books:a=…:e=…:g=…:k=…`) for `ListCacheTtl`. This is the biggest win: the
  expensive "download a large array" happens once, then filtering/sorting/paging
  are pure in-memory operations.
- **Book details** are cached per slug (`wl:book:{slug}`) for `DetailCacheTtl`.
  The cache entry also **memoizes negative lookups** (unknown slug → cached
  "not found"), so a bad id can't be used to hammer upstream.
- **The author list** is cached once (`wl:authors`).

`HybridCache` was chosen over a raw `IMemoryCache` because it adds **stampede
protection** (concurrent misses for the same key collapse into one upstream
call) and a seamless path to a distributed L2 (e.g. Redis) later — without
changing any call site.

## The description-enrichment N+1 problem

`description` must appear on every book, but list items don't carry it — only the
per-book detail does (as an HTML excerpt). Enriching every record of a filtered
set could mean thousands of detail calls. The key insight:

> **Enrich *after* paging, not before.**

The pipeline for a list request is:

1. Fetch the (cached) upstream list for the filter set.
2. Map → order → **take the requested page** (≤ `pageSize`, default 20).
3. Only then fetch details for *those* items — concurrently, bounded by
   `EnrichmentConcurrency`, each reusing the per-slug detail cache.

So a cold "page 1, size 20" makes 1 list call + 20 detail calls; every
subsequent page or repeat is largely served from cache. Enrichment is also
config-gated (`EnrichListDescriptions`) for callers who want the lowest latency
and don't need descriptions in list views. `BookServiceTests` asserts these exact
call-counts so the behaviour can't silently regress.

## Filtering delegated upstream

Rather than over-fetch and filter locally (which would also be unreliable, since
list items collapse multi-valued taxonomies into a single string), filters are
pushed into the upstream URL. Probing the API confirmed segments nest and
combine:

```
/api/authors/{a}/epochs/{e}/genres/{g}/kinds/{k}/books/
```

`UpstreamPathBuilder` composes these in the order the API expects. An unknown
combination yields a 404 upstream, which the client treats as an empty result
rather than an error — so a nonsensical filter returns an empty page, never a 500.

## Resilience

The upstream is a third party we don't control, so the typed client is wrapped
in the **standard resilience pipeline** (`AddStandardResilienceHandler`): a total
timeout, a per-attempt timeout, retries with exponential backoff + jitter, and a
circuit breaker. Combined with caching, a brief upstream blip is usually
invisible to callers.

## Error handling & observability

- **Uniform errors.** A global exception handler and `AddProblemDetails` ensure
  every failure — 400 validation, 404 not-found, 500 — is an RFC 7807
  `application/problem+json` body.
- **Traceability.** `CorrelationIdMiddleware` accepts or mints an
  `X-Correlation-ID`, echoes it on the response, adds it to every ProblemDetails,
  and pushes it into the logging scope so one request is traceable end to end.
- **Health.** `/health` gives orchestrators a liveness/readiness probe.

## Quality attributes, mapped to concrete choices

- **Scalability** — caching + stampede protection keep upstream load flat under
  concurrency; the cache abstraction scales out to Redis without code changes;
  work is bounded (page-only enrichment, capped page size, bounded concurrency).
- **Maintainability** — dependency-inverted layers, a single mapping boundary,
  bindable/validated options, no upstream leakage into the public contract.
- **Testability** — pure Core logic; ports mocked or faked; a real cache
  exercised in unit tests; full-pipeline integration tests against WireMock.
- **Readability** — small, single-responsibility types; intent-revealing names;
  comments that explain *why* (upstream quirks) rather than *what*.

## Deliberate non-goals

Auth, a database, and Docker were out of scope for this exercise. The seams for
them exist (options, DI, the cache abstraction), so they can be added without
rework.
