using System;
using System.Collections.Generic;
using System.Data.SqlClient;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using System.Windows;

namespace Client_WPF.Services
{
    public class DBConnector
    {
        private readonly string _connectionString;

        public DBConnector()
        {
            string dbSource = "localhost,1433";
            string dbName = "AresTalk";
            string dbUser = "cje";
            string dbPassword = "1234";

            _connectionString = $"Data Source={dbSource};" +
                $"Initial Catalog={dbName};" +
                $"User ID={dbUser};" +
                $"Password={dbPassword};";
        }
        public SqlConnection CreateConnection()
        {
            return new SqlConnection(_connectionString); 
        }
    }

}