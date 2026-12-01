// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.
// See the LICENSE file in the project root for more information.

using System.Data;
using Microsoft.Data.SqlClient.Tests.Common;

namespace Microsoft.Data.SqlClient.TestCommon.DatabaseObjects;

/// <summary>
/// A column master key, created at the start of its scope and dropped when disposed.
/// </summary>
public abstract class ColumnMasterKey : DatabaseObject<ColumnMasterKey.CreationParameters>
{
    protected ColumnMasterKey(SqlConnection connection, string namePrefix, CreationParameters creationParameters)
        : base(connection, NameUtilities.GenerateLongName(namePrefix), state: creationParameters)
    {
    }

    public byte[] Encrypt(byte[] columnEncryptionKey) =>
        State.Provider.EncryptColumnEncryptionKey(State.KeyPath, "RSA_OAEP", columnEncryptionKey);

    public byte[] Decrypt(byte[] encryptedColumnEncryptionKey) =>
        State.Provider.DecryptColumnEncryptionKey(State.KeyPath, "RSA_OAEP", encryptedColumnEncryptionKey);

    protected override void CreateObject()
    {
        using SqlCommand createCommand = Connection.CreateCommand();
        createCommand.CommandType = CommandType.Text;
        createCommand.CommandText =
            $"CREATE COLUMN MASTER KEY {EscapedName} WITH (" +
            $"  KEY_STORE_PROVIDER_NAME = '{State.ProviderName}', " +
            $"  KEY_PATH = '{State.KeyPath}'";

        if (State.AllowEnclaveComputations)
        {
            byte[] signature = State.Provider.SignColumnMasterKeyMetadata(
                State.KeyPath,
                State.AllowEnclaveComputations);

            #if NET
            string signatureString = Convert.ToHexString(signature);
            #else
            string signatureString = BitConverter.ToString(signature).Replace("-", "");
            #endif

            createCommand.CommandText += $", ENCLAVE_COMPUTATIONS (SIGNATURE = 0x{signatureString})";
        }

        createCommand.CommandText += ")";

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
            $"DROP COLUMN MASTER KEY {EscapedName}";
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
