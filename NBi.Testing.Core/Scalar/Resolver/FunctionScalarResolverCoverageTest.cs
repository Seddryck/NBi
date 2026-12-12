using System.Collections.Generic;
using System.Linq;
using NBi.Core.Injection;
using NBi.Core.Scalar.Resolver;
using NBi.Core.Transformation.Transformer;
using NBi.Core.Variable;
using NBi.Extensibility.Resolving;
using NUnit.Framework;

namespace NBi.Testing.Unit.Scalar.Resolver;

public class FunctionScalarResolverTest
{
    private readonly ServiceLocator services = new();

    [Test]
    public void Execute_ValueAndFunction_ReturnsUppercaseValue()
    {
        var result = Execute<string>(new LiteralScalarResolver<string>("abcd"), "text-to-upper");

        Assert.That(result, Is.EqualTo("ABCD"));
    }

    [Test]
    public void Execute_ValueAndTwoFunctions_ReturnsTrimmedLength()
    {
        var result = Execute<int>(new LiteralScalarResolver<string>(" abcd   "), "text-to-trim", "text-to-length");

        Assert.That(result, Is.EqualTo(4));
    }

    [Test]
    public void Execute_FunctionsAfterFormat_ReturnsFormattedLength()
    {
        var variables = new Dictionary<string, IVariable>
        {
            ["myVar"] = new GlobalVariable(new LiteralScalarResolver<int>(100)),
        };
        var context = new Context(variables);
        var input = services.GetScalarResolverFactory().Instantiate<string>(
            new FormatScalarResolverArgs(" V={@myVar:##.00}  ", context));

        var result = Execute<int>(input, "text-to-trim", "text-to-length");

        Assert.That(result, Is.EqualTo(8));
    }

    private T Execute<T>(IScalarResolver input, params string[] transformations)
    {
        var factory = new NativeTransformationFactory(services, Context.None);
        var args = new FunctionScalarResolverArgs(input, transformations.Select(factory.Instantiate).ToArray());
        return services.GetScalarResolverFactory().Instantiate<T>(args).Execute();
    }
}
