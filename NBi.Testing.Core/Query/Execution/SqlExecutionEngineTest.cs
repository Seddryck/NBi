using System.Data;
using Microsoft.Data.SqlClient;
using Microsoft.Data.Sqlite;
using System.Reflection;
using Moq;
using NBi.Core.Query.Execution;
using NUnit.Framework;

namespace NBi.Core.Testing.Query.Execution;

public class SqlExecutionEngineTest
{
    [Test]
    public void Execute_ParameterizedBatch_PreservesAllResultSets()
    {
        using var connection = new SqliteConnection("Data Source=:memory:");
        using var command = connection.CreateCommand();
        command.CommandText = "select @value as result; select @value + 1 as next";
        command.Parameters.AddWithValue("@value", 41);
        var engine = new SqlExecutionProbe(connection, command);

        var result = engine.Execute();

        Assert.Multiple(() =>
        {
            Assert.That(result.Tables, Has.Count.EqualTo(2));
            Assert.That(result.Tables[0].TableName, Is.EqualTo("Table"));
            Assert.That(result.Tables[0].Rows[0]["result"], Is.EqualTo(41));
            Assert.That(result.Tables[1].TableName, Is.EqualTo("Table1"));
            Assert.That(result.Tables[1].Rows[0]["next"], Is.EqualTo(42));
            Assert.That(command.Parameters, Has.Count.EqualTo(1));
        });
    }

    [Test]
    public void ExecuteScalar_ParameterizedCommand_CanExecuteRepeatedly()
    {
        using var connection = new SqliteConnection("Data Source=:memory:");
        using var command = connection.CreateCommand();
        command.CommandText = "select @value";
        var parameter = command.Parameters.AddWithValue("@value", 41);
        var engine = new SqlExecutionProbe(connection, command);

        Assert.That(engine.ExecuteScalar(), Is.EqualTo(41));
        parameter.Value = 42;
        Assert.That(engine.ExecuteScalar(), Is.EqualTo(42));
        Assert.That(engine.ExecuteList<int>(), Is.EqualTo(new[] { 42 }));
    }

    [Test]
    public void ExecuteScalar_SqlClientTimeout_ThrowsNBiTimeoutThroughDubUrl()
    {
        var failure = CreateSqlClientTimeout();
        var command = new Mock<IDbCommand>();
        command.SetupAllProperties();
        command.Setup(x => x.ExecuteScalar()).Throws(failure);
        var connection = new Mock<IDbConnection>();
        connection.SetupGet(x => x.ConnectionString).Returns("Server=server;Database=db");
        connection.Setup(x => x.CreateCommand()).Returns(command.Object);
        using var parameterStorage = new SqliteCommand();
        var template = new Mock<IDbCommand>();
        template.SetupAllProperties();
        template.SetupGet(x => x.Parameters).Returns(parameterStorage.Parameters);
        template.Object.CommandText = "select 1";
        var engine = new SqlExecutionProbe(connection.Object, template.Object, connection.Object);

        var timeout = Assert.Throws<CommandTimeoutException>(() => engine.ExecuteScalar());

        Assert.That(timeout!.InnerException, Is.SameAs(failure));
        command.Verify(x => x.ExecuteScalar(), Times.Once);
        template.Verify(x => x.ExecuteScalar(), Times.Never);
    }

    private static SqlException CreateSqlClientTimeout()
    {
        var constructor = typeof(SqlError).GetConstructor(BindingFlags.Instance | BindingFlags.NonPublic,
            null, [typeof(int), typeof(byte), typeof(byte), typeof(string), typeof(string), typeof(string), typeof(int), typeof(Exception)], null)!;
        var error = (SqlError)constructor.Invoke([-2, (byte)0, (byte)11, "server", "provider timeout", "", 0, null]);
        var errors = (SqlErrorCollection)Activator.CreateInstance(typeof(SqlErrorCollection), nonPublic: true)!;
        typeof(SqlErrorCollection).GetMethod("Add", BindingFlags.Instance | BindingFlags.NonPublic)!.Invoke(errors, [error]);
        var createException = typeof(SqlException).GetMethod("CreateException", BindingFlags.Static | BindingFlags.NonPublic,
            [typeof(SqlErrorCollection), typeof(string)])!;
        return (SqlException)createException.Invoke(null, [errors, "16.0"])!;
    }

    private sealed class SqlExecutionProbe(IDbConnection connection, IDbCommand command, IDbConnection? opened = null)
        : DubUrlExecutionEngine(connection, command)
    {
        protected internal override IDbConnection NewConnection() => opened ?? new SqliteConnection();

        internal override void OpenConnection(IDbConnection connection)
        {
            connection.ConnectionString = ConnectionString;
            connection.Open();
        }
    }
}
