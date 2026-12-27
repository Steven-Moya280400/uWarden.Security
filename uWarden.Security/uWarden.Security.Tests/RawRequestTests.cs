using System.Diagnostics;
using System.Net.Sockets;
using System.Text;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Hosting.Server;
using Microsoft.AspNetCore.Hosting.Server.Features;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.FileProviders;
using Microsoft.Extensions.Logging;
using uWarden.Security.Configuration;
using uWarden.Security.Middlewares;
using uWarden.Security.Models;
using Xunit;

namespace uWarden.Security.Tests
{
    public class RawRequestTests
    {
        private const string Secret = "TOP-SECRET";

        private static RouteRuleModel Block(string pattern) => new() { Id = Guid.NewGuid(), Enabled = true, Action = "Block", Pattern = pattern };

        private static async Task<List<string>> SendAsync(SecurityMiddlewareOptions options, StoredConfiguration stored, params string[] requests)
        {
            var root = Directory.CreateTempSubdirectory("uwarden-raw-");

            try
            {
                Directory.CreateDirectory(Path.Combine(root.FullName, "private"));
                Directory.CreateDirectory(Path.Combine(root.FullName, "umbraco"));
                File.WriteAllText(Path.Combine(root.FullName, "private", "file.txt"), Secret);
                Directory.CreateDirectory(Path.Combine(root.FullName, "confidential"));
                File.WriteAllText(Path.Combine(root.FullName, "confidential", "file.txt"), Secret);

                var builder = WebApplication.CreateSlimBuilder();
                builder.Logging.ClearProviders();
                builder.WebHost.UseUrls("http://127.0.0.1:0");
                builder.Services.AddSingleton(Create.Provider(new FakeStore { Stored = stored }, new FakeOptions(options)));

                await using var app = builder.Build();
                app.UseMiddleware<SecurityMiddleware>();
                app.UseStaticFiles(new StaticFileOptions { FileProvider = new PhysicalFileProvider(root.FullName), ServeUnknownFileTypes = true });
                app.Run(async context =>
                {
                    await context.Request.Body.CopyToAsync(Stream.Null);
                    await context.Response.WriteAsync("other");
                });
                await app.StartAsync();

                var port = new Uri(app.Services.GetRequiredService<IServer>().Features.Get<IServerAddressesFeature>()!.Addresses.First()).Port;
                var responses = new List<string>();

                foreach (var request in requests)
                {
                    using var client = new TcpClient();
                    await client.ConnectAsync("127.0.0.1", port);
                    await using var stream = client.GetStream();
                    await stream.WriteAsync(Encoding.Latin1.GetBytes(request));
                    responses.Add(await ReadAsync(stream).WaitAsync(TimeSpan.FromSeconds(20)));
                }

                return responses;
            }
            finally
            {
                root.Delete(recursive: true);
            }
        }

        private static async Task<string> ReadAsync(Stream stream)
        {
            var response = new MemoryStream();

            try
            {
                await stream.CopyToAsync(response);
            }
            catch (IOException) when (response.Length > 0)
            {
            }

            return Encoding.Latin1.GetString(response.ToArray());
        }

        private static string Get(string target, string headers = "") => $"GET {target} HTTP/1.1\r\nHost: site.test\r\n{headers}Connection: close\r\n\r\n";

        private static readonly string[] Disguises =
        [
            "/private/file.txt", "/PRIVATE/FILE.TXT", "//private/file.txt", "///private///file.txt", "/private//file.txt", "/./private/file.txt", "/x/../private/file.txt",
            "/%70rivate/file.txt", "/%2e/private/file.txt", "/x/%2e%2e/private/file.txt", "/private%2ffile.txt", "/%2fprivate/file.txt",
            "/private%5cfile.txt", "/private\\file.txt", "/%5cprivate/file.txt", "/%5c%5cprivate%5cfile.txt", "/x%5c..%5cprivate/file.txt", "/x/..%5cprivate/file.txt",
            "/private./file.txt", "/private%20/file.txt", "/private/file.txt.", "/private/file.txt%20", "/private/file.txt::$DATA", "/private::$INDEX_ALLOCATION/file.txt",
            "/private;x=1/file.txt", "/private/file.txt?x=1", "/private/file.txt/", "/private%00/file.txt", "/privat~1/file.txt", "/PRIVAT~1/file.txt", "/%c0%afprivate/file.txt",
            "/umbraco/..%5cprivate/file.txt", "/umbraco%5c..%5cprivate/file.txt", "/umbraco/../private/file.txt", "/App_Plugins/..%5cprivate/file.txt", "http://site.test/private/file.txt", "http://site.test//private/file.txt",
        ];

