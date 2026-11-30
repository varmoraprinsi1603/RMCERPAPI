using Dapper;
using RMCERPAPI.Models;
using System;
using System.Collections.Generic;
using System.Data;
using System.Linq;

namespace RMCERPAPI.Repository
{
    public class TicketRepository : BaseRepository
    {
        // 1. Get Ticket List
        public List<TicketModel> GetTicketList(decimal currentUserID, string userRole)
        {
            using (IDbConnection connection = OpenConnection())
            {
                var param = new
                {
                    PrcType = 1,
                    CurrentUserID = currentUserID,
                    CurrentUserRole = userRole
                };

                return connection.Query<TicketModel>(
                    "ProcTicketMaster",
                    param,
                    null,
                    true,
                    2000,
                    CommandType.StoredProcedure
                ).ToList();
            }
        }

        // Get Escalated Tickets
        public List<TicketModel> GetEscalatedTickets(
            decimal currentUserID,
            string currentUserRole)
        {
            using (IDbConnection connection = OpenConnection())
            {
                string sql = "ProcTicketMaster";

                var param = new
                {
                    PrcType = 15,
                    CurrentUserID = currentUserID,
                    CurrentUserRole = currentUserRole
                };

                return connection.Query<TicketModel>(
                    sql,
                    param,
                    null,
                    true,
                    2000,
                    CommandType.StoredProcedure
                ).ToList();
            }
        }


        public List<TicketModel> GetTicketListPaged(
            string ticketNo,
            string status,
            string priority,
            decimal? categoryID,
            decimal? assignedTo,
            DateTime? fromDate,
            DateTime? toDate,
            int pageNumber,
            int pageSize,
            decimal currentUserID,
            string userRole,
            out int totalRecords)
        {
            using (IDbConnection connection = OpenConnection())
            {
                var param = new
                {
                    PrcType = 16,
                    TicketNo = ticketNo,
                    Status = status,
                    Priority = priority,
                    CategoryID = categoryID,
                    AssignedTo = assignedTo,
                    FromDate = fromDate,
                    ToDate = toDate,
                    PageNumber = pageNumber,
                    PageSize = pageSize,

                    // Logged-in user details
                    CurrentUserID = currentUserID,
                    CurrentUserRole = userRole
                };

                using (var multi = connection.QueryMultiple(
                    "ProcTicketMaster",
                    param,
                    commandType: CommandType.StoredProcedure))
                {
                    totalRecords = multi.Read<int>().FirstOrDefault();

                    List<TicketModel> tickets =
                        multi.Read<TicketModel>().ToList();

                    return tickets;
                }
            }
        }


