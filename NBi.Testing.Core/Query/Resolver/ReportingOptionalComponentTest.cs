using System.Data;
using NBi.Core.Injection;
using NBi.Core.Query.Resolver;
using NUnit.Framework;

namespace NBi.Core.Testing.Query.Resolver;

public class ReportingOptionalComponentTest
{
    [TestCase(false)]
    [TestCase(true)]
    public void Execute_ReportingQueryWithoutPackage_IdentifiesRequiredAssembly(bool shared)
    {
        var factory = new QueryResolverFactory(new ServiceLocator());
        BaseQueryResolverArgs args = shared
            ? new SharedDataSetQueryResolverArgs(string.Empty, "reports/", "SharedSales", string.Empty, [], [], TimeSpan.Zero)
            : new ReportDataSetQueryResolverArgs(string.Empty, "reports/", "Monthly", "Sales", string.Empty, [], [], TimeSpan.Zero);
        var resolver = factory.Instantiate(args);

        var exception = Assert.Throws<InvalidOperationException>(() => resolver.Execute());

        Assert.That(exception!.Message, Does.Contain("NBi.SqlServer.Reporting.dll")
            .And.Contain("Install the NBi.SqlServer.Reporting NuGet package"));
    }

    [Test]
    public void Execute_InlineQueryWithoutReportingPackage_ReturnsQuery()
    {
        var args = new QueryResolverArgs("select 42", "catalog", [], [], TimeSpan.Zero, CommandType.Text);
        var query = new QueryResolverFactory(new ServiceLocator()).Instantiate(args).Execute();

        Assert.That(query.Statement, Is.EqualTo("select 42"));
    }
}
