using Dapper;
using RMCERPAPI.Models;
using System.Collections.Generic;
using System.Data;
using System.Linq;
using System;

namespace RMCERPAPI.Repository
{
    public class UserMasterRepository : BaseRepository
    {
        // =========================
        // LOGIN
        // =========================
        public UserMasterModel Login(string UserName, string Password)
        {
            using (IDbConnection connection = OpenConnection())
            {
                string sql = "ProcUserMaster";

                var param = new
                {
                    PrcType = 1,
                    UserName = UserName,
                    Password = Password
                };

                UserMasterModel data =
                    connection.Query<UserMasterModel>(
                        sql,
                        param,
                        null,
                        true,
                        2000,
                        CommandType.StoredProcedure
                    ).FirstOrDefault();

                return data;
            }
        }


        // =========================
        // GET ALL USERS
        // =========================
        public List<UserMasterModel> GetUserList()
        {
            using (IDbConnection connection = OpenConnection())
            {
                string sql = "ProcUserMaster";

                var param = new
                {
                    PrcType = 2
                };

                return connection.Query<UserMasterModel>(
                    sql,
                    param,
                    null,
                    true,
                    2000,
                    CommandType.StoredProcedure
                ).ToList();
            }
        }


        // =========================
        // GET USER BY ID
        // =========================
        public UserMasterModel GetUserByID(decimal UserID)
        {
            using (IDbConnection connection = OpenConnection())
            {
                string sql = "ProcUserMaster";

                var param = new
                {
                    PrcType = 3,
                    UserID = UserID
                };

                return connection.Query<UserMasterModel>(
                    sql,
                    param,
                    null,
                    true,
                    2000,
                    CommandType.StoredProcedure
                ).FirstOrDefault();
            }
        }


        // =========================
        // ADD USER
        // =========================
        public decimal AddUser(UserMasterModel model)
        {
            using (IDbConnection connection = OpenConnection())
            {
                string sql = "ProcUserMaster";

                var param = new
                {
                    PrcType = 4,
                    UserName = model.UserName,
                    Password = model.Password,
                   
                    EmailID = model.EmailID,
                    Mobile = model.Mobile,
                    RoleID = model.RoleID,
                    IsActive = model.IsActive
                };

                return connection.ExecuteScalar<decimal>(
                    sql,
                    param,
                    null,
                    2000,
                    CommandType.StoredProcedure
                );
            }
        }


        // =========================
        // UPDATE USER
        // =========================
        public UserMasterModel UpdateUser(UserMasterModel model)
        {
            using (IDbConnection connection = OpenConnection())
            {
                string sql = "ProcUserMaster";

                var param = new
                {
                    PrcType = 5,
                    UserID = model.UserID,
                    UserName = model.UserName,
                         
                    EmailID = model.EmailID,
                    Mobile = model.Mobile,
                    RoleID = model.RoleID
                   
                };

                return connection.Query<UserMasterModel>(
                    sql,
                    param,
                    null,
                    true,
                    2000,
                    CommandType.StoredProcedure
                ).FirstOrDefault();
            }
        }


        // =========================
        // DEACTIVATE USER
        // =========================
        public UserMasterModel DeactivateUser(decimal UserID)
        {
            using (IDbConnection connection = OpenConnection())
            {
                string sql = "ProcUserMaster";

                var param = new
                {
                    PrcType = 6,
                    UserID = UserID
                };

                return connection.Query<UserMasterModel>(
                    sql,
                    param,
                    null,
                    true,
                    2000,
                    CommandType.StoredProcedure
                ).FirstOrDefault();
            }
        }

        // =========================
        // ACTIVATE / DEACTIVATE USER
        // =========================
        public UserMasterModel UpdateUserStatus(decimal UserID, bool IsActive)
        {
            using (IDbConnection connection = OpenConnection())
            {
                string sql = "ProcUserMaster";

                var param = new
                {
                    PrcType = 9,
                    UserID = UserID,
                    IsActive = IsActive
                };

                return connection.Query<UserMasterModel>(
                    sql,
                    param,
                    null,
                    true,
                    2000,
                    CommandType.StoredProcedure
                ).FirstOrDefault();
            }
        }

        // =========================
        // CHANGE USER PASSWORD
        // =========================
        public UserMasterModel ChangeUserPassword(
            decimal UserID,
            string NewPassword,
            string ConfirmPassword)
        {
            using (IDbConnection connection = OpenConnection())
            {
                string sql = "ProcUserMaster";

                var param = new
                {
                    PrcType = 10,
                    UserID = UserID,
                    Password = NewPassword,
                    ConfirmPassword = ConfirmPassword
                };

                return connection.Query<UserMasterModel>(
                    sql,
                    param,
                    null,
                    true,
                    2000,
                    CommandType.StoredProcedure
                ).FirstOrDefault();
            }
        }

