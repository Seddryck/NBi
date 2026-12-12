using global::NUnit.Framework;
using Moq;
using System.Data;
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
}
