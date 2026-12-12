using System;
using Microsoft.AnalysisServices.AdomdClient;
using NBi.Core.Query;
using NUnit.Framework;
using NBi.Core.Query.Execution;
using NBi.Core.Query.Format;
using System.Linq;

namespace NBi.Testing.Integration.Ssas.Multidimensional.Core.Query.Format
{
    [TestFixture]
    [Category("Olap")]
    public class AdomdFormatEngineTest
    {
        [Test]
        public void ExecuteFormat_FormattedDouble_String()
        {
            var query = "SELECT [Measures].[Amount] ON 0, [Date].[Calendar].[Calendar Year].&[2011] ON 1 FROM [Adventure Works]";
            var cmd = new AdomdCommand(query, new AdomdConnection(ConnectionStringReader.GetAdomd()));

            var qe = new AdomdFormatEngine(cmd.Connection, cmd);
            var result = qe.ExecuteFormat();

            Assert.That(result.Single(), Is.EqualTo("$3,768,624.00"));
        }
    }
}
