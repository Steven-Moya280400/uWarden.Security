using System.Net;
using System.Net.Http.Json;
using System.Security.Cryptography;
using System.Security.Cryptography.X509Certificates;
using System.Text;
using System.Text.Json.Nodes;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Hosting.Server;
using Microsoft.AspNetCore.Hosting.Server.Features;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Umbraco.Cms.Core.DependencyInjection;
using Umbraco.Extensions;
using Xunit;

namespace uWarden.Security.IntegrationTests
{
    [CollectionDefinition(Name)]
    public class UmbracoCollection : ICollectionFixture<UmbracoSite>
    {
        public const string Name = "Umbraco";
    }

    public sealed class UmbracoSite : IAsyncLifetime
    {
        public const string Management = "/umbraco/management/api/v1/";
        public const string Api = "/umbraco/uwarden-security/api/v1/";

        private static readonly string[] Pages = ["/fuzz", "/any", "/x", "/anything"];

        private const string AdminEmail = "admin@example.test";

        private readonly string _password = "Aa1!" + Convert.ToHexString(RandomNumberGenerator.GetBytes(16));
        private readonly string _root = Path.Combine(Path.GetTempPath(), "uwarden-it-" + Guid.NewGuid().ToString("N"));
        private WebApplication? _app;

        public string Address { get; private set; } = string.Empty;

        public Uri Uri => new(Address);

        public IServiceProvider Services => _app!.Services;

        public BackOfficeUser Admin { get; private set; } = null!;

        public async Task InitializeAsync()
        {
            Directory.CreateDirectory(Path.Combine(_root, "wwwroot", "media"));

            var assembly = typeof(UmbracoSite).Assembly.GetName().Name!;
            var builder = WebApplication.CreateBuilder(new WebApplicationOptions
            {
                ContentRootPath = _root,
                ApplicationName = assembly,
                EnvironmentName = "Production",
            });

            builder.Configuration.AddInMemoryCollection(new Dictionary<string, string?>
            {
                ["ConnectionStrings:umbracoDbDSN"] = $"Data Source={Path.Combine(_root, "site.sqlite.db")};Cache=Shared;Foreign Keys=True;Pooling=True",
                ["ConnectionStrings:umbracoDbDSN_ProviderName"] = "Microsoft.Data.Sqlite",
                ["Umbraco:CMS:Unattended:InstallUnattended"] = "true",
                ["Umbraco:CMS:Unattended:UnattendedUserName"] = "Admin",
                ["Umbraco:CMS:Unattended:UnattendedUserEmail"] = AdminEmail,
                ["Umbraco:CMS:Unattended:UnattendedUserPassword"] = _password,
                ["Umbraco:CMS:Global:UseHttps"] = "true",
                ["Umbraco:CMS:ModelsBuilder:ModelsMode"] = "Nothing",
                ["Umbraco:CMS:Security:AllowConcurrentLogins"] = "true",
                ["Umbraco:CMS:TypeFinder:AdditionalEntryAssemblies:0"] = assembly,
                ["Serilog:MinimumLevel:Default"] = "Error",
            });

            builder.WebHost.ConfigureKestrel(x => x.Listen(IPAddress.Loopback, 0, y => y.UseHttps(CreateCertificate())));
            builder.CreateUmbracoBuilder().AddBackOffice().AddWebsite().AddDeliveryApi().AddComposers().Build();

            _app = builder.Build();
            await _app.BootUmbracoAsync();

            _app.UseUmbraco()
                .WithMiddleware(u =>
                {
                    u.UseBackOffice();
                    u.UseWebsite();

                    u.AppBuilder.Use((context, next) => Pages.Contains(context.Request.Path.Value)
                        ? context.Response.WriteAsync("page")
                        : next(context));
                })
                .WithEndpoints(u =>
                {
                    u.UseBackOfficeEndpoints();
                    u.UseWebsiteEndpoints();
                });

            await _app.StartAsync();

            Address = _app.Services.GetRequiredService<IServer>().Features.Get<IServerAddressesFeature>()!.Addresses.First().TrimEnd('/');
            Admin = await SignInAsync(AdminEmail);
        }

