using System;

namespace NBi.Testing;

internal static class AssertionMessage
{
    public static string GetBody(string message)
    {
        var lineEnd = message.IndexOf('\n');
        if (lineEnd >= 0 && message.StartsWith("  Assert.That(", StringComparison.Ordinal))
            return message[(lineEnd + 1)..];

        return message;
    }
}
