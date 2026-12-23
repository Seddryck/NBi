using NBi.Core.Api.Authentication;
using NBi.Extensibility.Resolving;
using RestSharp;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Net;
using System.Text;
using System.Threading.Tasks;

namespace NBi.Core.Api.Rest;

public class RestEngine
{
    public IAuthentication Authentication { get; }
    public IScalarResolver<string> BaseUrl { get; }
    public IScalarResolver<string> Path { get; }
    public IEnumerable<ParameterRest> Parameters { get; }
    public IEnumerable<SegmentRest> Segments { get; } = [];
    public IEnumerable<HeaderRest> Headers { get; } = [];

    public RestEngine(IAuthentication authentication, IScalarResolver<string> baseUrl, IScalarResolver<string> path, IEnumerable<ParameterRest> parameters, IEnumerable<SegmentRest> segments, IEnumerable<HeaderRest> headers)
        => (Authentication, BaseUrl, Path, Parameters, Segments, Headers) = (authentication, baseUrl, path, parameters ?? [], segments ?? [], headers ?? []);

    public string Execute()
    {
        var baseUrl = BaseUrl.Execute() ?? string.Empty;
        var options = new RestClientOptions(baseUrl);
        Authentication.Configure(options);
        using var client = new RestClient(options);
        var path = Path?.Execute() ?? string.Empty;
        var request = new RestRequest(path, Method.Get);

        foreach (var parameter in Parameters)
        {
            request.AddParameter(
                parameter.Name.Execute() ?? throw new NullReferenceException()
                , parameter.Value.Execute() ?? string.Empty
            );
        }

        foreach (var segment in Segments)
        {
            request.AddUrlSegment(
                segment.Name.Execute() ?? throw new NullReferenceException()
                , segment.Value.Execute() ?? string.Empty
            );
        }

        foreach (var header in Headers)
        {
            request.AddHeader(
                header.Name.Execute() ?? throw new NullReferenceException()
                , header.Value.Execute() ?? string.Empty
            );
        }

        var response = client.Execute(request);
        return response.Content!;
    }
}
