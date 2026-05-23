using MySql.Data.MySqlClient;
using System.Data;

namespace Real_Estate.Classes
{
    public class MySQLDB
    {
        private readonly string _connectionString;

        public MySQLDB(string connectionString)
        {
            _connectionString = connectionString;
        }

        /// <summary>
        /// Get a new MySQL connection
        /// </summary>
        private MySqlConnection GetConnection()
        {
            return new MySqlConnection(_connectionString);
        }

        /// <summary>
        /// Get data as DataTable (SELECT queries)
        /// </summary>
        public DataTable GetData(string query, Dictionary<string, object>? parameters = null)
        {
            var dt = new DataTable();

            using (var con = GetConnection())
            {
                using (var cmd = new MySqlCommand(query, con))
                {
                    if (parameters != null)
                    {
                        foreach (var param in parameters)
                        {
                            cmd.Parameters.AddWithValue(param.Key, param.Value ?? DBNull.Value);
                        }
                    }

                    using (var adapter = new MySqlDataAdapter(cmd))
                    {
                        adapter.Fill(dt);
                    }
                }
            }

            return dt;
        }

        /// <summary>
        /// Execute a non-query (INSERT, UPDATE, DELETE) and return rows affected
        /// </summary>
        public int ExecuteQuery(string query, Dictionary<string, object>? parameters = null)
        {
            int rowsAffected = 0;

            using (var con = GetConnection())
            {
                con.Open();
                using (var cmd = new MySqlCommand(query, con))
                {
                    if (parameters != null)
                    {
                        foreach (var param in parameters)
                        {
                            cmd.Parameters.AddWithValue(param.Key, param.Value ?? DBNull.Value);
                        }
                    }

                    rowsAffected = cmd.ExecuteNonQuery();
                }
            }

            return rowsAffected;
        }

        /// <summary>
        /// Execute a query and return a scalar value (e.g., INSERT with LAST_INSERT_ID(), COUNT, etc.)
        /// </summary>
        public object? ExecuteScalar(string query, Dictionary<string, object>? parameters = null)
        {
            object? result = null;

            using (var con = GetConnection())
            {
                con.Open();
                using (var cmd = new MySqlCommand(query, con))
                {
                    if (parameters != null)
                    {
                        foreach (var param in parameters)
                        {
                            cmd.Parameters.AddWithValue(param.Key, param.Value ?? DBNull.Value);
                        }
                    }

                    result = cmd.ExecuteScalar();
                }
            }

            return result;
        }

        /// <summary>
        /// Execute INSERT and return LAST_INSERT_ID()
        /// </summary>
        public long ExecuteInsert(string query, Dictionary<string, object>? parameters = null)
        {
            using (var con = GetConnection())
            {
                con.Open();
                using (var cmd = new MySqlCommand(query, con))
                {
                    if (parameters != null)
                    {
                        foreach (var param in parameters)
                        {
                            cmd.Parameters.AddWithValue(param.Key, param.Value ?? DBNull.Value);
                        }
                    }

                    cmd.ExecuteNonQuery();
                    return cmd.LastInsertedId;
                }
            }
        }

        /// <summary>
        /// Execute multiple queries in a transaction
        /// Returns true if all succeed, false if rolled back
        /// </summary>
        public bool ExecuteTransaction(List<QueryParam> queries)
        {
            using (var con = GetConnection())
            {
                con.Open();
                using (var transaction = con.BeginTransaction())
                {
                    try
                    {
                        foreach (var qp in queries)
                        {
                            using (var cmd = new MySqlCommand(qp.Query, con, transaction))
                            {
                                if (qp.Parameters != null)
                                {
                                    foreach (var param in qp.Parameters)
                                    {
                                        cmd.Parameters.AddWithValue(param.Key, param.Value ?? DBNull.Value);
                                    }
                                }

                                cmd.ExecuteNonQuery();
                            }
                        }

                        transaction.Commit();
                        return true;
                    }
                    catch
                    {
                        transaction.Rollback();
                        throw;
                    }
                }
            }
        }

        /// <summary>
        /// Execute INSERT inside a transaction, return LAST_INSERT_ID(), then run additional queries
        /// Useful for inserting a parent record and child records (e.g., user + role mappings)
        /// </summary>
        public long ExecuteInsertWithChildren(string insertQuery, Dictionary<string, object>? insertParams,
            Func<long, List<QueryParam>> childQueriesBuilder)
        {
            using (var con = GetConnection())
            {
                con.Open();
                using (var transaction = con.BeginTransaction())
                {
                    try
                    {
                        // Insert parent
                        long parentId;
                        using (var cmd = new MySqlCommand(insertQuery, con, transaction))
                        {
                            if (insertParams != null)
                            {
                                foreach (var param in insertParams)
                                {
                                    cmd.Parameters.AddWithValue(param.Key, param.Value ?? DBNull.Value);
                                }
                            }

                            cmd.ExecuteNonQuery();
                            parentId = cmd.LastInsertedId;
                        }

                        // Insert children
                        var childQueries = childQueriesBuilder(parentId);
                        foreach (var qp in childQueries)
                        {
                            using (var cmd = new MySqlCommand(qp.Query, con, transaction))
                            {
                                if (qp.Parameters != null)
                                {
                                    foreach (var param in qp.Parameters)
                                    {
                                        cmd.Parameters.AddWithValue(param.Key, param.Value ?? DBNull.Value);
                                    }
                                }

                                cmd.ExecuteNonQuery();
                            }
                        }

                        transaction.Commit();
                        return parentId;
                    }
                    catch
                    {
                        transaction.Rollback();
                        throw;
                    }
                }
            }
        }
    }

    /// <summary>
    /// Helper class to hold a query and its parameters (used in transactions)
    /// </summary>
    public class QueryParam
    {
        public string Query { get; set; } = string.Empty;
        public Dictionary<string, object>? Parameters { get; set; }

        public QueryParam() { }

        public QueryParam(string query, Dictionary<string, object>? parameters = null)
        {
            Query = query;
            Parameters = parameters;
        }
    }
}
