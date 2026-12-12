using System;
using System.Linq;
using NBi.Core.Analysis.Request;
using NBi.Model.Xml.Constraints;
using NBi.Model.Xml.Systems;
using NBi.Model.Xml.Items;
using NBi.Core.Query;
using NBi.Extensibility.Query;
using NBi.NUnit.Builder.Helper;

namespace NBi.NUnit.Builder
{
    class MembersOrderedBuilder : AbstractMembersBuilder
    {
        protected OrderedXml ConstraintXml {get; set;}

        public MembersOrderedBuilder()
            : base()
        {
        }

        internal MembersOrderedBuilder(DiscoveryRequestFactory factory)
            : base(factory)
        {
        }

        protected override void SpecificBuild()
        {
            Constraint = InstantiateConstraint(ConstraintXml);
        }

        protected override void SpecificSetup(AbstractSystemUnderTestXml sutXml, AbstractConstraintXml ctrXml)
        {
            if (!(ctrXml is OrderedXml))
                throw new ArgumentException("Constraint must be a 'OrderedXml'");

            ConstraintXml = (OrderedXml)ctrXml;
        }

        protected NBiConstraint InstantiateConstraint(OrderedXml ctrXml)
        {
            var ctr = new NBi.NUnit.Member.OrderedConstraint();
            if (ctrXml.Descending)
                ctr = ctr.Descending;

            switch (ctrXml.Rule)
            {
                case OrderedXml.Order.Alphabetical:
                    ctr = ctr.Alphabetical;
                    break;
                case OrderedXml.Order.LetterByLetter:
                    ctr = ctr.LetterByLetter;
                    break;
                case OrderedXml.Order.Chronological:
                    ctr = ctr.Chronological;
                    break;
                case OrderedXml.Order.Numerical:
                    ctr = ctr.Numerical;
                    break;
                case OrderedXml.Order.Specific:
                    if (ctrXml.Query != null)
                        ctr = ctr.Specific(BuildQuery(ctrXml.Query));
                    else
                        ctr = ctr.Specific(ctrXml.Definition);
                    break;
                default:
                    break;
            }

            return ctr;
        }

        private IQuery BuildQuery(QueryXml queryXml)
        {
            var connectionString = new ConnectionStringHelper().Execute(queryXml, NBi.Model.Xml.Settings.SettingsXml.DefaultScope.SystemUnderTest);

            return new NBi.Core.Query.Query(queryXml.InlineQuery, connectionString, new TimeSpan(0, 0, 0));
        }
    }
}
