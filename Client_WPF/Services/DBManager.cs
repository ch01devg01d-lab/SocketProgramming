using System;
using System.Collections.Generic;
using System.Data.SqlClient;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace Client_WPF.Services
{
    public class DBManager
    {
        private readonly DBConnector _connector;

        public DBManager()
        {
            _connector = new DBConnector();
        }

        // --------------------
        // User
        // --------------------
        public async Task InsertUser(string userName)
        {
            string sql = "INSERT INTO dbo.Users (user_name) values (@name)";

            using (SqlConnection conn = _connector.CreateConnection())
            {
                using (SqlCommand cmd = new SqlCommand(sql, conn))
                {
                    cmd.Parameters.AddWithValue("@name", userName);

                    await conn.OpenAsync();
                    await cmd.ExecuteNonQueryAsync();
                }
            }
        }

        public async Task DeleteUser(string userName)
        {
            string sql = "DELETE FROM dbo.Users WHERE user_name = @name";
            using (SqlConnection conn = _connector.CreateConnection())
            {
                using (SqlCommand cmd = new SqlCommand(sql, conn))
                {
                    cmd.Parameters.AddWithValue("@name", userName);
                    await conn.OpenAsync();
                    await cmd.ExecuteNonQueryAsync();
                }
            }
        }

        // --------------------
        // Message
        // --------------------
        public async Task InsertMessage(string sender, string content)
        {
            string sql = "INSERT INTO dbo.Messages (sender, content) VALUES (@s, @c)";
            using (SqlConnection conn = _connector.CreateConnection())
            {
                using (SqlCommand cmd = new SqlCommand(sql, conn))
                {
                    cmd.Parameters.AddWithValue("@s", sender);
                    cmd.Parameters.AddWithValue("@c", content);

                    await conn.OpenAsync();
                    await cmd.ExecuteNonQueryAsync();
                }
            }
        }

        public async Task DeleteMessage(int messageId)
        {
            string sql = "DELETE FROM dbo.Messages message_id = @id";
            using (SqlConnection conn = _connector.CreateConnection())
            {
                using (SqlCommand cmd = new SqlCommand(sql, conn))
                {
                    cmd.Parameters.AddWithValue("@id", messageId);
                    await conn.OpenAsync();
                    await cmd.ExecuteNonQueryAsync();
                }
            }
        }


        // --------------------
        // File
        // --------------------
        public async Task InsertFile(string sender, string fileName, string filePath)
        {
            string sql = "INSERT INTO dbo.Files (sender, file_name, file_path)" + "VALUES (@s, @n, @p)";

            using (SqlConnection conn = _connector.CreateConnection())
            {
                using (SqlCommand cmd = new SqlCommand(sql, conn))
                {
                    cmd.Parameters.AddWithValue("@s", sender);
                    cmd.Parameters.AddWithValue("@n", fileName);
                    cmd.Parameters.AddWithValue("@p", filePath);

                    await conn.OpenAsync();
                    await cmd.ExecuteNonQueryAsync();
                }
            }
        }

        public async Task DeleteFileAsync(int fileId)
        {
            string sql = "DELETE FROM dbo.Files WHERE file_id = @id";
            using (SqlConnection conn = _connector.CreateConnection())
            {
                using (SqlCommand cmd = new SqlCommand(sql, conn))
                {
                    cmd.Parameters.AddWithValue("@id", fileId);

                    await conn.OpenAsync();
                    await cmd.ExecuteNonQueryAsync();
                }
            }
        }
    }
}
