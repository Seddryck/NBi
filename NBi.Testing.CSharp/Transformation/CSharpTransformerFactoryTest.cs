using NBi.Core.Transformation;
using NBi.Core.Transformation.Transformer;
using NUnit.Framework;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using Moq;
using NBi.Core.ResultSet;
using NBi.Core.Injection;
using NBi.Core.Variable;

namespace NBi.CSharp.Testing.Transformation;

[TestFixture]
public class CSharpTransformerFactoryTest
{
    [Test]
    [TestCase(ColumnType.Text, typeof(CSharpTransformer<string>))]
    [TestCase(ColumnType.Numeric, typeof(CSharpTransformer<decimal>))]
    [TestCase(ColumnType.DateTime, typeof(CSharpTransformer<DateTime>))]
    [TestCase(ColumnType.Boolean, typeof(CSharpTransformer<bool>))]
    public void Build_Language_Correct(ColumnType originalType, Type result)
    {
        var info = Mock.Of<ITransformationInfo>
        (
            i => i.Language == LanguageType.CSharp
                && i.OriginalType == originalType
                && i.Code == "value"
        );
        var factory = new TransformerFactory(new ServiceLocator(), Context.None);
        var provider = factory.Instantiate(info);

        Assert.That(provider, Is.InstanceOf(result));
    }
}
