using System;
using System.Collections.Generic;
using System.Configuration;
using Microsoft.Data.SqlClient;
using System.Linq;
using System.Threading.Tasks;

namespace RMCERPAPI.Repository
{
    public class BaseRepository
    {
        
        public SqlConnection OpenConnection()
        {
            var config = ConfigurationManager.ConnectionStrings["Con"];

            if (config == null)
            {
                throw new Exception("Connection string 'Con' is NULL.");
            }

            string connectionString = config.ConnectionString;

            var connection = new SqlConnection(connectionString);
            connection.Open();

            return connection;
        }

        ~BaseRepository()
        {
            try
            {
                OpenConnection().Dispose();
            }
            catch (Exception)
            {


            }

        }


    }
}
