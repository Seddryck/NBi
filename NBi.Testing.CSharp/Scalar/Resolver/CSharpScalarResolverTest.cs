using NBi.Core.Scalar.Resolver;
using NBi.Core.Variable;
using NUnit.Framework;
using System;
using System.IO;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using System.Xml.Linq;
using System.Xml.XPath;

namespace NBi.CSharp.Testing.Scalar.Resolver;

public class CSharpScalarResolverTest
{
    [Test]
    public void Instantiate_GetValueObject_CorrectComputation()
    {
        var args = new CSharpScalarResolverArgs("DateTime.Now.Year");
        var resolver = new CSharpScalarResolver<object>(args);

        var output = resolver.Execute();

        Assert.That(output, Is.EqualTo(DateTime.Now.Year));
    }

    [Test]
    public void Instantiate_GetValueInt_CorrectComputation()
    {
        var args = new CSharpScalarResolverArgs("DateTime.Now.Year");
        var resolver = new CSharpScalarResolver<int>(args);

        var output = resolver.Execute();

        Assert.That(output, Is.EqualTo(DateTime.Now.Year));
    }

    [Test]
    public void Instantiate_GetValueXmlLinq_CorrectComputation()
    {
        var xml = "<PurchaseOrders>" +
                    "<PurchaseOrder>99503</PurchaseOrder>" +
                    "<PurchaseOrder>99505</PurchaseOrder>" +
                  "</PurchaseOrders>";
        string xmlDoc = $@"System.Xml.Linq.XDocument.Load(new System.IO.StringReader(""{xml}"")).Root?.Name.ToString()";

        var args = new CSharpScalarResolverArgs(xmlDoc);
        var resolver = new CSharpScalarResolver<string>(args);

        var output = resolver.Execute();

        Assert.That(output, Is.EqualTo(XDocument.Load(new StringReader(xml)).Root?.Name.ToString()));
    }

    [Test]
    public void Instantiate_GetValueXmlXpath_CorrectComputation()
    {
        var xPath = "./PurchaseOrders/PurchaseOrder/Address/Name";
        var xmlPath = Path.GetTempFileName();
        using var stream = GetType().Assembly.GetManifestResourceStream("NBi.CSharp.Testing.Scalar.Resolver.Resources.PurchaseOrders.xml")!;
        try
        {
            using (var file = File.Create(xmlPath))
                stream.CopyTo(file);
            var xmlDoc = $"""XDocument.Load(@"{xmlPath}").XPathSelectElement("{xPath}").Value.ToString()""";
            var resolver = new CSharpScalarResolver<string>(new CSharpScalarResolverArgs(xmlDoc));

            Assert.That(resolver.Execute(), Is.EqualTo(XDocument.Load(xmlPath).XPathSelectElement(xPath)?.Value.ToString()));
        }
        finally
        {
            File.Delete(xmlPath);
        }
    }
}