        // 2. Get Ticket By ID
        public TicketModel GetTicketByID(
            decimal TicketID,
            decimal currentUserID,
            string userRole)
        {
            using (IDbConnection connection = OpenConnection())
            {
                var param = new
                {
                    PrcType = 2,
                    TicketID = TicketID,
                    CurrentUserID = currentUserID,
                    CurrentUserRole = userRole
                };

                return connection.Query<TicketModel>(
                    "ProcTicketMaster",
                    param,
                    null,
                    true,
                    2000,
                    CommandType.StoredProcedure
                ).FirstOrDefault();
            }
        }

        
        // 3. Create Ticket
        public decimal AddTicket(TicketModel model)
        {
            using (IDbConnection connection = OpenConnection())
            {
                string sql = "ProcTicketMaster";

                var param = new
                {
                    PrcType = 3,
                    //TicketNo = model.TicketNo,
                    Title = model.Title,
                    Description = model.Description,
                    CategoryID = model.CategoryID,
                    Priority = model.Priority,
                    CreatedBy = model.CreatedBy,
                    CreatedDate = model.CreatedDate,
                    CompanyName = model.CompanyName,
                    ContactPerson = model.ContactPerson,
                    ContactNo = model.ContactNo,
                    EmailID = model.EmailID,
                    StartDate = model.StartDate,
                    EndDate = model.EndDate,
                    Problem = model.Problem,
                    Remarks = model.Remarks,
                    OtherRemarks = model.OtherRemarks,
                    AssignBy = model.AssignBy,
                    AssignedTo = model.AssignedTo,
                    AssignByName = model.AssignByName,
                    AssignedToName = model.AssignedToName,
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



        // =========================================
        // Get Ticket Details for Admin Email Notification
        // =========================================
        public TicketModel GetTicketForNotification(decimal ticketID)
        {
            using (IDbConnection connection = OpenConnection())
            {
                string sql = @"
            SELECT
                T.TicketID,
                T.TicketNo,
                T.Title,
                T.Description,
                T.CategoryID,
                C.CategoryName,
                T.Priority,
                T.CreatedDate,
                T.SLADueDate,
               -- T.Status,
                T.AssignedTo,

                COALESCE(
                    NULLIF(T.AssignedToName, ''),
                    AU.UserName
                ) AS AssignedToName,

                T.CreatedBy,
                CU.UserName AS CreatedByName,
                T.AssignedDate,
                T.ResolvedDate,
                T.ClosedDate,
                T.CompanyName,
                T.ContactPerson,
                T.ContactNo,
                T.EmailID,
                T.StartDate,
                T.EndDate,
                T.Problem,
                T.Remarks,
                T.OtherRemarks,
                T.AssignBy,

                COALESCE(
                    NULLIF(T.AssignByName, ''),
                    AB.UserName
                ) AS AssignByName

            FROM Tickets T

            LEFT JOIN UserMaster AB
                ON T.AssignBy = AB.UserID

            INNER JOIN TicketCategories C
                ON T.CategoryID = C.CategoryID

            INNER JOIN UserMaster CU
                ON T.CreatedBy = CU.UserID

            LEFT JOIN UserMaster AU
                ON T.AssignedTo = AU.UserID

            WHERE T.TicketID = @TicketID";

                return connection.QueryFirstOrDefault<TicketModel>(
                    sql,
                    new { TicketID = ticketID }
                );
            }
        }


        // 4. Assign Ticket
        public TicketModel AssignTicket(
        decimal TicketID,
        decimal AssignedTo,
        decimal AssignBy)
        {
            using (IDbConnection connection = OpenConnection())
            {
                string sql = "ProcTicketMaster";

                var param = new
                {
                    PrcType = 4,
                    TicketID = TicketID,
                    AssignedTo = AssignedTo,
                    AssignBy = AssignBy
                };

                return connection.Query<TicketModel>(
                    sql,
                    param,
                    null,
                    true,
                    2000,
                    CommandType.StoredProcedure
                ).FirstOrDefault();
            }
        }

        // 5. Change Ticket Status
        public TicketModel ChangeStatus(
            decimal TicketID,
            string Status,
            string OldStatus,
            decimal ChangedBy)
        {
            using (IDbConnection connection = OpenConnection())
            {
                string sql = "ProcTicketMaster";

                var param = new
                {
                    PrcType = 5,
                    TicketID = TicketID,
                    Status = Status,
                    OldStatus = OldStatus,
                    ChangedBy = ChangedBy
                };

                return connection.Query<TicketModel>(
                    sql,
                    param,
                    null,
                    true,
                    2000,
                    CommandType.StoredProcedure
                ).FirstOrDefault();
            }
        }


        // 6. Get Ticket History
        public List<dynamic> GetTicketHistory(decimal TicketID)
        {
            using (IDbConnection connection = OpenConnection())
            {
                string sql = "ProcTicketMaster";

                var param = new
                {
                    PrcType = 6,
                    TicketID = TicketID
                };

                return connection.Query(
                    sql,
                    param,
                    null,
                    true,
                    2000,
                    CommandType.StoredProcedure
                ).ToList();
            }
        }


        // 7. Get Categories
        public List<TicketModel> GetCategories()
        {
            using (IDbConnection connection = OpenConnection())
            {
                string sql = "ProcTicketMaster";

                var param = new
                {
                    PrcType = 7
                };

                return connection.Query<TicketModel>(
                    sql,
                    param,
                    null,
                    true,
                    2000,
                    CommandType.StoredProcedure
                ).ToList();
            }
        }


        // 8. Get Support Executives
        public List<UserMasterModel> GetSupportExecutives()
        {
            using (IDbConnection connection = OpenConnection())
            {
                string sql = "ProcTicketMaster";

                var param = new
                {
                    PrcType = 8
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

        public TicketModel UpdateTicket(TicketModel model)
        {
            using (IDbConnection connection = OpenConnection())
            {
                string sql = "ProcTicketMaster";

                var param = new
                {
                    PrcType = 9,
                    TicketID = model.TicketID,
                    TicketNo = model.TicketNo,
                    Title = model.Title,
                    Description = model.Description,
                    CategoryID = model.CategoryID,
                    Priority = model.Priority,
                    ChangedBy = model.ChangedBy,
                    CompanyName = model.CompanyName,
                    ContactPerson = model.ContactPerson,
                    ContactNo = model.ContactNo,
                    EmailID = model.EmailID,
                    StartDate = model.StartDate,
                    EndDate = model.EndDate,
                    Problem = model.Problem,
                    Remarks = model.Remarks,
                    OtherRemarks = model.OtherRemarks,
                    AssignBy = model.AssignBy,
                    AssignedTo = model.AssignedTo,
                    AssignByName = model.AssignByName,
                    AssignedToName = model.AssignedToName,
                };

                return connection.Query<TicketModel>(
                    sql,
                    param,
                    null,
                    true,
                    2000,
                    CommandType.StoredProcedure
                ).FirstOrDefault();
            }
        }


        // 10. Delete Ticket
        public decimal DeleteTicket(decimal TicketID)
        {
            using (IDbConnection connection = OpenConnection())
            {
                string sql = "ProcTicketMaster";

                var param = new
                {
                    PrcType = 10,
                    TicketID = TicketID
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

        // =========================================================
        // Ticket Summary Report Data
        // =========================================================
     public List<dynamic> GetTicketSummaryReport(
     DateTime? FromDate,
     DateTime? ToDate,
     string Status,
     string Priority,
     string AssignedToName,
     decimal CurrentUserID,
     bool IsAdmin)
        {
            using (IDbConnection connection = OpenConnection())
            {
                string sql = "ProcReportTicketSummary";

                var param = new
                {
                    FromDate = FromDate,
                    ToDate = ToDate,
                    Status = Status,
                    Priority = Priority,
                    AssignedToName = AssignedToName,
                    CurrentUserID = CurrentUserID,
                    IsAdmin = IsAdmin
                };

                return connection.Query(
                    sql,
                    param,
                    null,
                    true,
                    2000,
                    CommandType.StoredProcedure
                ).ToList();
            }
        }

        // =========================================================
        // Ticket Performance Report Data
        // =========================================================

        public List<dynamic> GetTicketPerformanceReport(
    DateTime? FromDate,
    DateTime? ToDate,
    string Status,
    string Priority,
    string AssignedToName,
    decimal CurrentUserID,
    bool IsAdmin)
        {
            using (IDbConnection connection = OpenConnection())
            {
                string sql = "ProcReportTicketPerformance";

                var param = new
                {
                    FromDate = FromDate,
                    ToDate = ToDate,
                    Status = Status,
                    Priority = Priority,
                    AssignedToName = AssignedToName,
                    CurrentUserID = CurrentUserID,
                    IsAdmin = IsAdmin
                };

                return connection.Query(
                    sql,
                    param,
                    null,
                    true,
                    2000,
                    CommandType.StoredProcedure
                ).ToList();
            }
        }
        // =========================================================
        //  Get Ticket Assignment History
        // =========================================================
        public List<dynamic> GetTicketAssignmentHistory(decimal TicketID)
        {
            using (IDbConnection connection = OpenConnection())
            {
                string sql = "ProcTicketMaster";

                var param = new
                {
                    PrcType = 11,
                    TicketID = TicketID
                };

                return connection.Query(
                    sql,
                    param,
                    null,
                    true,
                    2000,
                    CommandType.StoredProcedure
                ).ToList();
            }
        }

        // =========================================================
        //  Get Ticket Priority History
        // =========================================================
        public List<dynamic> GetTicketPriorityHistory(decimal TicketID)
        {
            using (IDbConnection connection = OpenConnection())
            {
                string sql = "ProcTicketMaster";

                var param = new
                {
                    PrcType = 12,
                    TicketID = TicketID
                };

                return connection
                    .Query(
                        sql,
                        param,
                        null,
                        true,
                        2000,
                        CommandType.StoredProcedure
                    )
                    .ToList();
            }
        }

         public dynamic AddTicketComment(
         decimal TicketID,
         string Comment,
         decimal CommentedBy)
         {
            using (IDbConnection connection = OpenConnection())
            {
                string sql = "ProcTicketMaster";

                var param = new
                {
                    PrcType = 13,
                    TicketID = TicketID,
                    Remarks = Comment,
                    ChangedBy = CommentedBy
                };

                return connection.QueryFirstOrDefault(
                    sql,
                    param,
                    null,
                    2000,
                    CommandType.StoredProcedure
                );
            }
         }


        public List<dynamic> GetTicketCommentHistory(decimal TicketID)
        {
            using (IDbConnection connection = OpenConnection())
            {
                string sql = "ProcTicketMaster";

                var param = new
                {
                    PrcType = 14,
                    TicketID = TicketID
                };

                return connection.Query(
                    sql,
                    param,
                    null,
                    true,
                    2000,
                    CommandType.StoredProcedure
                ).ToList();
            }
        }

        public bool HasPermission(decimal userID, string permissionKey)
        {
            using (IDbConnection connection = OpenConnection())
            {
                string sql = @"
            SELECT COUNT(1)
            FROM dbo.UserPermissions UP
            INNER JOIN dbo.PermissionMaster PM
                ON PM.PermissionKey = UP.PermissionKey
            WHERE UP.UserID = @UserID
              AND UP.PermissionKey = @PermissionKey
              AND UP.IsAllowed = 1
              AND PM.IsActive = 1;";

                return connection.ExecuteScalar<int>(
                    sql,
                    new
                    {
                        UserID = userID,
                        PermissionKey = permissionKey
                    }) > 0;
            }
        }
    }
}