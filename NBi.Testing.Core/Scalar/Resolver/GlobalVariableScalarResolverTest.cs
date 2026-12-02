using Moq;
using NBi.Core.Injection;
using NBi.Core.Scalar.Resolver;
using NBi.Core.Variable;
using NBi.Extensibility.Resolving;
using NUnit.Framework;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace NBi.Core.Testing.Scalar.Resolver;

public class GlobalVariableScalarResolverTest
{
    [Test]
    public void Execute_ExistingVariable_CorrectEvaluation()
    {
        var globalVariables = new Dictionary<string, IVariable>()
        {
            { "myVar" , new GlobalVariable(new LiteralScalarResolver<object>(100)) },
            { "otherVar" , new GlobalVariable(new LiteralScalarResolver<object>(20)) }
        };
        var args = new GlobalVariableScalarResolverArgs("myVar", new Context(globalVariables));
        var resolver = new GlobalVariableScalarResolver<int>(args);
        Assert.That(resolver.Execute(), Is.EqualTo(100));
    }

    [Test]
    public void Execute_ExistingVariableWrongType_CorrectEvaluation()
    {
        var globalVariables = new Dictionary<string, IVariable>()
        {
            { "myVar" , new GlobalVariable(new LiteralScalarResolver<object>("100")) },
            { "otherVar" , new GlobalVariable(new LiteralScalarResolver<object>(20)) }
        };
        var args = new GlobalVariableScalarResolverArgs("myVar", new Context(globalVariables));
        var resolver = new GlobalVariableScalarResolver<int>(args);
        Assert.That(resolver.Execute(), Is.EqualTo(100));
    }

    [Test]
    public void Execute_ExistingVariableWrongTypeDateTime_CorrectEvaluation()
    {
        var globalVariables = new Dictionary<string, IVariable>()
        {
            { "myVar" , new GlobalVariable(new LiteralScalarResolver<object>("2017-05-12")) },
            { "otherVar" , new GlobalVariable(new LiteralScalarResolver<object>(20)) }
        };
        var args = new GlobalVariableScalarResolverArgs("myVar", new Context(globalVariables));
        var resolver = new GlobalVariableScalarResolver<DateTime>(args);
        Assert.That(resolver.Execute(), Is.EqualTo(new DateTime(2017,5,12)));
    }

    [Test]
    public void Execute_DateTimeClipWithGlobalVariableBounds_CorrectEvaluation()
    {
        var lower = new GlobalVariable(new LiteralScalarResolver<DateTime>(new DateTime(2026, 2, 1)));
        var upper = new GlobalVariable(new LiteralScalarResolver<DateTime>(new DateTime(2026, 3, 1)));
        var context = new Context(new Dictionary<string, IVariable>
        {
            ["input"] = new GlobalVariable(new LiteralScalarResolver<DateTime>(new DateTime(2026, 1, 2))),
            ["lower"] = lower,
            ["upper"] = upper,
        });
        var services = new ServiceLocator();
        var args = new ScalarResolverArgsFactory(services, context).Instantiate("@input | dateTime-to-clip(@lower, @upper)");
        var resolver = services.GetScalarResolverFactory().Instantiate<DateTime>(args);

        Assert.That(lower.IsEvaluated() || upper.IsEvaluated(), Is.False);
        Assert.That(resolver.Execute(), Is.EqualTo(new DateTime(2026, 2, 1)));
    }

    [Test]
    public void Execute_ManyParallelExecutionOnlyOneEvaluation_CorrectEvaluation()
    {
        var resolverMock = Mock.Of<IScalarResolver>();
        Mock.Get(resolverMock).Setup(r => r.Execute()).Returns(true);

        var globalVariables = new Dictionary<string, IVariable>()
        {
            { "myVar" , new GlobalVariable(resolverMock) }
        };
        var args = new GlobalVariableScalarResolverArgs("myVar", new Context(globalVariables));
        var resolver = new GlobalVariableScalarResolver<bool>(args);
        Parallel.Invoke(
            () => resolver.Execute(),
            () => resolver.Execute()
        );
        Mock.Get(resolverMock).Verify(x => x.Execute(), Times.Once);
    }
}
