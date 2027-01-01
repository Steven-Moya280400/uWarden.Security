![uWarden.Security logo](https://raw.githubusercontent.com/Steven-Moya280400/uWarden.Security/v19/main/assets/icon.png)

# uWarden.Security

uWarden.Security moves the rules you would normally write in the IIS `web.config` into the Umbraco backoffice: redirects, blocked paths, security headers, caching, CORS, cookies and access restrictions.

You create a rule in a form, save it, and it is in use at once. There is no file to edit, no restart and no deployment.

![The redirects and blocks page in the Umbraco backoffice](https://raw.githubusercontent.com/Steven-Moya280400/uWarden.Security/v19/main/screenshots/redirects.png)

## What it manages

Everything is in a new **Security** section of the backoffice, in English and Spanish:

- [Redirects and blocks](#redirects-and-blocks)
- [Response headers](#headers)
- [Browser and CDN cache](#cache)
- [Access from other sites (CORS)](#cors)
- [Cookie protection](#cookies)
- [HTTPS, CSP, IP addresses and request filtering](#general)
- [History of changes](#history)

## Install

Add the package to your Umbraco site:

```bash
dotnet add package uWarden.Security
```

Run the site, sign in to the backoffice and open the **Security** section. The package registers itself and creates its database tables, so there is nothing to add to `Program.cs`.

It installs [uCommons.Core](https://www.nuget.org/packages/uCommons.Core) with it, the common base of its rules, history and backoffice pages.

Administrators get access automatically. To give it to someone else, add the **Security** section to their group in **Users > User groups**. Do it with care: whoever has the section can redirect or block any page of the site.

The uWarden.Security major version matches the Umbraco major version:

| Umbraco | uWarden.Security | .NET |
| --- | --- | --- |
| 14 | 14.x | 8 |
| 15 | 15.x | 9 |
| 16 | 16.x | 9 |
| 17 | 17.x | 10 |
| 18 | 18.x | 10 |
| 19 | 19.x | 11 |

### What changes after installing

These headers are sent from the first start, and you can change them on the **General** page:

```http
X-Content-Type-Options: nosniff
X-Frame-Options: SAMEORIGIN
Referrer-Policy: strict-origin-when-cross-origin
Permissions-Policy: camera=(), microphone=(), geolocation=()
```

`X-Powered-By` is removed when the application adds it, but not when [IIS does](#good-to-know). Everything else is off until you turn it on.

## Redirects and blocks

Click **Create rule**, choose whether to redirect or block, and enter the path. A `*` matches any text, and each `*` in the target is replaced by what the matching `*` of the path captured.

![Editing the rule that moves the blog to the news section](https://raw.githubusercontent.com/Steven-Moya280400/uWarden.Security/v19/main/screenshots/redirect-edit.png)

These are the rules in the first screenshot, and what they do:

| Path | Action | Target | Request | Response |
| --- | --- | --- | --- | --- |
| `/about-us` | Redirect 301 | `/about` | `/about-us?ref=mail` | Goes to `/about?ref=mail` |
| `/blog/*` | Redirect 301 | `/news/*` | `/blog/2024/hello` | Goes to `/news/2024/hello` |
| `/shop/*` | Redirect 302 | `https://shop.example.com/*` | `/shop/cart` | Goes to `https://shop.example.com/cart` |
| `/summer-2023/*` | Block 410 | | `/summer-2023/offer` | 410 Gone |
| `/wp-*` | Block 404 | | `/wp-login.php` | 404 Not Found |
| `/feed/*` | Block 403, only for POST, PUT and DELETE | | `POST /feed/news` | 403 Forbidden; a GET still works |

Rules run from lowest to highest order and only the first match applies. A redirect that would never end is rejected when you save it. Use 302 while testing, because browsers remember a 301.

### Moving a rule from web.config

This IIS rule:

```xml
<rule name="Blog moved to news" stopProcessing="true">
  <match url="^blog/(.*)" />
  <action type="Redirect" url="/news/{R:1}" redirectType="Permanent" />
</rule>
```

becomes this one in the backoffice:

| Field | Value |
| --- | --- |
| Name | Blog moved to news |
| Action | Redirect |
| Path | `/blog/*` |
| Target | `/news/*` |
| Response code | 301 |

Existing `web.config` rules are not imported, and IIS applies them before the request reaches Umbraco. Remove each one after creating it in the backoffice.

## Headers

Set, add or remove response headers, for the whole site or only for some paths or content types.

![The response headers page](https://raw.githubusercontent.com/Steven-Moya280400/uWarden.Security/v19/main/screenshots/headers.png)

| Goal | Header | Action | Value | Path | Content type |
| --- | --- | --- | --- | --- | --- |
| Keep a folder out of search engines | `X-Robots-Tag` | Set | `noindex` | `/internal/*` | |
| Isolate your pages from the windows that open them | `Cross-Origin-Opener-Policy` | Set | `same-origin` | | `text/html` |
| Hide a header that the application adds | `X-Generator` | Remove | | | |

Every rule that matches applies, from lowest to highest order.

## Cache

Decide how long browsers and CDNs keep each response.

![The cache page](https://raw.githubusercontent.com/Steven-Moya280400/uWarden.Security/v19/main/screenshots/cache.png)

| Goal | Path | Content type | Who can keep it | Duration | `Cache-Control` sent |
| --- | --- | --- | --- | --- | --- |
| Keep media for 30 days | `/media/*` | | Anyone | `2592000` | `public, max-age=2592000` |
| Never store account pages | `/account/*` | | Nobody | | `no-store` |
| Always check for a newer version of a page | | `text/html` | Anyone, but checking every time | | `no-cache` |

Only the first match applies, so put the specific rules first. Responses with cookies, for signed-in members or in preview are never shared.

## CORS

Choose which other sites can call yours from the browser.

![The CORS page](https://raw.githubusercontent.com/Steven-Moya280400/uWarden.Security/v19/main/screenshots/cors.png)

For example, to let an app at `https://app.example.com` read your content through the Delivery API:

| Field | Value |
| --- | --- |
| Name | App with the Delivery API |
| Allowed origins | `https://app.example.com` |
| Path | `/umbraco/delivery/*` |
| Allowed methods | GET |
| Allowed request headers | `Api-Key` and `Accept-Language`, one per line |
| Remember the permission (seconds) | `600` |

The app can then make this call, and scripts from other sites cannot read the response:

```js
const response = await fetch('https://www.example.com/umbraco/delivery/api/v2/content', {
  headers: { 'Accept-Language': 'en-US' },
});
const { items } = await response.json();
```

When several policies match, the one with the most specific path applies.

## Cookies

Add `Secure`, `HttpOnly` and `SameSite` to the cookies the site sends, without changing the code that creates them.

![The cookies page](https://raw.githubusercontent.com/Steven-Moya280400/uWarden.Security/v19/main/screenshots/cookies.png)

| Order | Cookie name | Protections | Why |
| --- | --- | --- | --- |
| 10 | `consent*` | Secure, SameSite=Lax | The page needs to read it, so it cannot be HttpOnly |
| 20 | `*` | Secure, HttpOnly, SameSite=Lax | Every other cookie |

With these rules, a cookie that the site sends as `cart=42; path=/` reaches the browser as:

```http
Set-Cookie: cart=42; path=/; secure; samesite=lax; httponly
```

Only the first match applies. `Secure` and `HttpOnly` are never removed from a cookie that already has them, and a `SameSite=Lax` rule does not weaken a cookie that is already `Strict`. The session cookie of the backoffice is never changed.

## General

The settings that apply to the whole site.

![The HTTPS settings of the General page](https://raw.githubusercontent.com/Steven-Moya280400/uWarden.Security/v19/main/screenshots/general.png)

| Goal | Setting | Example |
| --- | --- | --- |
| Always use HTTPS | **Redirect to HTTPS** | |
| Make browsers remember to use HTTPS | **HSTS** | Start with `300` seconds, then raise it to `31536000` |
| Limit where scripts, styles and images come from | **CSP**, with **Test mode** first | `default-src 'self'; img-src 'self' data:` |
| Open the site only to your office | **Restrict by IP address**, **Allowed addresses** | `203.0.113.10` or `10.0.0.0/8` |
| Close a folder and everything under it | **Blocked paths** | `/private` |
| Accept only some HTTP methods | **Restrict HTTP methods** | GET, HEAD and POST |
| Reject suspicious query strings | **Filter the query string** | `<script` |
| Limit the size of uploads | **Maximum request size (MB)** | `20` |

In test mode, the browser reports in its console what the CSP would block, without blocking it.

## History

Who changed what, and when, with the value before and after. It cannot be edited or deleted from the backoffice.

![The history of changes](https://raw.githubusercontent.com/Steven-Moya280400/uWarden.Security/v19/main/screenshots/history.png)

## Configuration

Most sites need no configuration. If you want to, set the starting values of the **General** page in `appsettings.json`. What you save in the backoffice takes precedence:

```json
{
  "uWarden": {
    "Security": {
      "EnforceHttps": true,
      "HstsEnabled": true,
      "HstsMaxAge": 300,
      "CspEnabled": true,
      "CspReportOnly": true,
      "ContentSecurityPolicy": "default-src 'self'; img-src 'self' data:",
      "BlockedPaths": [ "/private", "/backup" ],
      "QueryFilteringEnabled": true,
      "BlockedQueryPatterns": [ "<script" ],
      "MaxRequestBodySizeBytes": 20971520,
      "CustomHeaders": {
        "X-Environment": "production"
      }
    }
  }
}
```

These options can only be set here:

| Option | Default | Description |
| --- | --- | --- |
| `Enabled` | `true` | Turns the whole package on or off. |
| `SafeMode` | `false` | Ignores everything saved in the backoffice and uses only `appsettings.json`. |
| `CspIncludesBackOffice` | `false` | Also applies the Content Security Policy to the backoffice. |
| `CustomHeaders` | `{}` | Extra response headers for the whole site, including the backoffice. |

### Locked out?

The rules never affect the backoffice, and the package rejects IP restrictions that would lock you out when you save them. If you still lose access, for example because your address changed, turn on safe mode, correct the setting and turn it off again:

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

- **Backoffice:** the HTTPS redirect, IP restrictions, maximum request size and general security headers also apply to it. The rules, method restrictions and query string filtering do not.
- **Proxies and CDNs:** if the site is behind one, configure [forwarded headers](https://learn.microsoft.com/aspnet/core/host-and-deploy/proxy-load-balancer) in the application. Otherwise, IP restrictions see the address of the proxy, and the HTTPS redirect may loop.
- **IIS limits:** headers that IIS adds after the application, such as `Server` and `X-Powered-By: ASP.NET`, cannot be removed from here, and the maximum request size cannot exceed the one in IIS (30 MB by default).
- **Several servers:** changes reach the other servers through Umbraco's own cache refreshers.
- **If the database fails:** the last known rules stay in use, and the package tries again 30 seconds later.
- **Uninstalling** the package does not delete its database tables.

## Contributing

Bug reports, ideas and pull requests are welcome in [GitHub issues](https://github.com/Steven-Moya280400/uWarden.Security/issues). Say which Umbraco and uWarden.Security versions you run.

| Folder in `uWarden.Security/` | What it is |
| --- | --- |
| `uWarden.Security` | The package. The backoffice client is in `Client/`. |
| `uWarden.Security.Web` | An Umbraco site to try it. |
| `uWarden.Security.Tests` | Unit tests. |
| `uWarden.Security.IntegrationTests` | Integration tests against a real Umbraco site. |

```bash
dotnet build uWarden.Security/uWarden.Security/uWarden.Security.csproj
```

```bash
dotnet test uWarden.Security/uWarden.Security.Tests
```

## License

uWarden.Security is licensed under the [MIT License](https://github.com/Steven-Moya280400/uWarden.Security/blob/v19/main/LICENSE).
