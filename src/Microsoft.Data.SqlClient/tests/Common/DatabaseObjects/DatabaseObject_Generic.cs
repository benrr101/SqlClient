// Licensed to the .NET Foundation under one or more agreements.
// The .NET Foundation licenses this file to you under the MIT license.
// See the LICENSE file in the project root for more information.

namespace Microsoft.Data.SqlClient.TestCommon.DatabaseObjects;

public abstract class DatabaseObject<TState> : DatabaseObject
{
    protected DatabaseObject(SqlConnection conn, string escapedName, TState state)
        : base(conn, escapedName)
    {
        State = state;
    }

    protected TState State { get; }
}
