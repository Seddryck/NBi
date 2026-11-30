namespace NBi.Core.Query.Performance;

public class PerformanceEngineFactory : EngineFactory<IPerformanceEngine>
{
    public PerformanceEngineFactory()
    {
        RegisterEngines([typeof(AdomdPerformanceEngine)]);
        RegisterRelationalEngine(typeof(DubUrlPerformanceEngine));
    }
}
