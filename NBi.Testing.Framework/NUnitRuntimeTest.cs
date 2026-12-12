using global::NUnit.Framework;
using global::NUnit.Framework.Interfaces;
using Moq;
using System.Data;
using NBi.NUnit.Runtime.Embed;
using NBi.NUnit.Runtime.Embed.Filter;
using NBi.Core.Analysis.Member;
using NBi.Core.Configuration;
using NBi.Core.Injection;
using NBi.Core.Query.Execution;
using NBi.Core.ResultSet;
using NBi.Core.Variable;
using NBi.Extensibility.Query;
using NBi.Extensibility.Resolving;
using NBi.Model.Xml;
using MembersContainConstraint = NBi.NUnit.Member.ContainConstraint;
using MembersEquivalentToConstraint = NBi.NUnit.Member.EquivalentToConstraint;
using StructureContainConstraint = NBi.NUnit.Structure.ContainConstraint;
using TestCaseFactory = NBi.NUnit.TestCaseFactory;

namespace NBi.Framework.Testing;

[TestFixture]
[NonParallelizable]
public class NUnitRuntimeTest
{
    private const string Rows = """
        <row><cell>1</cell><cell>10</cell></row>
        <row><cell>2</cell><cell>20</cell></row>
        """;

    private const string ExpectedResultSet = "<result-set>" + Rows + "</result-set>";
    private const string LookupJoin = "<join><mapping candidate='#0' reference='#0' type='numeric'/></join>";

    [TestCase("<row-count><equal>2</equal></row-count>", TestStatus.Passed)]
    [TestCase("<row-count><less-than>3</less-than></row-count>", TestStatus.Passed)]
    [TestCase("<row-count not='true'><equal>3</equal></row-count>", TestStatus.Passed)]
    [TestCase("<row-count not='true'><equal>2</equal></row-count>", TestStatus.Failed)]
    [TestCase("<row-count><equal>3</equal></row-count>", TestStatus.Failed, "count of rows")]
    [TestCase("<unique-rows/>", TestStatus.Passed)]
    [TestCase("<all-rows><predicate operand='#0' type='numeric'><more-than>0</more-than></predicate></all-rows>", TestStatus.Passed)]
    [TestCase("<no-rows><predicate operand='#0' type='numeric'><more-than>2</more-than></predicate></no-rows>", TestStatus.Passed)]
    [TestCase("<some-rows><predicate operand='#0' type='numeric'><more-than>1</more-than></predicate></some-rows>", TestStatus.Passed)]
    [TestCase("<single-row><predicate operand='#0' type='numeric'><more-than>1</more-than></predicate></single-row>", TestStatus.Passed)]
    [TestCase("<equal-to>" + ExpectedResultSet + "</equal-to>", TestStatus.Passed)]
    [TestCase("<subset-of>" + ExpectedResultSet + "</subset-of>", TestStatus.Passed)]
    [TestCase("<superset-of>" + ExpectedResultSet + "</superset-of>", TestStatus.Passed)]
    [TestCase("<intersection-of>" + ExpectedResultSet + "</intersection-of>", TestStatus.Passed)]
    [TestCase("<lookup-exists>" + LookupJoin + ExpectedResultSet + "</lookup-exists>", TestStatus.Passed)]
    [TestCase("<lookup-exists>" + LookupJoin + "<result-set><row><cell>9</cell><cell>10</cell></row></result-set></lookup-exists>", TestStatus.Failed)]
    [TestCase("<lookup-matches>" + LookupJoin + "<inclusion><mapping candidate='#1' reference='#1' type='numeric'/></inclusion>" + ExpectedResultSet + "</lookup-matches>", TestStatus.Passed)]
    [TestCase("<row-count><filter><predicate operand='#0' type='numeric'><more-than>1</more-than></predicate></filter><equal>50%</equal></row-count>", TestStatus.Passed)]
    [TestCase("<row-count><filter><predicate operand='#0' type='numeric'><more-than>1</more-than></predicate></filter><equal>75%</equal></row-count>", TestStatus.Failed, "50%")]
    public void Execute_NbitsAssertion_ReturnsNUnitResult(string assertion, TestStatus status, string? message = null)
    {
        const string testName = "Inline assertion";
        var directory = Directory.CreateTempSubdirectory();
        try
        {
            var config = Path.Combine(directory.FullName, "suite.config");
            File.WriteAllText(config, """
                <configuration>
                  <configSections>
                    <section name="nbi" type="NBi.NUnit.Runtime.NBiSection, NBi.NUnit.Runtime" />
                  </configSections>
                  <nbi testSuite="suite.nbits" />
                </configuration>
                """);
            File.WriteAllText(Path.Combine(directory.FullName, "suite.nbits"), $"""
                <testSuite name="NUnit runtime" xmlns="http://NBi/TestSuite">
                  <test name="{testName}">
                    <system-under-test><result-set>{Rows}</result-set></system-under-test>
                    <assert>{assertion}</assert>
                  </test>
                </testSuite>
                """);

            var run = new Engine().Execute(config, new NBiNameFilter(testName));
            var result = LeafResults(run).Single();
            Assert.That(result.Test.Name, Is.EqualTo(testName), result.Message);
            Assert.That(result.ResultState.Status, Is.EqualTo(status), result.Message);
            Assert.That(result.ResultState.Label, Is.Not.EqualTo("Error"), result.Message);
            if (message is not null)
                Assert.That(result.Message, Does.Contain(message));
        }
        finally
        {
            directory.Delete(recursive: true);
        }
    }

