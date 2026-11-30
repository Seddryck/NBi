#region Using directives
using System;
using System.Data.Odbc;
using System.Data.OleDb;
using Microsoft.Data.SqlClient;
using Microsoft.AnalysisServices.AdomdClient;
using NBi.Core.Query.Client;
using NUnit.Framework;
using System.Collections.Generic;
using NBi.Core.PowerBiDesktop;

#endregion

namespace NBi.Core.Testing.Query.Client;

[TestFixture]
public class SqlClientFactoryTest
{
    #region SetUp & TearDown
    //Called only at instance creation
    [OneTimeSetUp]
    public void SetupMethods()
    {
    }

    //Called only at instance destruction
    [OneTimeTearDown]
    public void TearDownMethods()
    {
    }

    //Called before each test
    [SetUp]
    public void SetupTest()
    {
    }

    //Called after each test
    [TearDown]
    public void TearDownTest()
    {
    }
    #endregion

    [TestCase("Data Source=ds;Initial Catalog=ic")]
    [TestCase(@"Server=(localdb)\MSSQLLocalDB;Database=ic;Application Name=NBi;Connect Timeout=12")]
    public void Get_NoProviderDefined_SqlConnection(string connStr)
    {
        var actual = new NBi.Core.Query.Client.SqlClientFactory().Instantiate(connStr);

        Assert.That(actual, Is.InstanceOf<DbClient>());
        Assert.That(actual.ConnectionString, Is.EqualTo(connStr));
        using var conn = (SqlConnection)actual.CreateNew();

        Assert.That(conn, Is.InstanceOf<SqlConnection>());
        Assert.That(conn.ConnectionString, Is.EqualTo(connStr));
    }

    [TestCase("Server=ds")]
    [TestCase("Database=ic")]
    [TestCase("Server=ds;Database=ic;Driver=other")]
    [TestCase("Server=ds;Database=ic;Connect Timeout=invalid")]
    public void CanHandle_MissingOrInvalidSqlServerSettings_ReturnsFalse(string connectionString)
    {
        Assert.That(new NBi.Core.Query.Client.SqlClientFactory().CanHandle(connectionString), Is.False);
    }
}
