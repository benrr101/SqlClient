// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.
// See the LICENSE file in the project root for more information.

using System.Data;

namespace Microsoft.Data.SqlClient.TestCommon.DatabaseObjects;

/// <summary>
/// A transient table, created at the start of its scope and dropped when disposed.
/// </summary>
public sealed class Table : DatabaseObject<string>
{
    /// <summary>
    /// Initializes a new instance of the Table class using the specified SQL connection, table name prefix, and table
    /// definition.
    /// </summary>
    /// <remarks>
    /// If a table with the specified name already exists, it will be dropped automatically before
    /// creation.
    /// </remarks>
    /// <param name="connection">The SQL connection used to interact with the database.</param>
    /// <param name="namePrefix">The prefix for the table name. Can begin with '#' or '##' to indicate a temporary table.</param>
    /// <param name="definition">The SQL definition describing the structure of the table, including columns and data types.</param>
    public Table(SqlConnection connection, string namePrefix, string definition)
        : base(connection, NameUtilities.GenerateLongName(namePrefix), definition)
    {
    }

    // private Table(SqlConnection connection, string name, string definition, NameIsVerbatim _)
    //     : base(connection, name, definition)
    // {
    // }
    //
    // private Table(SqlConnection connection, string name, ExistingObject adopt)
    //     : base(connection, name, adopt)
    // {
    // }
    //
    // /// <summary>
    // /// Adopts a table that already exists, so that it is dropped when the returned instance is
    // /// disposed. No table is created.
    // /// </summary>
    // /// <remarks>
    // /// For tables the server creates as a side effect of creating something else, and which
    // /// therefore have no CREATE statement of their own but must still be dropped — the history
    // /// table behind a <see cref="TemporalTable"/> being the motivating case.
    // /// </remarks>
    // /// <param name="connection">The SQL connection used to drop the table.</param>
    // /// <param name="name">The table name, already quoted/escaped by the caller if it needs to be.</param>
    // public static Table AdoptExisting(SqlConnection connection, string name) =>
    //     new(connection, name, ExistingObject.Adopt);

    /// <summary>
    /// Deletes all data from the table.
    /// </summary>
    public void DeleteData()
    {
        using SqlCommand deleteCommand = Connection.CreateCommand();
        deleteCommand.CommandType = CommandType.Text;
        deleteCommand.CommandText = $"DELETE FROM {EscapedName}";

        deleteCommand.ExecuteNonQuery();
    }

    /// <summary>
    /// Truncates the table.
    /// </summary>
    public void Truncate()
    {
        using SqlCommand truncateCommand = Connection.CreateCommand();
        truncateCommand.CommandType = CommandType.Text;
        truncateCommand.CommandText = $"TRUNCATE TABLE {EscapedName}";

        truncateCommand.ExecuteNonQuery();
    }

    /// <inheritdoc />
    protected override void CreateObject()
    {
        using SqlCommand createCommand = Connection.CreateCommand();
        createCommand.CommandType = CommandType.Text;
        createCommand.CommandText = $"CREATE TABLE {EscapedName} {State}";

        createCommand.ExecuteNonQuery();
    }

    /// <inheritdoc />
    protected override void DropObject()
    {
        // NOTE: The name is passed to OBJECT_ID() as a parameter rather than being interpolated
        //   into a string literal, because it embeds Environment.UserName/MachineName (see
        //   DatabaseObject.GenerateLongName) and an apostrophe in either would break the batch.
        //   The identifier in DROP TABLE is already bracket-quoted by GenerateLongName.
        using SqlCommand dropCommand = Connection.CreateCommand();
        dropCommand.CommandType = CommandType.Text;
        dropCommand.CommandText =
            $"IF (OBJECT_ID(@name) IS NOT NULL) " +
            $"DROP TABLE {EscapedName}";
        dropCommand.Parameters.AddWithValue("@name", UnescapedName);

        dropCommand.ExecuteNonQuery();
    }
}
