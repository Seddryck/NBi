using NBi.Core.Analysis.Member;
using NUnit.Framework;

namespace NBi.Core.Testing.Analysis.Member;

public class MembersCommandTest
{
    [TestCase("[Date].[Calendar]", "Q3 CY 2006")]
    [TestCase("[Date].[Calendar].[Month]", "January 2005")]
    public void Build_Children_PutsTheParentMemberBeforeTheFunction(string path, string caption)
    {
        var command = new MembersCommand(string.Empty, "Children", caption);

        var mdx = command.Build("Adventure Works", path, command.Function, command.MemberCaption);

        Assert.That(mdx, Is.EqualTo($"select {{}} on 0, {path}.[{caption}].Children on 1 from [Adventure Works]"));
    }
}