        // =========================
        // GET ACTIVE ROLES
        // =========================
        public List<UserMasterModel> GetRoles()
        {
            using (IDbConnection connection = OpenConnection())
            {
                string sql = "ProcUserMaster";

                var param = new
                {
                    PrcType = 7
                };

                return connection.Query<UserMasterModel>(
                    sql,
                    param,
                    null,
                    true,
                    2000,
                    CommandType.StoredProcedure
                ).ToList();
            }
        }


        // =========================
        // ADD NEW ROLE
        // =========================
        public RoleModel AddRole(string roleName)
        {
            using (IDbConnection connection = OpenConnection())
            {
                string sql = "ProcUserMaster";

                var param = new
                {
                    PrcType = 11,
                    RoleName = roleName
                };

                return connection.Query<RoleModel>(
                    sql,
                    param,
                    null,
                    true,
                    2000,
                    CommandType.StoredProcedure
                ).FirstOrDefault();
            }
        }
        // =========================
        // GET PERMISSIONS FOR USER
        // =========================
        public List<PermissionModel> GetPermissionsForUser(decimal userID)
        {
            using (IDbConnection connection = OpenConnection())
            {
                string sql = @"
            SELECT
                P.PermissionID,
                P.PermissionKey,
                P.PermissionName,
                P.ModuleName,
                P.IsActive,
                ISNULL(UP.IsAllowed, 0) AS IsAllowed
            FROM dbo.PermissionMaster P
            LEFT JOIN dbo.UserPermissions UP
                ON UP.PermissionKey = P.PermissionKey
                AND UP.UserID = @UserID
            WHERE P.IsActive = 1
            ORDER BY P.ModuleName, P.PermissionID;";

                return connection.Query<PermissionModel>(
                    sql,
                    new { UserID = userID }
                ).ToList();
            }
        }


        // =========================
        // UPDATE USER PERMISSIONS
        // Admin grants selected permissions
        // =========================
        public bool UpdateUserPermissions(
            decimal userID,
            List<string> permissionKeys,
            decimal adminUserID)
        {
            using (IDbConnection connection = OpenConnection())
            {
                using (var transaction = connection.BeginTransaction())
                {
                    try
                    {
                        var userExists = connection.ExecuteScalar<int>(
                            @"SELECT COUNT(1)
                      FROM dbo.UserMaster
                      WHERE UserID = @UserID;",
                            new { UserID = userID },
                            transaction
                        );

                        if (userExists == 0)
                            throw new Exception("User not found.");

                        permissionKeys = (permissionKeys ?? new List<string>())
                            .Where(key => !string.IsNullOrWhiteSpace(key))
                            .Select(key => key.Trim())
                            .Distinct(StringComparer.OrdinalIgnoreCase)
                            .ToList();

                        if (permissionKeys.Count > 0)
                        {
                            var validCount = connection.ExecuteScalar<int>(
                                @"SELECT COUNT(DISTINCT PermissionKey)
                          FROM dbo.PermissionMaster
                          WHERE IsActive = 1
                            AND PermissionKey IN @PermissionKeys;",
                                new { PermissionKeys = permissionKeys },
                                transaction
                            );

                            if (validCount != permissionKeys.Count)
                                throw new Exception(
                                    "One or more permission keys are invalid or inactive."
                                );
                        }

                        // First revoke all existing permissions for this user.
                        connection.Execute(
                            @"UPDATE dbo.UserPermissions
                      SET IsAllowed = 0,
                          ModifiedBy = @AdminUserID,
                          ModifiedDate = GETDATE()
                      WHERE UserID = @UserID;",
                            new
                            {
                                UserID = userID,
                                AdminUserID = adminUserID
                            },
                            transaction
                        );

                        // Grant only the permissions selected by Admin.
                        foreach (string permissionKey in permissionKeys)
                        {
                            connection.Execute(
                                @"
                        IF EXISTS (
                            SELECT 1
                            FROM dbo.UserPermissions
                            WHERE UserID = @UserID
                              AND PermissionKey = @PermissionKey
                        )
                        BEGIN
                            UPDATE dbo.UserPermissions
                            SET IsAllowed = 1,
                                ModifiedBy = @AdminUserID,
                                ModifiedDate = GETDATE()
                            WHERE UserID = @UserID
                              AND PermissionKey = @PermissionKey;
                        END
                        ELSE
                        BEGIN
                            INSERT INTO dbo.UserPermissions
                                (UserID, PermissionKey, IsAllowed,
                                 CreatedBy, CreatedDate)
                            VALUES
                                (@UserID, @PermissionKey, 1,
                                 @AdminUserID, GETDATE());
                        END;",
                                new
                                {
                                    UserID = userID,
                                    PermissionKey = permissionKey,
                                    AdminUserID = adminUserID
                                },
                                transaction
                            );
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
    }
}