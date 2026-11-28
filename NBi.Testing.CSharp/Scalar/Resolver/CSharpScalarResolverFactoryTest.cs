using Moq;
using NBi.Core.Injection;
using NBi.Core.Query.Resolver;
using NBi.Core.ResultSet;
using NBi.Core.ResultSet.Resolver;
using NBi.Core.Scalar.Resolver;
using NBi.Core.Transformation.Transformer.Native;
using NBi.Core.Variable;
using NUnit.Framework;
using System;
using System.Collections.Generic;
using System.Data;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace NBi.CSharp.Testing.Scalar.Resolver;

public class CSharpScalarResolverFactoryTest
{
    [Test]
    public void Instantiate_CSharpArgs_CSharpResolver()
    {
        var args = new CSharpScalarResolverArgs("DateTime.Now.Year");

        var factory = new ScalarResolverFactory();
        var resolver = factory.Instantiate(args);

        Assert.That(resolver, Is.TypeOf<CSharpScalarResolver<object>>());
    }
}
