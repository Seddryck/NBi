using Moq;
using NBi.Core.Assemblies.Decoration;
using NBi.Core.Decoration;
using NBi.Core.Scalar.Resolver;
using NBi.Extensibility.Decoration;
using NBi.Extensibility.Resolving;
using NUnit.Framework;

namespace NBi.CSharp.Testing.Decoration;

public class CustomDecorationFactoryTest
{
    [Test]
    public void Instantiate_CustomCommandArgs_ReturnsCustomCommand()
    {
        var args = new CustomCommandArgs(
            Guid.NewGuid(),
            new LiteralScalarResolver<string>(GetType().Assembly.Location),
            new LiteralScalarResolver<string>(typeof(Resources.CustomCommand).FullName!),
            new Dictionary<string, IScalarResolver>());

        Assert.That(new DecorationFactory().Instantiate(args), Is.TypeOf<CustomCommand>());
    }

    [Test]
    public void Instantiate_CustomConditionArgs_ReturnsCustomCondition()
    {
        var assemblyPath = new LiteralScalarResolver<string>(GetType().Assembly.Location);
        var typeName = new LiteralScalarResolver<string>(typeof(Resources.CustomConditionTrue).FullName!);
        var args = Mock.Of<ICustomConditionArgs>(x => x.AssemblyPath == assemblyPath && x.TypeName == typeName);

        Assert.That(new DecorationFactory().Instantiate(args), Is.TypeOf<CustomCondition>());
    }
}
