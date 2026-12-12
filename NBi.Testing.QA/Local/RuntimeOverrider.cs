using NBi.Testing.Acceptance;
using NUnit.Framework;

namespace NBi.Testing.QA.Local;

[TestFixture]
public class RuntimeOverrider : BaseRuntimeOverrider
{
    [TestCase("CsvEqualToResultSet.nbits")]
    public override void RunPositiveTestSuite(string filename)
        => base.RunPositiveTestSuite(filename);
}
