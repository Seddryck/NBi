using System.IO;
using NBi.NUnit.Runtime;
using NBi.Model.Xml;
using NUnit.Framework;
using System.Diagnostics;
using System.Linq;
using System.Text.Json;
using NBi.Framework;
using NBi.Core;
using System.Collections.Generic;
using NBi.Core.Configuration;
using NBi.Core.Variable;
using System;

namespace NBi.Testing.Acceptance
{
    
    public abstract class BaseRuntimeOverrider
    {
        [OneTimeSetUp]
        public void SetupMethods()
        {
            //Set environment variable
            Environment.SetEnvironmentVariable("FirstJanuary2015", "2015-01-01", EnvironmentVariableTarget.Process);
            Environment.SetEnvironmentVariable("ConnStrAdvWorksCloud", ConnectionStringReader.GetSqlClient(), EnvironmentVariableTarget.Process);
            Environment.SetEnvironmentVariable("AcceptanceOdbcSql", ConnectionStringReader.GetOdbcSql(), EnvironmentVariableTarget.Process);
            Environment.SetEnvironmentVariable("AcceptanceOleDbSql", ConnectionStringReader.GetOleDbSql(), EnvironmentVariableTarget.Process);
        }

        [OneTimeTearDown]
        public virtual void TearDownMethods()
        {
            //Delete environment variable
            Environment.SetEnvironmentVariable("FirstJanuary2015", null, EnvironmentVariableTarget.Process);
            Environment.SetEnvironmentVariable("ConnStrAdvWorksCloud", null, EnvironmentVariableTarget.Process);
            Environment.SetEnvironmentVariable("AcceptanceOdbcSql", null, EnvironmentVariableTarget.Process);
            Environment.SetEnvironmentVariable("AcceptanceOleDbSql", null, EnvironmentVariableTarget.Process);

        }

