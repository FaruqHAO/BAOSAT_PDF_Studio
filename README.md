# BAOSAT PDF Studio

A Blazor WebAssembly PWA and ASP.NET Core Web API for Gotenberg 9.x. Both run in one .NET 10 container. The public sample converts a fixed HTML invoice. The keyed workspace and API accept your own documents and Gotenberg options.

## Features

- Convert HTML, URLs, Markdown, and Office documents to PDF.
- Capture screenshots and process PDF pages, metadata, forms, and attachments.
- Download a sample invoice without a workspace key.
- Try the REST API in Swagger at `/swagger`.

## Deploy on Dokploy

1. Create a Dokploy **Docker Compose** service from this repository and select the `master` branch. Select Docker Compose mode and set the Compose path to `docker-compose.yml`.
2. Set these values in the Compose service's **Environment** tab. Use your existing Gotenberg Basic Auth credentials. Generate a separate long random key for the workspace, for example with `openssl rand -hex 32`. Leave the workspace key unset if you only want the public demo. Store credentials in Dokploy or an untracked local `.env`.

   | Variable | Value |
   |---|---|
   | `Gotenberg__BaseUrl` | `https://pdfapi.baosat.dpdns.org/` for your current setup |
   | `Gotenberg__Username` | Gotenberg Basic Auth username |
   | `Gotenberg__Password` | Gotenberg Basic Auth password |
   | `Workspace__ApiKey` | Separate key issued to trusted workspace users |
3. Add a separate domain for the studio, for example `pdfstudio.baosat.dpdns.org`. In the Compose **Domains** tab, choose service `pdf-studio`, set container port to **8080**, and use path `/`. If a Cloudflare Tunnel forwards to Dokploy's HTTP proxy, configure the tunnel to reach that proxy on port 80 and use an HTTP route in Dokploy. Keep your existing `pdfapi` hostname pointed at Gotenberg while using it as the backend URL.
4. Deploy. Open the studio URL, check that the engine shows **Online**, then click **Download sample** and open the PDF. If the studio health check reports 502, verify the upstream URL and credentials and make sure the container can reach that URL.
5. Open **Swagger** at /swagger to try endpoints. Select **Authorize** and enter the workspace key. The API reference includes additional examples. For authenticated testing with Postman Desktop, call the studio with its `X-Api-Key` header. The studio adds Gotenberg's Basic Auth itself.

For a private upstream, attach both services to a shared Docker network and change `Gotenberg__BaseUrl` to the reachable service alias, such as `http://gotenberg:3000/`. Test both the health check and sample, then remove Gotenberg's public route or restrict it if you no longer need direct public access.

For a plain Docker server, create an untracked `.env` with the same environment values, then start the service:

```sh
docker compose up -d --build
```

The Compose file exposes port 8080 to the reverse proxy through Docker networking. To access it directly for a local check without changing the stack, run `docker compose run --rm --build -p 127.0.0.1:8080:8080 pdf-studio` instead and open `http://localhost:8080`.

## Portfolio demo and integration

- Visitors can generate the sample invoice without a key. This endpoint uses fixed content and ignores incoming file uploads and Gotenberg options.
- Trusted users can select a conversion or PDF operation in the workspace, attach files and archives, and send advanced fields/headers as JSON. Pick the corresponding route in the [Gotenberg 9 route reference](https://gotenberg.dev/docs/getting-started/routes) for required field names and output types.
- Developer clients send multipart form data and may repeat fields or add any upstream file parts. Supported Gotenberg headers include output filename, correlation, webhooks, and trace context. Use HTTPS for the studio and keep workspace keys out of client-side applications distributed to other people. The workspace currently uses one shared key. Rotate it in Dokploy when you need to revoke it.
- Gotenberg controls availability of operations, webhooks, diagnostics, and processing stages. Older 8.x images have different PDF routes. Check `GET /api/workspace/engine/version` and pin the verified 9.x image version or digest for repeatable deployments.
- URL input, uploaded HTML, downloads, webhooks and timestamping can initiate outbound requests from Gotenberg. Before issuing workspace access to others, configure [Gotenberg outbound filtering](https://gotenberg.dev/docs/outbound-url-filtering/) to deny private destinations across Chromium, LibreOffice, downloads, webhooks and PDF timestamping. Keep exceptions narrow and configure matching egress controls where available. Use the full workspace with trusted users.
- Requests have a 25 MiB body cap, a 120-second forwarding deadline, and rate/concurrency limits per app instance. The studio streams downloads from Gotenberg and has no document database. Review Gotenberg's own resource limits and your proxy's timeouts before processing large jobs.

## Run locally

Set the four environment variables listed above in your shell, then run `dotnet run --project src/Web/BaosatPdf.csproj --urls http://localhost:8080` with the .NET 10 SDK installed. Open `http://localhost:8080`.

## Smoke tests

Use your studio URL as the base URL in your API client. Use sample files for these checks.

| Request | Expected result |
|---|---|
| `GET /api/health` | 200 and Gotenberg status `up` |
| `POST /api/demo` | 200 and an invoice PDF |
| `POST /api/workspace/operations/html-to-pdf` without key | 401 when the workspace key is configured |
| `POST /api/workspace/operations/html-to-pdf` with key and `files=index.html` | PDF attachment |
| `POST /api/workspace/operations/merge` with key and two PDF files | Merged PDF |
| `POST /api/workspace/operations/info` with key and one PDF | JSON document information |

Example HTML for the conversion test, saved as `index.html`:

```html
<!doctype html>
<html lang="en"><meta charset="utf-8"><title>Sample</title>
<h1>BAOSAT PDF Studio</h1><p>HTML to PDF test.</p></html>
```

## Project structure

- `src/Application` defines the operation catalog and gateway contract.
- `src/Infrastructure` implements the Gotenberg gateway, including HTTP transport, Basic Auth, and timeouts.
- `src/Web` serves the Blazor client and hosts the ASP.NET Core endpoints and Swagger UI. The OpenAPI document at `/openapi/v1.json` generates operation paths from the shared catalog.
- `src/Client` is the Blazor WebAssembly PWA from the original template.
