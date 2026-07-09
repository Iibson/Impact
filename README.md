# Impact — WolneLektury REST API

A clean, paginated, filterable REST API over the public
[wolnelektury.pl](https://wolnelektury.pl/api/) catalogue, built with **.NET 10 /
ASP.NET Core**.

The upstream API is intentionally minimal — it returns **flat, unpaginated,
unsorted JSON arrays** and exposes **no description field** on list items. This
service turns that into a fast, ergonomic API by adding pagination, ordering,
filtering, description enrichment, caching and resilience on top.

---

## Quick start

```bash
# from the repository root
dotnet run --project src/Impact.Api
```

Then open the interactive docs:

- Swagger UI: <http://localhost:5080/swagger> (the root `/` redirects here)
- Health check: <http://localhost:5080/health>

> The exact port is printed on startup; override with
> `ASPNETCORE_URLS=http://localhost:5080 dotnet run --project src/Impact.Api`.

Run the tests:

```bash
dotnet test
```

---

## Endpoints

All endpoints live under `/api/v1` and return JSON. Every list endpoint supports
`page` (default `1`) and `pageSize` (default `20`, max `100`).

| Method & path | Description | Query parameters |
|---|---|---|
| `GET /api/v1/books` | List books | `kind`, `genre`, `epoch`, `sort` (`title`\|`author`\|`epoch`), `order` (`asc`\|`desc`), `page`, `pageSize` |
| `GET /api/v1/books/{id}` | Single book by id (slug) | — |
| `GET /api/v1/authors` | List authors | `sort` (`name`), `order` (`asc`\|`desc`), `page`, `pageSize` |
| `GET /api/v1/authors/{authorId}/books` | Books by a given author | same as `GET /books` |
| `GET /health` | Liveness/readiness probe | — |

### Examples

```bash
# Positivist novels of the "epika" kind, page 2, 10 per page, newest title first
curl "http://localhost:5080/api/v1/books?epoch=pozytywizm&genre=powiesc&kind=epika&sort=title&order=desc&page=2&pageSize=10"

# A single book
curl "http://localhost:5080/api/v1/books/lalka-tom-pierwszy"

# Authors, descending
curl "http://localhost:5080/api/v1/authors?order=desc&pageSize=25"

# Everything written by Bolesław Prus
curl "http://localhost:5080/api/v1/authors/boleslaw-prus/books"
```

### Response shape

Every list endpoint returns a paging envelope:

```jsonc
{
  "items": [
    {
      "id": "lalka-tom-pierwszy",
      "title": "Lalka, tom pierwszy",
      "description": "— Ale ja nie opuszczę cię…",   // enriched from the book's excerpt
      "url": "https://wolnelektury.pl/katalog/lektura/lalka-tom-pierwszy/",
      "thumbnail": "https://wolnelektury.pl/media/book/cover_api_thumb/lalka-tom-pierwszy.jpg",
      "kind": "Epika",
      "genre": "Powieść",
      "epoch": "Pozytywizm",
      "authors": [
        { "id": "boleslaw-prus", "name": "Bolesław Prus", "url": "https://wolnelektury.pl/katalog/autor/boleslaw-prus/" }
      ]
    }
  ],
  "page": 1,
  "pageSize": 20,
  "totalItems": 7651,
  "totalPages": 383,
  "hasPrevious": false,
  "hasNext": true
}
```

Errors are returned as [RFC 7807 `ProblemDetails`](https://datatracker.ietf.org/doc/html/rfc7807)
and every response carries an `X-Correlation-ID` header for tracing.

---

## Design highlights

- **Caching first.** Upstream returns thousands of records per call with no
  paging, so hitting it per request is unacceptable. A `HybridCache` sits in
  front of the upstream client; filtering, sorting and paging then run against
  cached data in memory.
- **Description enrichment without an N+1 blow-up.** List items have no
  description, so it's derived from each book's detail excerpt — but enrichment
  happens **after** paging, so at most one page's worth of detail calls are ever
  made, fetched concurrently (bounded) and individually cached.
- **Filtering is delegated upstream.** `kind`/`genre`/`epoch` map to the
  upstream API's nestable URL segments
  (`/api/epochs/{e}/genres/{g}/kinds/{k}/books/`), keeping payloads small and the
  result authoritative.
- **Resilience.** The typed `HttpClient` uses the standard resilience pipeline
  (timeout, retry with backoff + jitter, circuit breaker).
- **Clean separation.** Upstream JSON shapes never leak to clients; they are
  mapped to purpose-built response DTOs.

See [`ARCHITECTURE.md`](ARCHITECTURE.md) for the full rationale and trade-offs.

---

## Project layout

```
src/
  Impact.Core            Domain-agnostic primitives: DTOs, pagination, ordering, query models, ports
  Impact.Infrastructure  Upstream client, resilience, caching, mapping, service implementations
  Impact.Api             ASP.NET Core host: controllers, middleware, Swagger, composition root
tests/
  Impact.UnitTests         Fast, pure tests (pagination, ordering, mapping, caching/enrichment)
  Impact.IntegrationTests  Full-pipeline tests against a WireMock upstream (no internet needed)
```

## Configuration

All settings live under the `WolneLektury` section of `appsettings.json` and can
be overridden with environment variables (e.g. `WolneLektury__ListCacheTtl`):

| Key | Default | Purpose |
|---|---|---|
| `BaseUrl` | `https://wolnelektury.pl/` | Upstream API root |
| `MediaBaseUrl` | `https://wolnelektury.pl/media/` | Base for relative cover paths |
| `RequestTimeout` | `00:00:15` | Per-request upstream timeout |
| `ListCacheTtl` | `00:10:00` | How long book/author lists are cached |
| `DetailCacheTtl` | `00:30:00` | How long a single book detail is cached |
| `EnrichListDescriptions` | `true` | Populate descriptions on list endpoints |
| `EnrichmentConcurrency` | `8` | Max concurrent detail calls when enriching a page |

## Testing

- **Unit tests** cover the pure logic in isolation: pagination bounds/metadata,
  culture-aware ordering, URL/path composition, HTML→text, mapping quirks, and —
  using a real `HybridCache` with a counting fake client — that caching and
  page-only enrichment make exactly the expected number of upstream calls.
- **Integration tests** boot the real app with `WebApplicationFactory` and point
  its upstream at an in-process **WireMock** server, so the entire pipeline is
  exercised deterministically and offline.

```bash
dotnet test                 # everything
dotnet test tests/Impact.UnitTests
dotnet test tests/Impact.IntegrationTests
```

## Possible next steps

Deliberately out of scope but natural extensions: API versioning via a header,
output caching + `ETag`/`Cache-Control`, rate limiting, a distributed cache
(Redis) behind the same `HybridCache` abstraction, OpenTelemetry traces/metrics,
and cursor-based pagination for very deep pages.
