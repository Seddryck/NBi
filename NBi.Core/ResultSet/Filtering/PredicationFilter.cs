using NBi.Core.Calculation.Asserting;
using NBi.Core.Calculation;
using NBi.Core.Variable;
using System;
using System.Collections.Generic;
using System.Data;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace NBi.Core.ResultSet.Filtering;

class PredicationFilter : BaseFilter
{
    private IPredication Predication { get; }
    private PredicationArgs? Args { get; }

    public PredicationFilter(IPredication predication, Context context, PredicationArgs? args = null)
        : base(context) => (Predication, Args) = (predication, args);

    protected override bool RowApply(Context context)
        => Predication.Execute(context);

    public override string Describe()
    {
        if (Args?.Predicate is not ReferencePredicateArgs { ReferenceText: { } reference } predicate)
            return Predication.GetType().Name;

        var comparison = predicate.ComparerType switch
        {
            ComparerType.Equal => "equal to",
            ComparerType.LessThan => "less than",
            ComparerType.LessThanOrEqual => "less than or equal to",
            ComparerType.MoreThan => "more than",
            ComparerType.MoreThanOrEqual => "more than or equal to",
            _ => null,
        };
        var negation = predicate.Not ? "not " : string.Empty;
        return comparison == null ? Predication.GetType().Name : $"{Args.Identifier.Label} is {negation}{comparison} {reference}.";
    }
}