        public virtual void RunPositiveTestSuite(string filename)
        {
            var ignoredTests = new List<string>();
            var testSuite = new TestSuiteOverrider(@"Positive\" + filename);

            //First retrieve the NUnit TestCases with base class (NBi.NUnit.Runtime)
            //These NUnit TestCases are defined in the Test Suite file
            var tests = testSuite.GetTestCases();

            //Execute the NUnit TestCases one by one
            foreach (var testCaseData in tests)
            {
                var test = (TestXml)testCaseData.Arguments[0];
                var testName = (string)testCaseData.Arguments[1];
                var localVariables = (IDictionary<string, IVariable>)testCaseData.Arguments[2];
                try
                {
                    testSuite.ExecuteTestCases(test, testName, localVariables);
                }
                catch (IgnoreException)
                {
                    Trace.WriteLineIf(Extensibility.NBiTraceSwitch.TraceWarning, $"Not stopping the test suite, continue on ignore.");
                    ignoredTests.Add(((TestXml)testCaseData.Arguments[0]).Name);
                }
            }

            if (ignoredTests.Count>0)
                Assert.Inconclusive($"At least one test has been skipped. Check if it was expected. List of ignored tests: '{string.Join("', '", ignoredTests)}'");
        }

        public virtual void RunPositiveTestSuiteWithConfig(string filename)
        {
            var testSuite = new TestSuiteOverrider(@"Positive\" + filename, @"Positive\" + filename);

            //First retrieve the NUnit TestCases with base class (NBi.NUnit.Runtime)
            //These NUnit TestCases are defined in the Test Suite file
            var tests = testSuite.GetTestCases();

            //Execute the NUnit TestCases one by one
            foreach (var testCaseData in tests)
                testSuite.ExecuteTestCases((TestXml)testCaseData.Arguments[0], (string)testCaseData.Arguments[1], testSuite.Configuration);
        }

        public virtual void RunNegativeTestSuite(string filename)
            => RunNegativeTestSuite(filename, new TestSuiteOverrider(@"Negative\" + filename));

        public virtual void RunNegativeTestSuiteWithConfig(string filename)
            => RunNegativeTestSuite(filename, new TestSuiteOverrider($@"Negative\{filename}", $@"Negative\{filename}"));

        private static void RunNegativeTestSuite(string filename, TestSuiteOverrider testSuite)
        {
            foreach (var testCaseData in testSuite.GetTestCases())
            {
                var testXml = (TestXml)testCaseData.Arguments[0];
                var testName = (string)testCaseData.Arguments[1];
                var localVariables = (IDictionary<string, IVariable>)testCaseData.Arguments[2] ?? new Dictionary<string, IVariable>();
                var failure = Assert.Throws<Exception>(
                    Is.TypeOf<CustomStackTraceAssertionException>().Or.TypeOf<IgnoreException>(),
                    () => testSuite.ExecuteTestCases(testXml, testName, localVariables),
                    $"Expected '{testXml.Name}' (uid={testXml.UniqueIdentifier}) in '{filename}' to fail.");
                if (failure is IgnoreException skipped)
                    Assert.Ignore(skipped.Message);

                var resourceName = $"NBi.Testing.Acceptance.Resources.Negative.{Path.GetFileNameWithoutExtension(filename)}-{testXml.UniqueIdentifier}.txt";
                using var stream = typeof(BaseRuntimeOverrider).Assembly.GetManifestResourceStream(resourceName);
                using var reader = new StreamReader(stream);
                var expected = reader.ReadToEnd();
                var body = AssertionMessage.GetBody(failure.Message);
                if (filename.Contains("-Json", StringComparison.Ordinal))
                    AssertJsonMessage(body, expected);
                else
                    Assert.That(NormalizeTextMessage(body), Is.EqualTo(NormalizeTextMessage(expected)));

                Assert.That(failure.StackTrace, Is.Not.Null.Or.Empty);
                Assert.That(failure.StackTrace, Is.EqualTo(testXml.Content));
            }
        }

        private static string NormalizeTextMessage(string message)
        {
            var normalized = message.ReplaceLineEndings("\n");
            var headingEnd = normalized.IndexOf('\n');
            return headingEnd < 0
                ? normalized.TrimEnd(' ', '\t')
                : normalized[..headingEnd].TrimEnd(' ', '\t') + normalized[headingEnd..];
        }

        private static void AssertJsonMessage(string actual, string expected)
        {
            using var actualDocument = JsonDocument.Parse(actual);
            using var expectedDocument = JsonDocument.Parse(expected);
            var actualRoot = actualDocument.RootElement;
            var expectedProperties = expectedDocument.RootElement.EnumerateObject().ToArray();

            Assert.That(actualRoot.EnumerateObject().Select(property => property.Name),
                Is.EquivalentTo(expectedProperties.Select(property => property.Name)));

            var timestamp = actualRoot.GetProperty("timestamp");
            Assert.That(timestamp.ValueKind, Is.EqualTo(JsonValueKind.String));
            Assert.That(timestamp.TryGetDateTimeOffset(out _), Is.True, "Expected a valid diagnostic timestamp.");

            foreach (var property in expectedProperties.Where(property => property.Name != "timestamp"))
            {
                var actualValue = actualRoot.GetProperty(property.Name);
                Assert.That(JsonElement.DeepEquals(actualValue, property.Value), Is.True,
                    $"Diagnostic field '{property.Name}' differed. Expected {property.Value}, got {actualValue}.");
            }
        }

        public virtual void RunIgnoredTests(string filename)
        {
            var testSuite = new TestSuiteOverrider(@"Ignored\" + filename);

            //First retrieve the NUnit TestCases with base class (NBi.NUnit.Runtime)
            //These NUnit TestCases are defined in the Test Suite file
            var tests = testSuite.GetTestCases();

            //Execute the NUnit TestCases one by one
            foreach (var testCaseData in tests)
            {
                var isSuccess = false;
                var test = (TestXml)testCaseData.Arguments[0];
                var testName = (string)testCaseData.Arguments[1];
                var localVariables = (IDictionary<string, IVariable>)testCaseData.Arguments[2] ?? new Dictionary<string, IVariable>();
                try
                {
                    testSuite.ExecuteTestCases(test, testName, localVariables);
                }
                catch (IgnoreException)
                {
                    isSuccess = true;
                    Trace.WriteLineIf(Extensibility.NBiTraceSwitch.TraceVerbose, $"Expectation was met: test ignored.");
                }
                Assert.That(isSuccess);
            }
        }
    }
}