        public async Task DisposeAsync()
        {
            if (_app is not null)
                await _app.DisposeAsync();

            try
            {
                Microsoft.Data.Sqlite.SqliteConnection.ClearAllPools();
                Directory.Delete(_root, recursive: true);
            }
            catch (IOException)
            {
            }
        }

        public HttpClient Anonymous()
            => new(Handler(null)) { BaseAddress = Uri };

        private static HttpClientHandler Handler(CookieContainer? cookies) => new()
        {
            AllowAutoRedirect = false,
            UseCookies = cookies is not null,
            CookieContainer = cookies ?? new CookieContainer(),
            ServerCertificateCustomValidationCallback = HttpClientHandler.DangerousAcceptAnyServerCertificateValidator,
        };

        private static X509Certificate2 CreateCertificate()
        {
            using var key = RSA.Create(2048);
            var request = new CertificateRequest("CN=127.0.0.1", key, HashAlgorithmName.SHA256, RSASignaturePadding.Pkcs1);
            using var certificate = request.CreateSelfSigned(DateTimeOffset.UtcNow.AddDays(-1), DateTimeOffset.UtcNow.AddDays(1));

            return X509CertificateLoader.LoadPkcs12(certificate.Export(X509ContentType.Pfx), null);
        }

        public async Task<Guid> CreateGroupAsync(params string[] sections)
        {
            var name = "g" + Guid.NewGuid().ToString("N");
            return Created(await Admin.SendAsync("POST", Management + "user-group", GroupBody(name, sections)));
        }

        public async Task SetSectionsAsync(Guid group, params string[] sections)
        {
            var current = JsonNode.Parse(await (await Admin.SendAsync("GET", $"{Management}user-group/{group}")).Content.ReadAsStringAsync())!.AsObject();
            current["sections"] = new JsonArray(sections.Select(x => (JsonNode)x).ToArray());
            var response = await Admin.SendAsync("PUT", $"{Management}user-group/{group}", current);
            Assert.True(response.IsSuccessStatusCode, await response.Content.ReadAsStringAsync());
        }

        public async Task<string[]> GetSectionsAsync(Guid group)
        {
            var response = await Admin.SendAsync("GET", $"{Management}user-group/{group}");
            return JsonNode.Parse(await response.Content.ReadAsStringAsync())!["sections"]!.AsArray().Select(x => (string)x!).ToArray();
        }

        public async Task<Guid> FindGroupAsync(string name)
        {
            var response = await Admin.SendAsync("GET", Management + "user-group?take=100");
            var groups = JsonNode.Parse(await response.Content.ReadAsStringAsync())!["items"]!.AsArray();
            return (Guid)groups.Single(x => string.Equals((string?)x!["name"], name, StringComparison.OrdinalIgnoreCase))!["id"]!;
        }

        public async Task<BackOfficeUser> CreateUserAsync(params Guid[] groups)
        {
            var email = $"u{Guid.NewGuid():N}@example.test";
            var id = Created(await Admin.SendAsync("POST", Management + "user", new
            {
                email,
                userName = email,
                name = "Test user",
                kind = "Default",
                userGroupIds = groups.Select(x => new { id = x }),
            }));

            var changed = await Admin.SendAsync("POST", $"{Management}user/{id}/change-password", new { newPassword = _password });
            Assert.True(changed.IsSuccessStatusCode, await changed.Content.ReadAsStringAsync());

            var enabled = await Admin.SendAsync("POST", Management + "user/enable", new { userIds = new[] { new { id } } });
            Assert.True(enabled.IsSuccessStatusCode || enabled.StatusCode == HttpStatusCode.BadRequest);

            var user = await SignInAsync(email);
            user.Id = id;
            return user;
        }

        public async Task<BackOfficeUser> CreateUserInSectionsAsync(params string[] sections)
            => await CreateUserAsync(await CreateGroupAsync(sections));

        private static object GroupBody(string name, string[] sections) => new
        {
            name,
            alias = name,
            icon = "icon-users",
            sections,
            languages = Array.Empty<string>(),
            hasAccessToAllLanguages = true,
            documentRootAccess = true,
            mediaRootAccess = true,
            elementRootAccess = true,
            fallbackPermissions = Array.Empty<string>(),
            permissions = Array.Empty<object>(),
        };

