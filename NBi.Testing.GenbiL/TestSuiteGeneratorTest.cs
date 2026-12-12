using NBi.GenbiL;
using NUnit.Framework;

namespace NBi.GenbiL.Testing
{
    public class TestSuiteGeneratorTest
    {
        [Test]
        public void Load_FileWithEuro_EuroCorrectlyRead()
        {
            var filename = Path.Combine(TestContext.CurrentContext.TestDirectory, "Resources", "Generator", "Unicode.genbil");

            var generator = new TestSuiteGenerator();
            generator.Load(filename);
            Assert.That(generator.Text, Does.Contain("€"));
        }
    }
}
