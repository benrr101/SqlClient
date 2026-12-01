// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.
// See the LICENSE file in the project root for more information.

using System.Data;

namespace Microsoft.Data.SqlClient.TestCommon.DatabaseObjects;

/// <summary>
/// A column master key, created at the start of its scope and dropped when disposed.
/// </summary>
public abstract class ColumnMasterKey : DatabaseObject<ColumnMasterKey.CreationParameters>
{
    private const string DefinitionTemplate =
        "CREATE COLUMN MASTER KEY {0} WITH (" +
        "  KEY_STORE_PROVIDER_NAME = '{1}', " +
        "  KEY_PATH = '{2}'{3}" +
        ")";

    protected ColumnMasterKey(SqlConnection connection, string namePrefix, CreationParameters creationParameters)
        : base(connection, name: NameUtilities.GenerateLongName(namePrefix), definition: DefinitionTemplate,
            state: creationParameters)
    {
    }

    public byte[] Encrypt(byte[] columnEncryptionKey) =>
        State.Provider.EncryptColumnEncryptionKey(State.KeyPath, "RSA_OAEP", columnEncryptionKey);

    public byte[] Decrypt(byte[] encryptedColumnEncryptionKey) =>
        State.Provider.DecryptColumnEncryptionKey(State.KeyPath, "RSA_OAEP", encryptedColumnEncryptionKey);

    protected override void CreateObject(string definition)
    {
        string enclaveStatement;

        if (State.AllowEnclaveComputations)
        {
            byte[] signature = State.Provider.SignColumnMasterKeyMetadata(State.KeyPath, State.AllowEnclaveComputations);
            string signatureString = BitConverter.ToString(signature).Replace("-", "");

            enclaveStatement = ", ENCLAVE_COMPUTATIONS (SIGNATURE = 0x" + signatureString + ")";
        }
        else
        {
            enclaveStatement = string.Empty;
        }

        definition = string.Format(definition, Name, State.ProviderName, State.KeyPath, enclaveStatement);

        using SqlCommand createCommand = new(definition, Connection);

        createCommand.ExecuteNonQuery();
    }

    protected override void DropObject()
    {
        using SqlCommand dropCommand = Connection.CreateCommand();
        dropCommand.CommandType = CommandType.Text;
        dropCommand.CommandText =
            $"IF EXISTS (" +
            $"  SELECT 1" +
            $"  FROM sys.column_master_keys" +
            $"  WHERE name = @Name" +
            $")" +
            $"DROP COLUMN MASTER KEY {Name}";
        dropCommand.Parameters.AddWithValue("@Name", UnescapedName);

        dropCommand.ExecuteNonQuery();
    }

    public sealed class CreationParameters
    {
        internal CreationParameters(
            SqlColumnEncryptionKeyStoreProvider provider,
            string providerName,
            string keyPath,
            bool allowEnclaveComputations)
        {
            AllowEnclaveComputations = allowEnclaveComputations;
            KeyPath = keyPath;
            Provider = provider;
            ProviderName = providerName;
        }

        public bool AllowEnclaveComputations { get; }

        public string KeyPath { get; }

        public SqlColumnEncryptionKeyStoreProvider Provider { get; }

        public string ProviderName { get; }
    }
}
