using NBi.Core.Injection;
using Moq;
using NBi.Core.Query;
using NBi.Core.Query.Resolver;
using NBi.Extensibility;
using NBi.Extensibility.Query;
using NUnit.Framework;

namespace NBi.CSharp.Testing.Query;

public class AssemblyQueryResolverTest
{
    private const string ConnectionString = "Server=localhost;Database=Test;Integrated Security=true;";

    [TestCase(false)]
    [TestCase(true)]
    public void Execute_AssemblyMethod_PreservesQueryAndSettings(bool isStatic)
    {
        var parameter = new QueryParameter("param", "10");
        var token = Mock.Of<IQueryTemplateVariable>(x => x.Name == "operator" && x.Value == "not in");
        var args = BuildArgs(typeof(QuerySource).Assembly.Location, isStatic, [parameter], [token]);

        var query = new QueryResolverFactory(new ServiceLocator()).Instantiate(args).Execute();

        Assert.That(query.Statement, Is.EqualTo("select 'CY 2005', 366"));
        Assert.That(query.ConnectionString, Is.EqualTo(ConnectionString));
        Assert.That(query.Parameters, Is.EqualTo(new[] { parameter }));
        Assert.That(query.TemplateTokens, Is.EqualTo(new[] { token }));
        Assert.That(query.Timeout, Is.EqualTo(TimeSpan.FromSeconds(10)));
    }

    [TestCase(false)]
    [TestCase(true)]
    public void Execute_MissingAssembly_ReportsAbsolutePath(bool absolute)
    {
        var relativePath = $"{Guid.NewGuid():N}.dll";
        var absolutePath = Path.GetFullPath(relativePath);
        var args = BuildArgs(absolute ? absolutePath : relativePath, false, [], []);

        var exception = Assert.Throws<ExternalDependencyNotFoundException>(
            () => new QueryResolverFactory(new ServiceLocator()).Instantiate(args).Execute());

        Assert.That(exception!.Message, Does.Contain(absolutePath));
    }

    private static AssemblyQueryResolverArgs BuildArgs(
        string path, bool isStatic, IQueryParameter[] parameters, IQueryTemplateVariable[] tokens)
        => new(
            path,
            typeof(QuerySource).FullName!,
            isStatic ? nameof(QuerySource.GetStaticQuery) : nameof(QuerySource.GetQuery),
            isStatic,
            new Dictionary<string, object> { ["prefix"] = "CY" },
            ConnectionString,
            parameters,
            tokens,
            TimeSpan.FromSeconds(10));

    public class QuerySource
    {
        public string GetQuery(string prefix) => GetStaticQuery(prefix);

        public static string GetStaticQuery(string prefix) => $"select '{prefix} 2005', 366";
    }
}
