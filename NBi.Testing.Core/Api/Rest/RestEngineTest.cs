using NBi.Core.Api.Authentication;
using NBi.Core.Api.Rest;
using NBi.Core.Scalar.Resolver;
using NUnit.Framework;
using RestSharp;
using System.Net;
using System.Net.Sockets;
using System.Text;

namespace NBi.Core.Testing.Api.Rest;

public class RestEngineTest
{
    private static LiteralScalarResolver<string> Literal(string value) => new(value);

    private static IEnumerable<TestCaseData> Authentications()
    {
        yield return new TestCaseData(new Anonymous(), null, null).SetName("Execute_Anonymous_CorrectResponse");
        yield return new TestCaseData(new ApiKey(Literal("secret")), "apiKey", "secret").SetName("Execute_DefaultApiKey_CorrectResponse");
        yield return new TestCaseData(new ApiKey(Literal("X-Api-Key"), Literal("secret")), "X-Api-Key", "secret").SetName("Execute_CustomApiKey_CorrectResponse");
        yield return new TestCaseData(new HttpBasic(Literal("user"), Literal("password")), "Authorization", "Basic dXNlcjpwYXNzd29yZA==").SetName("Execute_HttpBasic_CorrectResponse");
        yield return new TestCaseData(new OAuth2(Literal("token")), "Authorization", "OAuth token").SetName("Execute_DefaultOAuth2_CorrectResponse");
        yield return new TestCaseData(new OAuth2(Literal("token"), Literal("Bearer")), "Authorization", "Bearer token").SetName("Execute_CustomOAuth2_CorrectResponse");
    }

    [TestCaseSource(nameof(Authentications))]
    public async Task Execute_AuthenticationAndRequestParts_CorrectResponse(IAuthentication authentication, string? header, string? value)
    {
        using var listener = new TcpListener(IPAddress.Loopback, 0);
        listener.Start();
        var port = ((IPEndPoint)listener.LocalEndpoint).Port;
        var engine = new RestEngine(authentication, Literal($"http://127.0.0.1:{port}/"), Literal("items/{id}"),
            [new ParameterRest(Literal("name"), Literal("a b"))],
            [new SegmentRest(Literal("id"), Literal("42"))],
            [new HeaderRest(Literal("X-Request"), Literal("test"))]);

        var execution = Task.Run(engine.Execute);
        using var timeout = new CancellationTokenSource(TimeSpan.FromSeconds(10));
        using var connection = await listener.AcceptTcpClientAsync(timeout.Token);
        using var stream = connection.GetStream();
        using var reader = new StreamReader(stream, Encoding.ASCII);
        var requestLine = await reader.ReadLineAsync(timeout.Token);
        var headers = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
        while (await reader.ReadLineAsync(timeout.Token) is { Length: > 0 } line)
        {
            var separator = line.IndexOf(':');
            headers.Add(line[..separator], line[(separator + 1)..].Trim());
        }

        await stream.WriteAsync(Encoding.ASCII.GetBytes("HTTP/1.1 200 OK\r\nContent-Type: application/json\r\nContent-Length: 11\r\nConnection: close\r\n\r\n{\"ok\":true}"), timeout.Token);
        var result = await execution.WaitAsync(timeout.Token);

        Assert.Multiple(() =>
        {
            Assert.That(requestLine, Is.EqualTo("GET /items/42?name=a%20b HTTP/1.1"));
            Assert.That(headers["X-Request"], Is.EqualTo("test"));
            if (header is null)
                Assert.That(headers.ContainsKey("Authorization"), Is.False);
            else
                Assert.That(headers[header], Is.EqualTo(value));
            Assert.That(result, Is.EqualTo("{\"ok\":true}"));
        });
    }

    [Test]
    public void Configure_NtlmCurrentUser_UsesDefaultCredentials()
    {
        IAuthentication authentication = new NtlmCurrentUser();
        var options = new RestClientOptions();
        authentication.Configure(options);
        Assert.That(options.UseDefaultCredentials, Is.True);
    }

    [Test]
    public void Configure_NtlmUserPassword_UsesExplicitCredentials()
    {
        IAuthentication authentication = new NtlmUserPassword(Literal("domain\\user"), Literal("password"));
        var options = new RestClientOptions();
        authentication.Configure(options);
        Assert.That(options.Credentials, Is.TypeOf<NetworkCredential>());
        var credential = (NetworkCredential)options.Credentials!;
        Assert.Multiple(() =>
        {
            Assert.That(options.UseDefaultCredentials, Is.False);
            Assert.That(credential.UserName, Is.EqualTo("domain\\user"));
            Assert.That(credential.Password, Is.EqualTo("password"));
        });
    }
}
