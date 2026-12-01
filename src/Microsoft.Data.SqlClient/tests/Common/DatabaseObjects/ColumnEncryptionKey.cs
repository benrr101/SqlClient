// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.
// See the LICENSE file in the project root for more information.

using System.Data;
using System.Security.Cryptography;
using Microsoft.Data.SqlClient.TestCommon;

namespace Microsoft.Data.SqlClient.TestCommon.DatabaseObjects;

/// <summary>
/// A column encryption key, created at the start of its scope and dropped when disposed.
/// </summary>
public sealed class ColumnEncryptionKey : DatabaseObject<ColumnMasterKey>
{
    private const string DefinitionTemplate =
        "CREATE COLUMN ENCRYPTION KEY {0} WITH VALUES" +
        "  (COLUMN_MASTER_KEY = {1}, ALGORITHM = 'RSA_OAEP', ENCRYPTED_VALUE = 0x{2})";

    private const int PlaintextKeyLength = 32;

    /// <summary>
    /// Initializes a new instance of the ColumnEncryptionKey class using the specified SQL connection,
    /// name and a column master key.
    /// </summary>
    /// <param name="connection">The SQL connection used to interact with the database.</param>
    /// <param name="namePrefix">The column encryption key name.</param>
    /// <param name="cmkOrigin">The column master key which backs this encryption key.</param>
    public ColumnEncryptionKey(SqlConnection connection, string namePrefix, ColumnMasterKey cmkOrigin)
        : base(connection, NameUtilities.GenerateLongName(namePrefix), definition: DefinitionTemplate,
            state: cmkOrigin)
    {
    }

    private ColumnMasterKey ColumnMasterKey => State;

    /// <inheritdoc/>
    protected override void CreateObject(string definition)
    {
        string encryptedValue;

        using (RandomNumberGenerator rnd = RandomNumberGenerator.Create())
        {
            byte[] randomPlaintext = new byte[PlaintextKeyLength];

            rnd.GetBytes(randomPlaintext);
            byte[] encryptedPlaintext = ColumnMasterKey.Encrypt(randomPlaintext);

            #if NET
            encryptedValue = Convert.ToHexString(encryptedPlaintext);
            #else
            encryptedValue = BitConverter.ToString(encryptedPlaintext).Replace("-", "");
            #endif
        }

        definition = string.Format(definition, Name, ColumnMasterKey.Name, encryptedValue);
        using SqlCommand createCommand = new(definition, Connection);

        createCommand.ExecuteNonQuery();
    }

    protected override void DropObject()
    {
        using SqlCommand dropCommand = Connection.CreateCommand();
        dropCommand.CommandType = CommandType.Text;
        dropCommand.CommandText =
            $"IF EXISTS (" +
            $"  SELECT 1 " +
            $"  FROM sys.column_encryption_keys" +
            $"  WHERE name = @Name" +
            $") " +
            $"DROP COLUMN ENCRYPTION KEY {Name}";
        dropCommand.Parameters.AddWithValue("@Name", UnescapedName);

        dropCommand.ExecuteNonQuery();
    }
}
