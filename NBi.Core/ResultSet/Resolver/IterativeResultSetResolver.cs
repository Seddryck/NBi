using NBi.Core.ResultSet.Alteration.Merging;
using NBi.Core.Scalar.Resolver;
using NBi.Core.Variable;
using NBi.Extensibility;
using NBi.Extensibility.Resolving;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace NBi.Core.ResultSet.Resolver;

class IterativeResultSetResolver : IResultSetResolver
{
    private IResultSetResolver ResultSetResolver { get; }
    private ISequenceResolver SequenceResolver { get; }
    private IMergingEngine MergingEngine { get; }
    private string VariableName { get; }
    private IDictionary<string, IVariable> Variables { get; }
    private readonly IterationVariable variable;

    public IterativeResultSetResolver(ISequenceResolver sequenceResolver, string variableName, IDictionary<string, IVariable> variables, IResultSetResolver resultSetResolver)
    {
        SequenceResolver = sequenceResolver;
        ResultSetResolver = resultSetResolver;
        MergingEngine = new UnionByOrdinalEngine(resultSetResolver);
        Variables = variables;
        VariableName = variableName;
        variable = variables.TryGetValue(variableName, out var existing) && existing is IterationVariable binding
            ? binding
            : new IterationVariable();
    }

    public IResultSet Execute()
    {
        lock (variable)
        {
            var sequence = SequenceResolver.Execute();

            if (sequence.Count == 0)
                return new EmptyResultSetResolver(new EmptyResultSetResolverArgs(new LiteralScalarResolver<int>(0))).Execute();

            if (!Variables.TryGetValue(VariableName, out var bound) || !ReferenceEquals(bound, variable))
                Variables.Add(VariableName, variable);

            variable.Value = sequence[0];
            var rs = ResultSetResolver.Execute();
            for (var index = 1; index < sequence.Count; index++)
            {
                variable.Value = sequence[index];
                rs = MergingEngine.Execute(rs);
            }

            return rs;
        }
    }

    internal sealed class IterationVariable : IVariable
    {
        public object? Value { get; set; }
        public object? GetValue() => Value;
        public bool IsEvaluated() => true;
    }
}
