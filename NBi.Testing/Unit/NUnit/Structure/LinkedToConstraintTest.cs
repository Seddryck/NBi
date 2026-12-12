using Moq;
using NBi.Core.Structure;
using NBi.NUnit.Structure;
using NUnit.Framework;

namespace NBi.Testing.Unit.NUnit.Structure;

public class LinkedToConstraintTest
{
    [TestCase("Internet Sales", false, true)]
    [TestCase("internet sales", false, false)]
    [TestCase("internet sales", true, true)]
    [TestCase("reseller sales", true, false)]
    public void Matches_DiscoveredCaptions_RespectsCaseOption(string caption, bool ignoreCase, bool expected)
    {
        var discovery = new Mock<IStructureDiscoveryCommand>();
        discovery.Setup(command => command.Execute()).Returns(new[] { "Internet Orders", "Internet Sales" });
        var constraint = new LinkedToConstraint(caption);
        if (ignoreCase)
            constraint = constraint.IgnoreCase;

        Assert.That(constraint.Matches(discovery.Object), Is.EqualTo(expected));
    }
}