        public static TheoryData<string> Protections() => new("blocked path", "exact rule", "wildcard rule");

        [Theory]
        [MemberData(nameof(Protections))]
        public async Task A_blocked_file_is_not_delivered_under_any_disguise(string protection)
        {
            var options = new SecurityMiddlewareOptions();
            var stored = StoredConfiguration.Empty;

            if (protection == "blocked path")
                options.BlockedPaths = ["/private"];
            else
                stored = new([], [], [Block(protection == "exact rule" ? "/private/file.txt" : "/private/*")]);

            Assert.Contains(Secret, (await SendAsync(new(), StoredConfiguration.Empty, Get(Disguises[0]))).Single());

            var responses = await SendAsync(options, stored, Disguises.Select(x => Get(x)).ToArray());
            var delivered = Disguises.Where((_, i) => responses[i].Contains(Secret)).ToArray();
            Assert.True(delivered.Length == 0, "Delivered: " + string.Join("  ", delivered));
        }

        [Fact]
        public async Task The_short_name_that_Windows_gives_to_a_folder_does_not_avoid_the_block()
        {
            var options = new SecurityMiddlewareOptions { BlockedPaths = ["/confidential"] };
            var responses = await SendAsync(options, StoredConfiguration.Empty, Get("/confidential/file.txt"), Get("/CONFID~1/file.txt"), Get("/confid~1/file.txt"));
            Assert.All(responses, x => Assert.DoesNotContain(Secret, x));
        }

        [Fact]
        public async Task The_filters_of_the_site_cannot_be_avoided_by_pretending_to_be_the_backoffice()
        {
            var options = new SecurityMiddlewareOptions { QueryFilteringEnabled = true, BlockedQueryPatterns = ["<script"], MethodRestrictionsEnabled = true, AllowedMethods = ["GET"] };
            var targets = new[] { "/umbraco/..%5cprivate/file.txt", "/umbraco/%2e%2e/private/file.txt", "/umbraco/..%5c..%5cprivate/file.txt" };

            foreach (var response in await SendAsync(options, StoredConfiguration.Empty, targets.Select(x => Get(x + "?q=%3Cscript")).ToArray()))
                Assert.StartsWith("HTTP/1.1 400", response);
        }

        [Fact]
        public async Task The_query_filter_sees_the_encoded_forms()
        {
            var options = new SecurityMiddlewareOptions { QueryFilteringEnabled = true, BlockedQueryPatterns = ["<script", "union select"] };
            string[] queries = ["<script", "%3cscript", "%3CSCRIPT", "<%73cript", "a=1&b=%3Cscript%3E", "q=union+select", "q=UNION%20SELECT"];

            foreach (var response in await SendAsync(options, StoredConfiguration.Empty, queries.Select(x => Get("/?" + x)).ToArray()))
                Assert.StartsWith("HTTP/1.1 400", response);
        }

        [Fact]
        public async Task The_address_of_the_visitor_cannot_be_invented()
        {
            var options = new SecurityMiddlewareOptions { IpRestrictionsEnabled = true, AllowedIps = ["10.0.0.1"] };
            string[] headers = ["X-Forwarded-For", "X-Real-IP", "Forwarded", "X-Client-IP", "CF-Connecting-IP", "True-Client-IP", "X-Originating-IP"];

            foreach (var response in await SendAsync(options, StoredConfiguration.Empty, headers.Select(x => Get("/", $"{x}: {(x == "Forwarded" ? "for=" : "")}10.0.0.1\r\n")).ToArray()))
                Assert.StartsWith("HTTP/1.1 403", response);
        }

