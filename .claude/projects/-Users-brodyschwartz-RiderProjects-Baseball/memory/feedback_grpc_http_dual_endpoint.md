---
name: Kestrel dual-endpoint for gRPC + REST transcoding
description: Http2-only Kestrel config breaks JSON transcoding; each gRPC service needs two named endpoints
type: feedback
---

Use named `Kestrel.Endpoints` in `appsettings.json` instead of `EndpointDefaults.Protocols: Http2`. The Http2-only default rejects HTTP/1.1 requests, breaking JSON transcoding.

**Why:** `EndpointDefaults: Http2` forces the single listener to HTTP/2; Kestrel then rejects the HTTP/1.1 requests that gRPC-JSON transcoding uses.

**How to apply:** Every new gRPC service must have two named endpoints — one `Http2` for gRPC clients, one `Http1` for REST/transcoding callers:

```json
"Kestrel": {
  "Endpoints": {
    "Grpc": { "Url": "http://localhost:XXXX", "Protocols": "Http2" },
    "Rest": { "Url": "http://localhost:YYYY", "Protocols": "Http1" }
  }
}
```

In docker-compose, `appsettings.json` uses `localhost` which binds loopback-only inside Docker. Override via env vars to bind all interfaces and map the ports explicitly — matching the `stadium-service` pattern:

```yaml
environment:
  Kestrel__Endpoints__Grpc__Url: "http://+:XXXX"
  Kestrel__Endpoints__Rest__Url: "http://+:YYYY"
ports:
  - "XXXX:XXXX"
  - "YYYY:YYYY"
```

Do NOT use `ASPNETCORE_URLS: http://+:8080` with a single `5063:8080` mapping when Kestrel named endpoints are configured — the named endpoints override ASPNETCORE_URLS and the single-port mapping becomes unreachable.

Cross-service gRPC calls (e.g., SeasonService calling LeagueService) must point to the `Http2` gRPC port, not the REST port. Update `ServiceEndpoints` in the calling service's `appsettings.json` accordingly.
