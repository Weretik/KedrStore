# Configuration and secrets

## Sources

`Host.Api` uses the standard ASP.NET Core configuration sources. Its project has a User Secrets ID for Development; store local sensitive values in User Secrets. `Host.Jobs` also loads its own User Secrets in Development, separate from the API's. During deployment, provide sensitive values through the approved secrets/environment-variable mechanism.

Use double underscores in environment variable keys: for example, `ConnectionStrings__Default` maps to `ConnectionStrings:Default`.

## Important settings

| Setting | Purpose | Secret |
| --- | --- | --- |
| `ConnectionStrings:Default` | PostgreSQL connection for application contexts | Yes |
| `ADMIN_DEFAULT_PASSWORD` | Password used only to create the initial administrator through the migration job | Yes |
| `OneCSoap:Endpoint`, `Username`, `Password` | 1C SOAP integration | Endpoint is environment-specific; credentials are secret |
| `Telegram:BotToken`, `ChatId` | Telegram integration | Yes |
| `Sales:OneCOrderSync` | Kyiv sending window for orders to 1C (`SendingWindowStart`, `SendingWindowEnd`; defaults 07:00 and 20:00), read by `Host.Api` for the outbox tick | No |
| `Sales:OneCOrderEmployee:DefaultEmployeeId` | The 1C employee (its text code in 1C, `Магазин` by default) every order is made for ([spec sales/011](../../specs/sales/011-order-delivery-date-and-employee/README.md)); when it is empty 1C refuses the orders | No |
| `Sales:SiteOrders:CounterpartyId` | The 1C counterparty every site order is placed on (default `000001588`, «РОЗНИЦА ХАЛТУРИНА»); must exist in the synced customers, or the site order's 1C attempt fails and retries | No |
| `Cors:AllowedOrigins` / `AllowedOriginsCsv` | Allowed browser origins for the API | No, but environment-specific |
| `Identity:SessionCookies` | Cookie names, paths, lifetime, `Secure`, SameSite, and the CSRF cookie domain (`CsrfCookieDomain`, set in `appsettings.Production.json`) | No |
| `MediaStorage:PublicBaseUrl`, `Ftp:Host`, `Port`, `Username`, `Password` | Media library CDN over FTP (user with the CDN root as home); password from GCP secret `cdn-media-ftp-password`. Without it uploads answer 503 | Password only |
| `SiteRevalidation:Url`, `Secret` | «Оновити сайт зараз»: the public site origin and the secret its `/api/revalidate` checks (`KEDR_REVALIDATE_SECRET` on the site). GCP secrets `site-revalidate-url` and `site-revalidate-secret`, attached by the deploy only when both exist; without them the button answers 503 «site not connected» | Both |
| `TrustedProxy:SharedSecret` | Secret shared with the Cloudflare API proxy; enables the real client IP behind it ([Cloudflare API proxy](../deployment/cloudflare-api-proxy.md)) | Yes |
| `Identity:SessionSecurity` | Access/refresh token lifetime limits, refresh reuse grace window | No |
| `Identity:CookieSession` | Browser session cookie name, sliding lifetime, security-stamp check interval, `RequireSecure` (off only for local HTTP) | No |

Example local secret for `Host.Api`:

~~~powershell
dotnet user-secrets set "ADMIN_DEFAULT_PASSWORD" "<local-only-value>" --project src/Bootstrapper/Host.Api/Host.Api.csproj
~~~

For `Host.Jobs --job=migrate`, provide `ADMIN_DEFAULT_PASSWORD` and `ConnectionStrings:Default` through its own User Secrets or environment variables. API User Secrets are not automatically passed to the Jobs host.

Do not put real passwords, tokens, or production connection strings in `appsettings*.json`, Markdown, code, or logs. Do not print configuration values while diagnosing startup.

## Cookies and CORS

Refresh authentication uses cookies with credentials, so CORS has an explicit allow-list; wildcard origins are not used. The CSRF cookie has `Secure: true` and `SameSite: Lax`; Lax is enough because the API and the frontends share one site. In production the API is served on `api.classkedr.com.ua`, the same site as the frontends, and the CSRF cookie is set for the parent domain so the frontends can read it. Test refresh over HTTPS or make an intentional local override that is not carried into a shared environment.
