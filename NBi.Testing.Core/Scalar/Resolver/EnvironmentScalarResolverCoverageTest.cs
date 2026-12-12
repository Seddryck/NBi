using System;
using NBi.Core.Scalar.Resolver;
using NUnit.Framework;

namespace NBi.Testing.Unit.Scalar.Resolver;

public class EnvironmentScalarResolverTest
{
    [Test]
    [Platform("Win")]
    public void Execute_UserScopedVariable_ReturnsValue()
    {
        var name = $"NBiTesting_{Guid.NewGuid():N}";
        const string expected = "the_user_value";

        try
        {
            Environment.SetEnvironmentVariable(name, expected, EnvironmentVariableTarget.User);
            var resolver = new ScalarResolverFactory().Instantiate<string>(new EnvironmentScalarResolverArgs(name));

            Assert.That(resolver.Execute(), Is.EqualTo(expected));
        }
        finally
        {
            Environment.SetEnvironmentVariable(name, null, EnvironmentVariableTarget.User);
        }
    }

    [Test]
    public void Execute_MissingVariable_ReturnsNull()
    {
        var name = $"NBiTesting_{Guid.NewGuid():N}";
        var resolver = new ScalarResolverFactory().Instantiate<string>(new EnvironmentScalarResolverArgs(name));

        Assert.That(resolver.Execute(), Is.Null);
    }
}
