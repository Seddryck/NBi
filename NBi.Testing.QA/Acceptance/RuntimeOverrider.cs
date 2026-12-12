using NBi.Testing.Acceptance;
using NUnit.Framework;

namespace NBi.Testing.QA.Hosted
{
    [TestFixture]
    public class RuntimeOverrider : BaseRuntimeOverrider
    {
        // Register each QA suite as one NUnit case.
        [Test]
        [TestCase("QueryUniqueRows.nbits")]
        [TestCase("AssemblyEqualToResultSet.nbits")]
        [TestCase("QueryEqualToWithParameter.nbits")]
        [TestCase("QueryEqualToCsv.nbits")]
        [TestCase("QueryEqualToCsvWithProfile.nbits")]
        [TestCase("QueryEqualToQuery.nbits")]
        [TestCase("QuerySubsetOfQuery.nbits")]
        [TestCase("QuerySupersetOfQuery.nbits")]
        [TestCase("QueryEqualToResultSet.nbits")]
        [TestCase("QueryEqualToResultSetWithNull.nbits")]
        [TestCase("QueryWithReference.nbits")]
        [TestCase("Ordered.nbits")]
        [TestCase("Count.nbits")]
        [TestCase("Contain.nbits")]
        [TestCase("ContainStructure.nbits")]
        [TestCase("FasterThan.nbits")]
        [TestCase("SyntacticallyCorrect.nbits")]
        [TestCase("Exists.nbits")]
        [TestCase("LinkedTo.nbits")]
        [TestCase("SubsetOfStructure.nbits")]
        [TestCase("EquivalentToStructure.nbits")]
        [TestCase("SubsetOfMembers.nbits")]
        [TestCase("EquivalentToMembers.nbits")]
        [TestCase("MatchPatternMembers.nbits")]
        [TestCase("ResultSetMatchPattern.nbits")]
        [TestCase("QueryWithParameters.nbits")]
        [TestCase("ReportEqualTo.nbits")]
        ////[TestCase("Decoration.nbits")]
        [TestCase("Is.nbits")]
        [TestCase("QueryEqualToXml.nbits")]
        [TestCase("QueryRowCount.nbits")]
        [TestCase("QueryAllNoRows.nbits")]
        [TestCase("ResultSetConstraint.nbits")]
        [TestCase("Scoring.nbits")]
        [TestCase("MultipleInstance.nbits")]
        ////[TestCase("PowerBiDesktop.nbits")]
        ////[TestCase("EvaluateRows.nbits")]
        //[TestCase("Rest.nbits")]
        public override void RunPositiveTestSuite(string filename)
            => base.RunPositiveTestSuite(filename);

        [TestCase("Environment.nbits")]
        public void RunPositiveRequiringOneTimeSetUpTestSuite(string filename)
            => base.RunPositiveTestSuite(filename);

        [Test]
        [TestCase("QueryEqualToResultSetProvider.nbits")]
        [TestCase("Variable.nbits")]
        public override void RunPositiveTestSuiteWithConfig(string filename)
            => base.RunPositiveTestSuiteWithConfig(filename);

        [Test]
        [TestCase("DataRowsMessage.nbits")]
        [TestCase("ItemsMessage.nbits")]
        public override void RunNegativeTestSuite(string filename)
            => base.RunNegativeTestSuite(filename);

        [Test]
        //[TestCase("Config-Full-Json.nbits")]
        //[TestCase("Config-Full.nbits")]
        //[TestCase("Config-Light.nbits")]
        [TestCase("Scoring-Json.nbits")]
        public override void RunNegativeTestSuiteWithConfig(string filename)
            => base.RunNegativeTestSuiteWithConfig(filename);

        [Test]
        [TestCase("Ignored.nbits")]
        public override void RunIgnoredTests(string filename)
            => base.RunIgnoredTests(filename);
    }
}
