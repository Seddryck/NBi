using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;
using Microsoft.AnalysisServices.AdomdClient;
using NBi.Core.Structure;
using NBi.Core.Structure.Tabular;

namespace NBi.Testing.Integration.Ssas.Tabular.Core.Structure.Tabular
{

    [TestFixture]
    [Category("Olap")]
    public class TabularStructureDiscoveryFactoryTest
    {
        private const string InternetSalesPerspective = "Internet Sales";
        private const string ModelPerspective = "Adventure Works Internet Sales Model";

        [Test]
        public void Execute_TabularDateDimension_ReturnsDateHierarchies()
        {
            var conn = new AdomdConnection(ConnectionStringReader.GetAdomdTabular());
            var factory = new TabularStructureDiscoveryFactory(conn);
            var cmd = factory.Instantiate(Target.Hierarchies, TargetType.Object,
                new CaptionFilter[] {
                    new CaptionFilter(Target.Perspectives, InternetSalesPerspective),
                    new CaptionFilter(Target.Dimensions, "Date")
                });

            var structs = cmd.Execute();

            Assert.That(structs, Is.EquivalentTo(new[]
            {
                "Calendar Quarter", "Calendar Semester", "Calendar Year", "Date", "Day Name",
                "Day Number of Week", "Day of Month", "Day of Week", "Day of Year",
                "Fiscal Quarter", "Fiscal Semester", "Fiscal Year", "Month", "Month Calendar",
                "Month Name", "Week Number of Year"
            }));
        }


        [Test]
        public void Execute_TabularCalendarHierarchy_ReturnsCalendarLevels()
        {
            var conn = new AdomdConnection(ConnectionStringReader.GetAdomdTabular());
            var factory = new TabularStructureDiscoveryFactory(conn);
            var cmd = factory.Instantiate(Target.Levels, TargetType.Object,
                new CaptionFilter[] {
                    new CaptionFilter(Target.Perspectives, ModelPerspective),
                    new CaptionFilter(Target.Dimensions, "Date"),
                    new CaptionFilter(Target.Hierarchies, "Calendar")
                });
            
            var structs = cmd.Execute();

            Assert.That(structs, Is.EquivalentTo(new[] { "(All)", "Semester", "Quarter", "Year", "Month", "Day" }));
        }


        [Test]
        public void Execute_TabularCalendarMonth_ReturnsNoMemberProperties()
        {
            var conn = new AdomdConnection(ConnectionStringReader.GetAdomdTabular());
            var factory = new TabularStructureDiscoveryFactory(conn);
            var cmd = factory.Instantiate(Target.Properties, TargetType.Object,
                new CaptionFilter[] {
                    new CaptionFilter(Target.Perspectives, ModelPerspective),
                    new CaptionFilter(Target.Dimensions,"Date"),
                    new CaptionFilter(Target.Hierarchies,"Calendar"),
                    new CaptionFilter(Target.Levels,"Month")
                });
            
            var structs = cmd.Execute();

            Assert.That(structs, Is.Empty);
        }


        [Test]
        public void Execute_TabularMeasureGroups_ReturnsInternetSalesPerspectiveGroups()
        {
            var conn = new AdomdConnection(ConnectionStringReader.GetAdomdTabular());
            var factory = new TabularStructureDiscoveryFactory(conn);
            var cmd = factory.Instantiate(Target.MeasureGroups, TargetType.Object,
                new CaptionFilter[] {
                    new CaptionFilter(Target.Perspectives, InternetSalesPerspective),
                });

            var structs = cmd.Execute();

            Assert.That(structs, Is.EquivalentTo(new[] { "Date", "Internet Sales" }));
        }


        [Test]
        public void Execute_TabularInternetSalesMeasureGroup_ReturnsSalesMeasures()
        {
            var conn = new AdomdConnection(ConnectionStringReader.GetAdomdTabular());
            var factory = new TabularStructureDiscoveryFactory(conn);
            var cmd = factory.Instantiate(Target.Measures, TargetType.Object,
                new CaptionFilter[] {
                    new CaptionFilter(Target.Perspectives, InternetSalesPerspective),
                    new CaptionFilter(Target.MeasureGroups,"Internet Sales")
                });

            var structs = cmd.Execute();

            Assert.That(structs.Count(), Is.EqualTo(17));
            Assert.That(structs, Is.SupersetOf(new[] { "Internet Total Sales", "Internet Distinct Count Sales Order" }));
        }


