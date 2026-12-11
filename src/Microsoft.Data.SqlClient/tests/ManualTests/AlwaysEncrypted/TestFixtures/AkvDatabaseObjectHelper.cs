// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.
// See the LICENSE file in the project root for more information.

using Microsoft.Data.SqlClient.ManualTesting.Tests;
using Microsoft.Data.SqlClient.TestCommon.DatabaseObjects;

namespace Microsoft.Data.SqlClient.ManualTests.AlwaysEncrypted.TestFixtures;

public static class AkvDatabaseObjectHelper
{
    private const string ColumnEncryptionAlgorithmName = @"AEAD_AES_256_CBC_HMAC_SHA_256";

    public static Table GetAkvTestTable(
        SqlConnection conn,
        string namePrefix,
        ColumnEncryptionKey cek1,
        ColumnEncryptionKey cek2)
    {
        string tableDefinition =
            $"(" +
            $"  [CustomerId] INT" +
            $"    ENCRYPTED WITH (" +
            $"      COLUMN_ENCRYPTION_KEY = {cek1.Name}," +
            $"      ENCRYPTION_TYPE = DETERMINISTIC," +
            $"      ALGORITHM = '{ColumnEncryptionAlgorithmName}'" +
            $"    )," +
            $"  [FirstName] NVARCHAR(50) COLLATE Latin1_General_BIN2" +
            $"    ENCRYPTED WITH (" +
            $"      COLUMN_ENCRYPTION_KEY = {cek2.Name}," +
            $"      ENCRYPTION_TYPE = DETERMINISTIC," +
            $"      ALGORITHM = '{ColumnEncryptionAlgorithmName}'" +
            $"    )," +
            $"  [LastName] NVARCHAR(50) COLLATE Latin1_General_BIN2" +
            $"    ENCRYPTED WITH (" +
            $"      COLUMN_ENCRYPTION_KEY = {cek2.Name}," +
            $"      ENCRYPTION_TYPE = DETERMINISTIC," +
            $"      ALGORITHM = '{ColumnEncryptionAlgorithmName}'" +
            $"    )" +
            $")";
        return new Table(conn, namePrefix, tableDefinition);
    }

    public static Table GetApiTestTable(
        SqlConnection conn,
        string namePrefix,
        ColumnEncryptionKey cek1,
        ColumnEncryptionKey cek2,
        bool useDeterministicEncryption)
    {
        string encryptionType = useDeterministicEncryption
            ? "DETERMINISTIC"
            : DataTestUtility.EnclaveEnabled
                ? "RANDOMIZED"
                : "DETERMINISTIC"; // GOTCHA: Even if useDeterministicEncryption is false, it'll
                                   // still be deterministic if we're not running test on enclave.

       string tableDefinition =
           $"(" +
           $"  [CustomerId] INT" +
           $"    ENCRYPTED WITH (" +
           $"      COLUMN_ENCRYPTION_KEY = {cek1.Name}," +
           $"      ENCRYPTION_TYPE = {encryptionType}," +
           $"      ALGORITHM = '{ColumnEncryptionAlgorithmName}" +
           $"    )," +
           $"  [FirstName] NVARCHAR(50) COLLATE Latin1_General_BIN2" +
           $"    ENCRYPTED WITH (" +
           $"      COLUMN_ENCRYPTION_KEY = {cek2.Name}," +
           $"      ENCRYPTION_TYPE = {encryptionType}," +
           $"      ALGORITHM = '{ColumnEncryptionAlgorithmName}'" +
           $"    )," +
           $"  [LastName] NVARCHAR(50) COLLATE Latin1_General_BIN2" +
           $"    ENCRYPTED WITH (" +
           $"      COLUMN_ENCRYPTION_KEY = {cek2.Name}," +
           $"      ENCRYPTION_TYPE = {encryptionType}," +
           $"      ALGORITHM = '{ColumnEncryptionAlgorithmName}'" +
           $"    )" +
           $")";
       return new Table(conn, namePrefix, tableDefinition);
    }
}
