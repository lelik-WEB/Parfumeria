using MySql.Data.MySqlClient;
using System.Data;

namespace WindowsFormsApp1
{
    /// <summary>
    /// Обёртка для работы с MySQL (SELECT / INSERT / UPDATE / DELETE)
    /// </summary>
    public static class Db
    {
        private const string ConnectionString = "server=127.0.0.1;port=3306;user=root;password=root;database=db23;charset=utf8;";
        //"server=127.0.0.1;port=3306;user=root;password=root;database=db23;charset=utf8;";

        public static MySqlConnection GetConnection()
        {
            return new MySqlConnection(ConnectionString);
        }

        //  SELECT → DataTable 
        public static DataTable Query(string sql, params MySqlParameter[] prms)
        {
            using (var conn = GetConnection())
            {
                conn.Open();
                using (var cmd = new MySqlCommand(sql, conn))
                {
                    if (prms != null) cmd.Parameters.AddRange(prms);
                    var dt = new DataTable();
                    new MySqlDataAdapter(cmd).Fill(dt);
                    return dt;
                }
            }
        }

        //  INSERT / UPDATE / DELETE 
        public static int Execute(string sql, params MySqlParameter[] prms)
        {
            using (var conn = GetConnection())
            {
                conn.Open();
                using (var cmd = new MySqlCommand(sql, conn))
                {
                    if (prms != null) cmd.Parameters.AddRange(prms);
                    return cmd.ExecuteNonQuery();
                }
            }
        }
    }
}