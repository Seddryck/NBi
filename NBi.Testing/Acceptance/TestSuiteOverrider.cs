using NBi.Core.Configuration;
using NBi.Core.Variable;
using NBi.NUnit.Runtime;
using NBi.Model.Xml;
using System.Collections.Generic;
using NUnit.Framework;
using SysConfig = System.Configuration;

namespace NBi.Testing.Acceptance
{
    internal class TestSuiteOverrider
    {
        private readonly TestSuite suite;

        public TestSuiteOverrider(string filename)
            : this(filename, null)
        {
        }

        public TestSuiteOverrider(string filename, string configFilename)
            => suite = new TestSuite(new TestSuiteProviderOverrider(filename),
                new ConfigurationProviderOverrider(configFilename), new ConnectionStringsFinderOverrider(configFilename));

        public IEnumerable<TestCaseData> GetTestCases() => suite.GetTestCases();
        public IConfiguration Configuration => suite.Configuration;

        internal class TestSuiteProviderOverrider : TestSuiteProvider
        {
            private readonly string filename;
            public TestSuiteProviderOverrider(string filename)
            {
                this.filename = filename;
            }

            public override string GetFilename(string path)
            {
                if (string.IsNullOrEmpty(path))
                    return @"Acceptance\Resources\" + filename;
                else
                    return @"Acceptance\Resources\" + path;
            }
        }

        internal class ConfigurationProviderOverrider : ConfigurationProvider
        {
            private readonly string filename;
            public ConfigurationProviderOverrider(string filename) => this.filename = filename;

            public override NBiSection GetSection()
            {
                if (!string.IsNullOrEmpty(filename))
                {
                    var configuration = SysConfig.ConfigurationManager.OpenExeConfiguration(@"Acceptance\Resources\" + filename);

                    var section = (NBiSection)(configuration.GetSection("nbi"));
                    if (section != null)
                        return section;
                }
                return new NBiSection();
            }
        }

        internal class ConnectionStringsFinderOverrider : ConnectionStringsFinder
        {
            private readonly string filename;
            public ConnectionStringsFinderOverrider(string filename)
            {
                this.filename = filename;
            }
            protected override string GetConfigFile() => $@"Acceptance\Resources\{filename}.config";

            protected override SysConfig.Configuration GetConfiguration()
            {
                var configMap = new SysConfig.ExeConfigurationFileMap()
                {
                    ExeConfigFilename = GetConfigFile()
                };
                var config = SysConfig.ConfigurationManager.OpenMappedExeConfiguration(configMap, SysConfig.ConfigurationUserLevel.None);
                return config;
            }
        }

        public void ExecuteTestCases(TestXml test, string testName, IDictionary<string, IVariable> localVariables)
            => suite.ExecuteTestCases(test, testName, localVariables);

        public void ExecuteTestCases(TestXml test, string testName, IConfiguration configuration)
        {
            suite.Configuration = configuration;
            suite.ExecuteTestCases(test, testName, new Dictionary<string, IVariable>());
        }
    }
}
