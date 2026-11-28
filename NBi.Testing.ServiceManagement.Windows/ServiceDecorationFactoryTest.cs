using NBi.Core.Decoration;
using NBi.Core.Decoration.Process;
using NBi.Core.Decoration.Process.Commands;
using NBi.Core.Decoration.Process.Conditions;
using NBi.Core.Scalar.Resolver;
using NBi.Extensibility.Resolving;
using NUnit.Framework;

namespace NBi.ServiceManagement.Windows.Testing;

public class ServiceDecorationFactoryTest
{
    [Test]
    public void Instantiate_ServiceStartArgs_ReturnsStartCommand()
    {
        var args = new ServiceStartCommandArgs(Guid.NewGuid(), new LiteralScalarResolver<string>("name"), new LiteralScalarResolver<int>(100));

        Assert.That(new DecorationFactory().Instantiate(args), Is.TypeOf<StartCommand>());
    }

    [Test]
    public void Instantiate_ServiceStopArgs_ReturnsStopCommand()
    {
        var args = new ServiceStopCommandArgs(Guid.NewGuid(), new LiteralScalarResolver<string>("name"), new LiteralScalarResolver<int>(100));

        Assert.That(new DecorationFactory().Instantiate(args), Is.TypeOf<StopCommand>());
    }

    [Test]
    public void Instantiate_ServiceRunningArgs_ReturnsRunningCondition()
    {
        Assert.That(new DecorationFactory().Instantiate(new RunningArgs("name", 100)), Is.TypeOf<RunningCondition>());
    }

    internal sealed class RunningArgs(string serviceName, int timeout) : IRunningConditionArgs
    {
        public IScalarResolver<string> ServiceName { get; } = new LiteralScalarResolver<string>(serviceName);
        public IScalarResolver<int> TimeOut { get; } = new LiteralScalarResolver<int>(timeout);
    }
}
