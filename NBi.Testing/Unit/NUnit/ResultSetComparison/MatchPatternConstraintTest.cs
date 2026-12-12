using Moq;
using NBi.Core.Analysis.Member;
using NBi.Core.Analysis.Request;
using NBi.Core.Query;
using NBi.NUnit.Query;
using NUnit.Framework;
using NUnit.Framework.Internal;
using System.Collections.Generic;

namespace NBi.Testing.Unit.NUnit.ResultSetComparison
{
    public class MatchPatternConstraintTest
    {
        [Test]
        public void Matches_RegexCorrectlySpecified_Validated()
        {
            var cells = new List<string>()
            {
                "$185,125.12",
                "$125.12",
                "$125.00"
            };

            var matchPatternConstraint = new MatchPatternConstraint();
            matchPatternConstraint = matchPatternConstraint.Regex(@"^\$?[0-9]{1,3}(?:,?[0-9]{3})*\.[0-9]{2}$");

            //Method under test
            var res = matchPatternConstraint.Matches(cells);

            //Test conclusion            
            Assert.That(res, Is.True);
        }

        [Test]
        public void Matches_RegexWronglySpecified_Validated()
        {
            var cells = new List<string>()
            {
                "$185,125.12",
                "$125.12",
                "$125"
            };

            var matchPatternConstraint = new MatchPatternConstraint();
            matchPatternConstraint = matchPatternConstraint.Regex(@"^\$?[0-9]{1,3}(?:,?[0-9]{3})*\.[0-9]{2}$");

            //Method under test
            var res = matchPatternConstraint.Matches(cells);

            //Test conclusion            
            Assert.That(res, Is.False);
        }

        [Test]
        public void WriteDescription_OneItemHasFailed_CorrectKeywordsForPredicate()
        {
            var cells = new List<string>()
            {
                "$185,125.12",
                "$125.12",
                "$125"
            };

            var matchPatternConstraint = new MatchPatternConstraint();
            matchPatternConstraint = matchPatternConstraint.Regex(@"^\$?[0-9]{1,3}(?:,?[0-9]{3})*\.[0-9]{2}$");

            //Method under test
            var res = matchPatternConstraint.Matches(cells);

            var msg = new TextMessageWriter();
            matchPatternConstraint.WriteDescriptionTo(msg);

            //Test conclusion    
            Assert.That(msg.ToString(), Does.Contain("cell")
                .And.Contain("regex"));
        }

        [Test]
        public void WriteDescription_OneItemHasFailed_CorrectKeywordsForActualValue()
        {
            var cells = new List<string>()
            {
                "$185,125.12",
                "$125.12",
                "$125"
            };

            var matchPatternConstraint = new MatchPatternConstraint();
            matchPatternConstraint = matchPatternConstraint.Regex(@"^\$?[0-9]{1,3}(?:,?[0-9]{3})*\.[0-9]{2}$");

            //Method under test
            var res = matchPatternConstraint.Matches(cells);

            var msg = new TextMessageWriter();
            matchPatternConstraint.WriteActualValueTo(msg);

            //Test conclusion    
            Assert.That(msg.ToString(), Does.Contain("$125")
                .And.Contain("doesn't validate this pattern"));
        }

    }
}