    [Test]
    public void Execute_EqualToDirectQuery_AppliesExpectedColumnTransformation()
    {
        var suite = XmlModelSerializer.Deserialize<TestSuiteXml>("""
            <testSuite name="Expected query transformation" xmlns="http://NBi/TestSuite">
              <test name="Transform expected query rows">
                <system-under-test><result-set><row><cell>4</cell></row></result-set></system-under-test>
                <assert>
                  <equal-to>
                    <column index="0" role="key" type="numeric">
                      <transform language="ncalc" original-type="numeric">value * 2</transform>
                    </column>
                    <query connection-string="stub">select 2</query>
                  </equal-to>
                </assert>
              </test>
            </testSuite>
            """);

        using var expected = new DataSet();
        var table = expected.Tables.Add();
        table.Columns.Add("value", typeof(int));
        table.Rows.Add(2);

        var engine = new Mock<IExecutionEngine>(MockBehavior.Strict);
        engine.Setup(queryEngine => queryEngine.Execute()).Returns(expected);
        var engineFactory = new Mock<ExecutionEngineFactory>(MockBehavior.Strict);
        engineFactory.Setup(factory => factory.Instantiate(It.Is<IQuery>(query => query.Statement == "select 2")))
            .Returns(engine.Object);
        var serviceLocator = new Mock<ServiceLocator> { CallBase = true };
        serviceLocator.Setup(locator => locator.GetExecutionEngineFactory()).Returns(engineFactory.Object);

        var test = suite.Tests.Single();
        var factory = new TestCaseFactory(Configuration.Default, new Dictionary<string, IVariable>(), serviceLocator.Object);
        var testCase = factory.Instantiate(test.Systems.Single(), test.Constraints.Single());

        Assert.That(testCase.SystemUnderTest, testCase.Constraint);
        engine.Verify(queryEngine => queryEngine.Execute(), Times.Once);
    }

    [TestCase("First", true)]
    [TestCase("Unknown", false)]
    public void MembersContain_ApplyTo_ComparesMemberCaptions(string expected, bool success)
    {
        var members = new MemberResult();
        members.Add(new Member("[First]", "First", 1, 0));
        var constraint = new MembersContainConstraint(expected);

        Assert.That(constraint.ApplyTo(members).IsSuccess, Is.EqualTo(success));
    }

    [Test]
    public void MembersEquivalentTo_ApplyTo_ReadsCaptionsFromWrappedRows()
    {
        using var table = new DataTable();
        table.Columns.Add("Caption", typeof(string));
        table.Columns.Add("Ignored", typeof(string));
        table.Rows.Add("First", "Other value");
        table.Rows.Add(DBNull.Value, "Another value");
        using var wrappedRows = new DataTableResultSet(table);
        var resolver = new Mock<IResultSetResolver>();
        resolver.Setup(expected => expected.Execute()).Returns(wrappedRows);

        var members = new MemberResult();
        members.Add(new Member("[First]", "First", 1, 0));
        members.Add(new Member("[Empty]", string.Empty, 2, 0));
        var constraint = new MembersEquivalentToConstraint(resolver.Object);

        Assert.That(constraint.ApplyTo(members).IsSuccess, Is.True);
    }

    [TestCase("FIRST", true)]
    [TestCase("Unknown", false)]
    public void StructureContain_ApplyTo_HonorsIgnoreCase(string expected, bool success)
    {
        var constraint = new StructureContainConstraint(expected).IgnoreCase;

        Assert.That(constraint.ApplyTo(new[] { "First" }).IsSuccess, Is.EqualTo(success));
    }

    [Test]
    public void Execute_CustomFlatFileParser_PassesAllCases()
    {
        var config = Path.Combine(TestContext.CurrentContext.TestDirectory, "Resources", "CustomFlatFileParser", "CustomFlatFileParser.nbits.config");
        var results = LeafResults(new Engine().Execute(config)).ToArray();

        Assert.That(results, Has.Length.EqualTo(3));
        Assert.That(results.Select(test => test.ResultState.Status), Is.All.EqualTo(TestStatus.Passed),
            string.Join(Environment.NewLine, results.Select(test => $"{test.Name}: {test.ResultState} {test.Message}")));
    }

    private static IEnumerable<ITestResult> LeafResults(ITestResult result)
        => result.HasChildren ? result.Children.SelectMany(LeafResults) : [result];
}
