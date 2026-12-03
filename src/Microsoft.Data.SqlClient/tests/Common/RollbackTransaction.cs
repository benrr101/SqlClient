// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.
// See the LICENSE file in the project root for more information.

namespace Microsoft.Data.SqlClient.TestCommon;

/// <summary>
/// Provides a disposable SQL transaction that is automatically rolled back when disposed.
/// </summary>
/// <remarks>
/// Starts a transaction on the provided connection during initialization. Disposing the instance
/// rolls back the transaction and releases the transaction resources, making it suitable for
/// operations whose database changes must not be committed.
/// </remarks>
public sealed class RollbackTransaction : IDisposable
{
    /// <summary>
    /// Initializes a new instance of the <see cref="RollbackTransaction"/> class and begins a
    /// transaction on the specified SQL connection.
    /// </summary>
    /// <param name="connection">The SQL connection used to start the transaction.</param>
    public RollbackTransaction(SqlConnection connection)
    {
        Transaction = connection.BeginTransaction();
    }

    /// <summary>
    /// Gets the SQL transaction that is rolled back when this instance is disposed.
    /// </summary>
    public SqlTransaction Transaction { get; }

    /// <inheritdoc/>
    public void Dispose()
    {
        Transaction.Rollback();
        Transaction.Dispose();
    }
}
