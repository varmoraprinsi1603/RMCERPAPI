using Microsoft.Data.SqlClient;
using Microsoft.Extensions.Configuration;
using System.Data;
using System.Threading.Tasks;

namespace RMCERPAPI.Services
{
    public class PermissionService
    {
        private readonly IConfiguration _configuration;

        public PermissionService(IConfiguration configuration)
        {
            _configuration = configuration;
        }

        public async Task<bool> HasPermissionAsync(
            decimal userID,
            string permissionKey)
        {
            if (userID <= 0 ||
                string.IsNullOrWhiteSpace(permissionKey))
            {
                return false;
            }

            var config =
                _configuration.GetConnectionString("Con");

            if (string.IsNullOrWhiteSpace(config))
            {
                throw new System.InvalidOperationException(
                    "Connection string 'Con' is missing.");
            }

            const string sql = @"
                SELECT CASE WHEN EXISTS
                (
                    SELECT 1
                    FROM dbo.UserPermissions UP
                    INNER JOIN dbo.PermissionMaster PM
                        ON PM.PermissionKey = UP.PermissionKey
                    WHERE UP.UserID = @UserID
                      AND UP.PermissionKey = @PermissionKey
                      AND UP.IsAllowed = 1
                      AND PM.IsActive = 1
                )
                THEN 1 ELSE 0 END;";

            await using (var connection =
                new SqlConnection(config))
            await using (var command =
                new SqlCommand(sql, connection))
            {
                command.Parameters.Add(
                    "@UserID", SqlDbType.Decimal).Value = userID;

                command.Parameters["@UserID"].Precision = 18;
                command.Parameters["@UserID"].Scale = 0;

                command.Parameters.Add(
                    "@PermissionKey", SqlDbType.NVarChar, 100)
                    .Value = permissionKey;

                await connection.OpenAsync();

                var result = await command.ExecuteScalarAsync();

                return System.Convert.ToInt32(result) == 1;
            }
        }
    }
}