        [Fact]
        public async Task The_size_limit_also_applies_when_the_size_is_not_declared()
        {
            var options = new SecurityMiddlewareOptions { MaxRequestBodySizeBytes = 100 };
            var responses = await SendAsync(options, StoredConfiguration.Empty,
                "POST / HTTP/1.1\r\nHost: a\r\nConnection: close\r\nContent-Length: 101\r\n\r\n",
                $"POST / HTTP/1.1\r\nHost: a\r\nConnection: close\r\nTransfer-Encoding: chunked\r\n\r\nc8\r\n{new string('a', 200)}\r\n0\r\n\r\n",
                $"POST / HTTP/1.1\r\nHost: a\r\nConnection: close\r\nTransfer-Encoding: chunked\r\n\r\n32\r\n{new string('a', 50)}\r\n0\r\n\r\n");

            Assert.StartsWith("HTTP/1.1 413", responses[0]);
            Assert.StartsWith("HTTP/1.1 413", responses[1]);
            Assert.StartsWith("HTTP/1.1 200", responses[2]);
        }

        [Fact]
        public async Task A_visitor_cannot_choose_where_a_redirect_leads_or_add_headers()
        {
            RouteRuleModel Redirect(string pattern, string target) => new() { Id = Guid.NewGuid(), Enabled = true, Action = "Redirect", Pattern = pattern, Target = target };
            var stored = new StoredConfiguration([], [], [Redirect("/go/*", "/*"), Redirect("/out/*", "https://partner.test/*"), Redirect("/mix/*", "/a*")]);
            string[] payloads =
            [
                "/evil.test", "//evil.test", "%2fevil.test", "%5cevil.test", "\\evil.test", "%5c%5cevil.test", "/%5cevil.test", "https:evil.test", "https://evil.test", "@evil.test", ".evil.test", "%09//evil.test",
                "%0d%0aX-Injected:1", "%0aX-Injected:1", "%E5%98%8A%E5%98%8DX-Injected:1", "javascript:alert(1)", "x?y=//evil.test", "x?a=%0d%0aX-Injected:1",
            ];
            var targets = payloads.SelectMany(x => new[] { "/go/" + x, "/out/" + x, "/mix/" + x }).ToArray();
            var responses = await SendAsync(new(), stored, targets.Select(x => Get(x)).ToArray());

            for (var i = 0; i < targets.Length; i++)
            {
                Assert.DoesNotContain("\nX-Injected", responses[i]);
                var line = responses[i].Split("\r\n").FirstOrDefault(x => x.StartsWith("Location: "));
                Assert.True(line is not null || responses[i].StartsWith("HTTP/1.1 400"), targets[i] + responses[i]);

                if (line is not null)
                {
                    var host = new Uri(new Uri("http://site.test/"), line["Location: ".Length..].Replace('\\', '/')).Host;
                    Assert.True(host == (targets[i].StartsWith("/out/") ? "partner.test" : "site.test"), $"{targets[i]} -> {line}");
                }
            }
        }

        [Fact]
        public async Task Thousands_of_hostile_patterns_do_not_stop_the_site()
        {
            var rules = Enumerable.Range(0, 1000).Select(i => Block("/" + string.Concat(Enumerable.Repeat("*a", 20)) + i)).ToArray();
            var warmUp = Get("/");
            var watch = new Stopwatch();
            var target = Get("/" + new string('a', 7000));
            watch.Start();
            var responses = await SendAsync(new(), new([], [], rules), warmUp, target, target);
            watch.Stop();

            Assert.All(responses, x => Assert.StartsWith("HTTP/1.1 200", x));
            Assert.True(watch.Elapsed < TimeSpan.FromSeconds(15), watch.Elapsed.ToString());
        }

        [Fact]
        public async Task Random_requests_never_cause_an_error_or_get_past_a_block()
        {
            var random = new Random(20261225);
            string[] pieces = ["/", "//", "%2f", "%5c", "\\", ".", "..", "%2e", "%2e%2e", "private", "PRIVATE", "%70rivate", "file.txt", "umbraco", "App_Plugins", "%20", "%00", ";", "x", "%c3%b1", "%ff", "~1", ":", "?", "*", "%25"];
            var targets = Enumerable.Range(0, 3000).Select(_ => "/" + string.Concat(Enumerable.Range(0, random.Next(1, 9)).Select(_ => pieces[random.Next(pieces.Length)]))).ToArray();
            var responses = await SendAsync(new() { BlockedPaths = ["/private"] }, StoredConfiguration.Empty, targets.Select(x => Get(x)).ToArray());

            for (var i = 0; i < targets.Length; i++)
            {
                Assert.False(responses[i].StartsWith("HTTP/1.1 5"), targets[i]);
                Assert.False(responses[i].Contains(Secret), targets[i]);
            }
        }
    }
}
