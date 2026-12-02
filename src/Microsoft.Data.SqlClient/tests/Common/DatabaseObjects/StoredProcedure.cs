// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.
// See the LICENSE file in the project root for more information.

using System.Data;

namespace Microsoft.Data.SqlClient.TestCommon.DatabaseObjects;

/// <summary>
/// A transient stored procedure, created at the start of its scope and dropped when disposed.
/// </summary>
public sealed class StoredProcedure : DatabaseObject<string>
{
    /// <summary>
    /// Initializes a new instance of the StoredProcedure class using the specified SQL connection,
    /// name and definition.
    /// </summary>
    /// <remarks>
    /// If a stored procedure with the specified name already exists, it will be dropped automatically
    /// before creation.
    /// </remarks>
    /// <param name="connection">The SQL connection used to interact with the database.</param>
    /// <param name="namePrefix">The stored procedure name. Can begin with '#' or '##' to indicate a temporary procedure.</param>
    /// <param name="definition">The SQL definition of the stored procedure.</param>
    public StoredProcedure(SqlConnection connection, string namePrefix, string definition)
        : base(
            connection,
            NameUtilities.GenerateLongName(namePrefix),
            CreateObject,
            DropObject,
            extendedState: definition)
    {
    }

    private static void CreateObject(ConstructionState baseState, string sprocDefinition)
    {
        using SqlCommand createCommand = baseState.Connection.CreateCommand();
        createCommand.CommandType = CommandType.Text;
        createCommand.CommandText = $"CREATE PROCEDURE {baseState.EscapedName} {sprocDefinition}";

        createCommand.ExecuteNonQuery();
    }

    private static void DropObject(ConstructionState baseState, string _)
    {
        // NOTE: The name is passed to OBJECT_ID() as a parameter rather than being interpolated
        //   into a string literal, because it embeds Environment.UserName/MachineName (see
        //   DatabaseObject.GenerateLongName) and an apostrophe in either would break the batch.
        //   The identifier in DROP PROCEDURE is already bracket-quoted by GenerateLongName.
        using SqlCommand dropCommand = baseState.Connection.CreateCommand();
        dropCommand.CommandType = CommandType.Text;
        dropCommand.CommandText =
            $"IF (OBJECT_ID(@name) IS NOT NULL) " +
            $"DROP PROCEDURE {baseState.EscapedName}";
        dropCommand.Parameters.AddWithValue("@name", baseState.UnescapedName);

        dropCommand.ExecuteNonQuery();
    }
}
