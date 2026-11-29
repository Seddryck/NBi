namespace NBi.Core.Query.Format;

public class FormatEngineFactory : EngineFactory<IFormatEngine>
{
    public FormatEngineFactory()
    {
        RegisterEngines([typeof(AdomdFormatEngine)]);
        RegisterRelationalEngine(typeof(DubUrlFormatEngine));
    }
}
