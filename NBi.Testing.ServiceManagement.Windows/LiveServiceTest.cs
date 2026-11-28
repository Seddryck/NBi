using System.Runtime.Versioning;
using System.ServiceProcess;
using NBi.Core.Decoration;
using NBi.Core.Decoration.Process;
using NBi.Core.Scalar.Resolver;
using NUnit.Framework;

namespace NBi.ServiceManagement.Windows.Testing;

[TestFixture]
[Category("WindowsService")]
[Explicit("Requires permission to start and stop the local SQLWriter service.")]
[NonParallelizable]
[Platform("Win")]
[SupportedOSPlatform("windows")]
public class LiveServiceTest
{
    private const string ServiceName = "SQLWriter";
    private const int TimeoutMilliseconds = 5000;

    [TestCase(ServiceControllerStatus.Stopped)]
    [TestCase(ServiceControllerStatus.Running)]
    public void Start_FromInitialState_LeavesServiceRunning(ServiceControllerStatus initial)
        => WithService(initial, service =>
        {
            var args = new ServiceStartCommandArgs(
                Guid.NewGuid(), new LiteralScalarResolver<string>(ServiceName), new LiteralScalarResolver<int>(TimeoutMilliseconds));

            new DecorationFactory().Instantiate(args).Execute();

            service.Refresh();
            Assert.That(service.Status, Is.EqualTo(ServiceControllerStatus.Running));
        });

    [TestCase(ServiceControllerStatus.Running)]
    [TestCase(ServiceControllerStatus.Stopped)]
    public void Stop_FromInitialState_LeavesServiceStopped(ServiceControllerStatus initial)
        => WithService(initial, service =>
        {
            var args = new ServiceStopCommandArgs(
                Guid.NewGuid(), new LiteralScalarResolver<string>(ServiceName), new LiteralScalarResolver<int>(TimeoutMilliseconds));

            new DecorationFactory().Instantiate(args).Execute();

            service.Refresh();
            Assert.That(service.Status, Is.EqualTo(ServiceControllerStatus.Stopped));
        });

    [TestCase(ServiceControllerStatus.Stopped, false)]
    [TestCase(ServiceControllerStatus.Running, true)]
    public void RunningCondition_ReflectsServiceStatus(ServiceControllerStatus initial, bool isRunning)
        => WithService(initial, _ =>
        {
            var args = new ServiceDecorationFactoryTest.RunningArgs(ServiceName, TimeoutMilliseconds);
            var condition = new DecorationFactory().Instantiate(args);

            Assert.That(condition.Validate(), Is.EqualTo(isRunning));
        });

    private static void WithService(ServiceControllerStatus initial, Action<ServiceController> test)
    {
        using var service = new ServiceController(ServiceName);
        var original = service.Status;
        if (original is not (ServiceControllerStatus.Running or ServiceControllerStatus.Stopped))
            Assert.Ignore("The service must be running or stopped before this test.");

        try
        {
            SetStatus(service, initial);
            test(service);
        }
        finally
        {
            SetStatus(service, original);
        }
    }

    private static void SetStatus(ServiceController service, ServiceControllerStatus target)
    {
        var timeout = TimeSpan.FromMilliseconds(TimeoutMilliseconds);
        service.Refresh();
        var status = service.Status;

        if (target == ServiceControllerStatus.Running && status == ServiceControllerStatus.StopPending)
        {
            service.WaitForStatus(ServiceControllerStatus.Stopped, timeout);
            status = service.Status;
        }
        else if (target == ServiceControllerStatus.Stopped && status == ServiceControllerStatus.StartPending)
        {
            service.WaitForStatus(ServiceControllerStatus.Running, timeout);
            status = service.Status;
        }

        if (status != target)
        {
            if (target == ServiceControllerStatus.Running && status != ServiceControllerStatus.StartPending)
                service.Start();
            else if (target == ServiceControllerStatus.Stopped && status != ServiceControllerStatus.StopPending)
                service.Stop();
        }

        service.WaitForStatus(target, timeout);
    }
}