        [Test]
        public void Execute_TabularPerspectives_ReturnsModelAndInternetSales()
        {
            var conn = new AdomdConnection(ConnectionStringReader.GetAdomdTabular());
            var factory = new TabularStructureDiscoveryFactory(conn);
            var cmd = factory.Instantiate(Target.Perspectives, TargetType.Object, []);

            var structs = cmd.Execute();

            Assert.That(structs, Is.EquivalentTo(new[] { ModelPerspective, InternetSalesPerspective }));
        }

        [Test]
        public void Execute_TabularTables_ReturnsInternetSalesPerspectiveTables()
        {
            var conn = new AdomdConnection(ConnectionStringReader.GetAdomdTabular());
            var factory = new TabularStructureDiscoveryFactory(conn);
            var cmd = factory.Instantiate(Target.Tables, TargetType.Object,
                new CaptionFilter[] {
                    new CaptionFilter(Target.Perspectives, InternetSalesPerspective),
                });

            var structs = cmd.Execute();

            Assert.That(structs, Is.EquivalentTo(new[]
            {
                "Customer", "Date", "Geography", "Internet Sales", "Product", "Product Category", "Product Subcategory"
            }));
        }

        [Test]
        public void Execute_TabularInternetSalesTable_ReturnsSalesColumns()
        {
            var conn = new AdomdConnection(ConnectionStringReader.GetAdomdTabular());
            var factory = new TabularStructureDiscoveryFactory(conn);
            var cmd = factory.Instantiate(Target.Columns, TargetType.Object,
                new CaptionFilter[] {
                    new CaptionFilter(Target.Perspectives, InternetSalesPerspective),
                    new CaptionFilter(Target.Tables,"Internet Sales"),
                });

            var structs = cmd.Execute();

            // SSAS also exposes a system-generated RowNumber column in the schema rowset.
            Assert.That(structs, Is.SupersetOf(new[]
            {
                "Carrier Tracking Number", "Currency Id", "Customer Id", "Customer PO Number",
                "Discount Amount", "Due Date", "Extended Amount", "Freight", "Margin", "Order Date",
                "Order Quantity", "Product Id", "Product Standard Cost", "Promotion Id", "Revision Number",
                "Sales Amount", "Sales Order Line Number", "Sales Order Number", "Sales Territory Id",
                "Ship Date", "Tax Amt", "Total Product Cost", "Unit Price", "Unit Price Discount Pct"
            }));
        }

        [Test]
        public void Execute_TabularTableByName_ReturnsMatchingTable()
        {
            var conn = new AdomdConnection(ConnectionStringReader.GetAdomdTabular());
            var factory = new TabularStructureDiscoveryFactory(conn);
            var cmd = factory.Instantiate(Target.Tables, TargetType.Object,
                new CaptionFilter[] {
                    new CaptionFilter(Target.Perspectives, InternetSalesPerspective),
                    new CaptionFilter(Target.Tables, "Date")
                });

            var structs = cmd.Execute();

            Assert.That(structs, Is.EqualTo(new[] { "Date" }));
        }

        [Test]
        public void Execute_TabularProductCategoryTable_ReturnsCategoryColumns()
        {
            var conn = new AdomdConnection(ConnectionStringReader.GetAdomdTabular());
            var factory = new TabularStructureDiscoveryFactory(conn);
            var cmd = factory.Instantiate(Target.Columns, TargetType.Object,
                new CaptionFilter[] {
                    new CaptionFilter(Target.Perspectives, InternetSalesPerspective),
                    new CaptionFilter(Target.Tables, "Product Category")
            });

            var structs = cmd.Execute();

            Assert.That(structs, Is.SupersetOf(new[]
            {
                "Product Category Id", "Product Category Alternate Id", "Product Category Name"
            }));
        }

        //[Test]
        //[Ignore]
        //public void Execute_TabularDateDimensionLinkedToThreeMeasureGroups_ListStructureContainingThreeElements()
        //{
        //    var disco = new DiscoveryRequestFactory().BuildRelation(
        //                ConnectionStringReader.GetAdomd()
        //                , DiscoveryTarget.MeasureGroups
        //                , new List<IFilter>() { 
        //                    new CaptionFilter("Internet Operation", DiscoveryTarget.Perspectives)
        //                    , new CaptionFilter("Date", DiscoveryTarget.Dimensions)
        //                });

        //    var factory = new AdomdDiscoveryCommandFactory();
        //    var cmd = factory.BuildExact(disco);

        //    var structs = cmd.Execute();

        //    Assert.That(structs.Count(), Is.EqualTo(3));
        //}
    }


}
