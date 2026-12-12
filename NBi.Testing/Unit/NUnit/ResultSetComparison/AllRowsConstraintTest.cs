using System;
using System.Linq;
using Moq;
using NBi.Core;
using NBi.NUnit.Query;
using NBi.Core.ResultSet;
using Microsoft.Data.SqlClient;
using NUnitCtr = NUnit.Framework.Constraints;
using NBi.Core.Calculation;
using NBi.Core.Evaluate;
using System.Collections.Generic;
using NUnit.Framework;
using NBi.Core.ResultSet.Resolver;
using NBi.Core.Scalar.Resolver;
using NBi.Core.Calculation.Asserting;
using NBi.Core.Variable;
using NBi.Core.ResultSet.Filtering;
using NBi.Extensibility.Resolving;

namespace NBi.Testing.Unit.NUnit.ResultSetComparison
{
    [TestFixture]
    public class AllRowsConstraintTest
    {
        
        #region Setup & Teardown

        [SetUp]
        public void SetUp()
        {
           
        }

        [TearDown]
        public void TearDown()
        {
        }

        #endregion

        [Test]
        public void Matches_ResultSetService_CallToExecuteOnce()
        {
            var resultSet = new DataTableResultSet();
            resultSet.Load("a;b;1");

            var serviceMock = new Mock<IResultSetResolver>();
            serviceMock.Setup(s => s.Execute())
                .Returns(resultSet);
            var service = serviceMock.Object;

            var alias = Mock.Of<IColumnAlias>(v => v.Column == 2 && v.Name == "Value");
            var predicate = new ReferencePredicateArgs(new LiteralScalarResolver<decimal>(1))
            {
                ColumnType = ColumnType.Numeric,
                ComparerType = ComparerType.Equal
            };
            var predication = new PredicationArgs(predicate, new ColumnNameIdentifier("Value"));

            var factory = new ResultSetFilterFactory(null);
            var filter = factory.Instantiate
                ( 
                    predication
                    , new Context(new(), new List<IColumnAlias>() { alias }, Array.Empty<IColumnExpression>())
                );

            var rowCount = new AllRowsConstraint(filter);

            //Method under test
            rowCount.Matches(service);

            //Test conclusion            
            serviceMock.Verify(s => s.Execute(), Times.Once());
        }

        [Test]
        public void Matches_AllValidatePredicate_True()
        {
            var rs = new DataTableResultSet();
            rs.Load(new[] { new object[] { "a", -1 }, new object[] { "b", -2 }, new object[] { "c", -3 } });

            var predicate = new ReferencePredicateArgs(new LiteralScalarResolver<decimal>(0))
            {
                ColumnType = ColumnType.Numeric,
                ComparerType = ComparerType.LessThan
            };
            var predication = new PredicationArgs(predicate, new ColumnOrdinalIdentifier(1));

            var factory = new ResultSetFilterFactory(null);
            var filter = factory.Instantiate
                (
                    predication
                    , new Context()
                );

            var singleRowCtr = new AllRowsConstraint(filter);
            Assert.That(singleRowCtr.Matches(rs), Is.True);
        }

        [Test]
        public void Matches_NoneValidatePredicate_False()
        {
            var rs = new DataTableResultSet();
            rs.Load(new[] { new object[] { "a", 1 }, new object[] { "b", 2 }, new object[] { "c", 3 } });

            var predicate = new ReferencePredicateArgs(new LiteralScalarResolver<decimal>(0))
            {
                ColumnType = ColumnType.Numeric,
                ComparerType = ComparerType.LessThan
            };
            var predication = new PredicationArgs(predicate, new ColumnOrdinalIdentifier(1));

            var factory = new ResultSetFilterFactory(null);
            var filter = factory.Instantiate
                (
                    predication
                    , new Context()
                );

            var singleRowCtr = new AllRowsConstraint(filter);
            Assert.That(singleRowCtr.Matches(rs), Is.False);
        }

        [Test]
        public void Matches_FewValidatePredicate_False()
        {
            var rs = new DataTableResultSet();
            rs.Load(new[] { new object[] { "a", -1 }, new object[] { "b", -2 }, new object[] { "c", 3 } });

            var predicate = new ReferencePredicateArgs(new LiteralScalarResolver<decimal>(0))
            {
                ColumnType = ColumnType.Numeric,
                ComparerType = ComparerType.LessThan
            };
            var predication = new PredicationArgs(predicate, new ColumnOrdinalIdentifier(1));

            var factory = new ResultSetFilterFactory(null);
            var filter = factory.Instantiate
                (
                    predication
                    , new Context()
                );

            var singleRowCtr = new AllRowsConstraint(filter);
            Assert.That(singleRowCtr.Matches(rs), Is.False);
        }

        [Test]
        public void Matches_SingleValidatePredicate_False()
        {
            var rs = new DataTableResultSet();
            rs.Load(new[] { new object[] { "a", -1 }, new object[] { "b", 2 }, new object[] { "c", 3 } });

            var predicate = new ReferencePredicateArgs(new LiteralScalarResolver<decimal>(0))
            {
                ColumnType = ColumnType.Numeric,
                ComparerType = ComparerType.LessThan
            };
            var predication = new PredicationArgs(predicate, new ColumnOrdinalIdentifier(1));

            var factory = new ResultSetFilterFactory(null);
            var filter = factory.Instantiate
                (
                    predication
                    , new Context()
                );

            var singleRowCtr = new AllRowsConstraint(filter);
            Assert.That(singleRowCtr.Matches(rs), Is.False);
        }
    }
}
