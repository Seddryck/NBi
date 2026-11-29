using DubUrl.Mapping;
using DubUrl.Parsing;
using System.Data.Common;

namespace NBi.Core.Query.Client;

// Keep NBi's explicit application mappings as a fallback for schemes absent from the pack store.
internal sealed class ProviderPackSchemeRegistry(ISchemeRegistry installed, ISchemeRegistry application) : ISchemeRegistry
{
    public bool CanHandle(string scheme)
        => installed.CanHandle(scheme) || application.CanHandle(scheme);

    public IMapper GetMapper(string scheme) => Select(scheme).GetMapper(scheme);

    public IMapper GetMapper(SchemeKey scheme) => Select(scheme.Canonical).GetMapper(scheme);

    public DbProviderFactory GetProviderFactory(SchemeKey scheme)
        => Select(scheme.Canonical).GetProviderFactory(scheme);

    public ResolvedConnection Resolve(ConnectionUri connectionUri)
        => Select(connectionUri.Scheme.Canonical).Resolve(connectionUri);

    public bool TryResolve(ConnectionUri connectionUri, out ResolvedConnection? resolvedConnection,
        out ConnectionResolutionDiagnostic? diagnostic)
        => Select(connectionUri.Scheme.Canonical).TryResolve(connectionUri, out resolvedConnection, out diagnostic);

    public bool TryGetCapability<TCapability>(SchemeKey scheme, out TCapability? capability)
        where TCapability : class
        => Select(scheme.Canonical).TryGetCapability(scheme, out capability);

    private ISchemeRegistry Select(string scheme)
        => installed.CanHandle(scheme) ? installed : application;
}