        private static Guid Created(HttpResponseMessage response)
        {
            Assert.True(response.StatusCode == HttpStatusCode.Created, response.Content.ReadAsStringAsync().Result);
            return Guid.Parse(response.Headers.GetValues("Umb-Generated-Resource").Single());
        }

        public async Task<BackOfficeUser> SignInAsync(string email)
        {
            var cookies = new CookieContainer();
            var client = new HttpClient(Handler(cookies)) { BaseAddress = Uri };

            var login = await client.PostAsJsonAsync(Management + "security/back-office/login", new { username = email, password = _password });
            Assert.True(login.IsSuccessStatusCode, $"Login: {(int)login.StatusCode} {await login.Content.ReadAsStringAsync()} {ReadLog()}");

            var verifier = Base64Url(RandomNumberGenerator.GetBytes(32));
            var redirect = Address + "/umbraco/oauth_complete";
            var query = new Dictionary<string, string>
            {
                ["client_id"] = "umbraco-back-office",
                ["response_type"] = "code",
                ["scope"] = "offline_access",
                ["redirect_uri"] = redirect,
                ["code_challenge"] = Base64Url(SHA256.HashData(Encoding.ASCII.GetBytes(verifier))),
                ["code_challenge_method"] = "S256",
                ["state"] = "s",
                ["prompt"] = "consent",
                ["access_type"] = "offline",
            };

            var authorize = await client.GetAsync(Management + "security/back-office/authorize?"
                + string.Join('&', query.Select(x => $"{x.Key}={Uri.EscapeDataString(x.Value)}")));
            Assert.True(authorize.StatusCode == HttpStatusCode.Redirect, $"Authorize: {(int)authorize.StatusCode} {await authorize.Content.ReadAsStringAsync()}");
            var code = Microsoft.AspNetCore.WebUtilities.QueryHelpers.ParseQuery(authorize.Headers.Location!.Query)["code"].ToString();

            var token = await client.PostAsync(Management + "security/back-office/token", new FormUrlEncodedContent(new Dictionary<string, string>
            {
                ["grant_type"] = "authorization_code",
                ["client_id"] = "umbraco-back-office",
                ["redirect_uri"] = redirect,
                ["code"] = code,
                ["code_verifier"] = verifier,
            }));
            var body = await token.Content.ReadAsStringAsync();
            Assert.True(token.IsSuccessStatusCode, $"Token: {(int)token.StatusCode} {body}");

            return new BackOfficeUser(client, cookies, email, (string)JsonNode.Parse(body)!["access_token"]!);
        }

        public string ReadLog()
        {
            var folder = Path.Combine(_root, "umbraco", "Logs");

            if (!Directory.Exists(folder))
                return string.Empty;

            return string.Join('\n', Directory.GetFiles(folder).Select(x =>
            {
                using var reader = new StreamReader(new FileStream(x, FileMode.Open, FileAccess.Read, FileShare.ReadWrite));
                return reader.ReadToEnd();
            }));
        }

        private static string Base64Url(byte[] value) => Convert.ToBase64String(value).TrimEnd('=').Replace('+', '-').Replace('/', '_');
    }

    public sealed class BackOfficeUser(HttpClient client, CookieContainer cookies, string email, string token)
    {
        public Guid Id { get; set; }

        public string Email => email;

        public string Token => token;

        public CookieContainer Cookies => cookies;

        public Task<HttpResponseMessage> SendAsync(string method, string path, object? body = null, string? authorization = null, Action<HttpRequestMessage>? change = null)
        {
            var request = new HttpRequestMessage(new HttpMethod(method), path);
            request.Headers.TryAddWithoutValidation("Authorization", authorization ?? $"Bearer {token}");

            if (body is not null)
                request.Content = body as HttpContent ?? JsonContent.Create(body);

            change?.Invoke(request);
            return client.SendAsync(request);
        }

        public Task<HttpResponseMessage> SendWithOnlyCookiesAsync(string method, string path, HttpContent? body = null)
            => client.SendAsync(new HttpRequestMessage(new HttpMethod(method), path) { Content = body });
    }
}
