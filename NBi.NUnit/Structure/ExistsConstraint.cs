using System;
using System.Collections.Generic;
using System.Linq;
using NBi.Core;
using NBi.Core.Structure;
using NUnit.Framework.Constraints;

namespace NBi.NUnit.Structure
{
    public class ExistsConstraint : ContainConstraint
    {
        private new string Expected
        {
            get { return base.Expected.ElementAt(0); }
        }

        /// <summary>
        /// Construct a ExistsConstraint
        /// </summary>
        public ExistsConstraint(string expected)
            : base(expected)
        {
        }

        public new ExistsConstraint IgnoreCase
        {
            get
            {
                return (base.IgnoreCase as ExistsConstraint);
            }
        }

        public override string Description
        {
            get
            {
                if (Command == null)
                    return base.Description;

                var description = new DescriptionStructureHelper();
                var command = Command.Description;
                if (command == null)
                    return base.Description;

                var filters = command.Filters.OfType<CaptionFilter>().Where(filter => filter.Target != command.Target);
                var scope = description.GetFilterExpression(filters);
                var target = description.GetTargetExpression(command.Target);
                return $"find a {target} named '{Expected}' {scope}";
            }
        }

        public override void WriteDescriptionTo(MessageWriter writer)
        {
            if (Command != null)
                writer.Write(Description);
        }

        public override void WriteActualValueTo(MessageWriter writer)
        {
            //IF actual is not empty it means we've an issue with Casing or a space at the end
            if (!(actual is IEnumerable<string>))
                return;

            var isApproximate = false;
            foreach (var actualItem in (actual as IEnumerable<string>))
            {
                var text = string.Empty;
                if (actualItem.ToLowerInvariant() == Expected.ToLowerInvariant())
                    text = string.Format("< <{0}> > (case not matching)", actualItem);
                else if (actualItem.TrimEnd() == Expected)
                    text = string.Format("< <{0}> > (with ending space(s))", actualItem);
                else if (actualItem.TrimStart() == Expected)
                    text = string.Format("< <{0}> > (with leading space(s))", actualItem);
                else if (actualItem.ToLowerInvariant().Trim() == Expected.ToLowerInvariant().Trim())
                    text = string.Format("< <{0}> > (small difference)", actualItem);

                if (!string.IsNullOrEmpty(text))
                {
                    writer.WriteActualValue(text);
                    isApproximate = true;
                }
            }

            if (!isApproximate)
            {
                if (((IEnumerable<string>)actual).Count() == 0)
                {
                    writer.WriteActualValue(new WriterHelper.NothingFoundMessage());
                }
                else
                {
                    base.WriteActualValueTo(writer);
                    var closeMatch = GetCloseMatch();
                    if (!string.IsNullOrEmpty(closeMatch))
                    {
                        writer.WriteMessageLine("");
                        writer.WriteMessageLine("");
                        writer.WriteMessageLine(string.Format("The value '{0}' is close to your expectation.", closeMatch));
                        writer.DisplayStringDifferences(Expected, closeMatch, -1, false, true);
                    }
                }
            }
        }

        protected virtual string GetCloseMatch()
        {
            var closestDistance = int.MaxValue;
            var closestValue = string.Empty;

            foreach (string value in ((IEnumerable<string>)actual))
            {
                var dist = value.LevenshteinDistance(Expected);
                if ( closestDistance > dist )
                {
                    closestDistance = dist;
                    closestValue = value;
                }
            }

            if (closestDistance <= 3)
                return closestValue;

            foreach (string value in ((IEnumerable<string>)actual))
            {
                var dist = value.RemoveDiacritics().LevenshteinDistance(Expected.RemoveDiacritics());
                if (closestDistance > dist)
                {
                    closestDistance = dist;
                    closestValue = value;
                }
            }

            if (closestDistance <= 3)
                return closestValue;

            return string.Empty;
        }
    }
}
