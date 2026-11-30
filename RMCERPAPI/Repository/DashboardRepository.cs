
using Dapper;
using RMCERPAPI.Models;
using System.Data;
using System.Linq;

namespace RMCERPAPI.Repository
{
    public class DashboardRepository : BaseRepository
    {
        public DashboardModel GetDashboard(
            decimal currentUserID,
            string currentUserRole)
        {
            using (IDbConnection connection = OpenConnection())
            {
                string sql = "ProcTicketDashboard";

                var parameters = new
                {
                    CurrentUserID = currentUserID,
                    CurrentUserRole = currentUserRole
                };

                return connection.Query<DashboardModel>(
                    sql,
                    parameters,
                    null,
                    true,
                    2000,
                    CommandType.StoredProcedure
                ).FirstOrDefault();
            }
        }
    }
}
