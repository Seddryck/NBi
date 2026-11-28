using NBi.Core.Configuration;

namespace NBi.Core.Decoration.Process;

internal static class ServiceManagement
{
    private static readonly Lazy<IServiceManagement> serviceManagement = OptionalComponent.Create<IServiceManagement>(
        "NBi.ServiceManagement.Windows",
        "NBi.ServiceManagement.Windows.WindowsServiceManagement");

    internal static IServiceManagement Instance => serviceManagement.Value;
}
