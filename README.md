# uWarden.Security

Manage redirects, blocked paths, security headers, caching, CORS, cookies and access restrictions from the Umbraco backoffice, instead of editing IIS rules in `web.config`.

Changes take effect as soon as you save them, without restarting the site or deploying again.

## Features

Everything is in a new **Security** section of the backoffice, available in English and Spanish:

| Page | What it does |
|---|---|
| **Redirects and blocks** | Redirects (301, 302, 307, 308) and blocked paths (403, 404, 410), with `*` wildcards and optional HTTP methods. Redirects that would loop are rejected. |
| **Headers** | Sets, adds or removes response headers, by path and content type. |
| **Cache** | Sets `Cache-Control` for browsers and CDNs, by path and content type. |
| **CORS** | Chooses which other sites can call yours from the browser, for example an app that uses the Delivery API. |
| **Cookies** | Adds `Secure`, `HttpOnly` and `SameSite` to the cookies the site sends. |
| **General** | HTTPS redirect, HSTS, common security headers, Content Security Policy, IP restrictions, blocked paths, allowed HTTP methods, query string filtering and maximum request size. |
| **History** | Who changed what, and when. |

## Requirements

- Umbraco 14
- .NET 8

The major version of the package matches the major version of Umbraco: 14.x is for Umbraco 14.

Node.js is **not** needed to use the package, only to build it from source.

## Installation

1. Add the package to your Umbraco project:

   ```shell
   dotnet add package uWarden.Security --prerelease
   ```

   `--prerelease` is needed while the package is in beta.

2. Start the site. The package registers itself and creates its database tables, so there is nothing to add to `Program.cs`.

3. Sign in to the backoffice and open the **Security** section. If you were already signed in, reload the page.

The Administrators group gets access automatically. To give it to others, add the **Security** section to their group in **Users > User groups**.

### What changes after installing

These defaults apply from the first start. You can change them on the **General** page:

- `X-Content-Type-Options: nosniff`
- `X-Frame-Options: SAMEORIGIN`
- `Referrer-Policy: strict-origin-when-cross-origin`
- `Permissions-Policy: camera=(), microphone=(), geolocation=()`
- The `X-Powered-By` header is removed when the application adds it

Everything else is off until you turn it on.

## Examples

### Redirects

| Path | Target | Result |
|---|---|---|
| `/about-us` | `/about` | Redirects a single page |
| `/blog/*` | `/news/*` | `/blog/2024/hello` goes to `/news/2024/hello` |
| `/shop/*` | `https://shop.example.com/*` | Moves a whole folder to another domain |

Each `*` in the target is replaced by the text that the matching `*` of the path captured. The query string is kept. Use 302 while testing, because browsers remember a 301.

### Cache

To let browsers and CDNs keep media files for 30 days, create a rule with the path `/media/*`, the **Anyone** option and a duration of `2592000` seconds.

## How it works

The package adds a middleware at the start of the Umbraco pipeline. Each request goes through these steps, and the first one that answers ends it:

1. Redirect to HTTPS
2. IP restrictions
3. Blocked paths
4. CORS
5. Redirects and blocks
6. Allowed HTTP methods
7. Query string filtering
8. Maximum request size

Cookie, cache and header rules are applied to the response, just before it is sent.

- **Order:** rules run from lowest to highest order. In redirects, cache and cookies, only the first match applies. Every header rule that matches applies. In CORS, the policy with the most specific path wins.
- **Performance:** the rules are kept in memory and are read from the database again only when something changes.
- **Several servers:** changes are sent to the other servers through Umbraco's own cache refreshers.
- **If the database fails:** the last known rules stay in use, and the package tries again 30 seconds later.

### The backoffice stays accessible

Redirects and blocks, header, cache, CORS and cookie rules, method restrictions and query string filtering do not affect the backoffice. The HTTPS redirect, IP restrictions, maximum request size and general security headers do. The Content Security Policy does not, unless you set `CspIncludesBackOffice`.

When you save the general settings, the package rejects IP restrictions that would lock you out, and only lets you turn on the HTTPS redirect if you are using HTTPS.

## Configuration

`appsettings.json` is optional. It sets the starting values of the **General** page, and values saved in the backoffice take precedence over it:

```json
{
  "uWarden": {
    "Security": {
      "HstsEnabled": true,
      "HstsMaxAge": 300,
      "BlockedPaths": [ "/private" ]
    }
  }
}
```

These options can only be set here:

| Option | Default | Description |
|---|---|---|
| `Enabled` | `true` | Turns the whole package on or off. |
| `SafeMode` | `false` | Ignores everything saved in the backoffice and uses only `appsettings.json`. |
| `CspIncludesBackOffice` | `false` | Also applies the Content Security Policy to the backoffice. |
| `CustomHeaders` | `{}` | Extra response headers for the whole site, including the backoffice, as name and value pairs. |

### Locked out?

Turn on safe mode to get back in, then correct the rule or setting and turn it off again:

```json
{
  "uWarden": {
    "Security": {
      "SafeMode": true
    }
  }
}
```

## Good to know

- **Proxies and CDNs:** if the site is behind one, configure [forwarded headers](https://learn.microsoft.com/aspnet/core/host-and-deploy/proxy-load-balancer) in the application. Otherwise, IP restrictions see the address of the proxy, and the HTTPS redirect may loop.
- **IIS still has its own limits:** headers that IIS adds after the application, such as `Server`, cannot be removed from here, and the maximum request size cannot exceed the one in IIS (30 MB by default).
- **Existing `web.config` rules are not imported.** IIS keeps applying them before the request reaches Umbraco, so remove each one after creating it again in the backoffice.
- **HSTS and CSP:** start HSTS with a short duration, and CSP in test mode, because browsers remember the first and the second can break pages.
- **Uninstalling** the package does not delete its database tables.

## Building from source

You need the .NET 8 SDK and Node.js. The build also installs the npm dependencies and compiles the backoffice client:

```shell
dotnet build uWarden.Security/uWarden.Security/uWarden.Security.csproj
dotnet pack uWarden.Security/uWarden.Security/uWarden.Security.csproj -c Release
```

| Folder in `uWarden.Security/` | Contents |
|---|---|
| `uWarden.Security` | The package. The backoffice client is in `Client/`. |
| `uWarden.Security.Web` | Umbraco site to try it |
| `uWarden.Security.Tests` | Unit tests |
| `uWarden.Security.IntegrationTests` | Integration tests |

Opening the whole solution (`.slnx`) needs the .NET SDK 9.0.200 or later.

## License

[MIT](https://github.com/Steven-Moya280400/uWarden.Security/blob/main/LICENSE)
