using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using RMCERPAPI.Models;
using RMCERPAPI.Repository;
using System;
using System.IO;
using RMCERPAPI.Services;
using System.Threading.Tasks;
using System.Security.Claims;
using Microsoft.AspNetCore.Http;

namespace RMCERPAPI.Controllers
{
    [Route("api/[controller]/[action]")]
    [ApiController]
    [Authorize]
    public class TicketController : ControllerBase
    {
        private readonly TicketRepository _ticketRepository;
        private readonly EmailService _emailService;

        public TicketController(
            TicketRepository ticketRepository,
            EmailService emailService)
        {
            _ticketRepository = ticketRepository;
            _emailService = emailService;
        } 


        // =========================================
        // 1. Get Ticket List
        // =========================================
        [HttpGet]
        public IActionResult GetTicketList()
        {
            try
            {
                var data = _ticketRepository.GetTicketList(
                                GetCurrentUserID(),
                                GetCurrentRole()
                           );

                return Ok(new
                {
                    Data = data,
                    Status = 1,
                    Message = "Ticket list fetched successfully."
                });
            }
            catch (Exception ex)
            {
                return BadRequest(new
                {
                    Status = 0,
                    Message = $"Error fetching ticket list: {ex.Message}"
                });
            }
        }


        [HttpGet]
        public IActionResult GetTicketListPaged(
            string ticketNo = null,
            string status = null,
            string priority = null,
            decimal? categoryID = null,
            decimal? assignedTo = null,
            DateTime? fromDate = null,
            DateTime? toDate = null,
            int pageNumber = 1,
            int pageSize = 10)
        {
            try
            {

                var userIdClaim = User.FindFirst(ClaimTypes.NameIdentifier)?.Value;
                var userRole = User.FindFirst(ClaimTypes.Role)?.Value;

                if (!decimal.TryParse(userIdClaim, out decimal currentUserID) ||
                    string.IsNullOrWhiteSpace(userRole))
                {
                    return Unauthorized(new
                    {
                        Status = 0,
                        Message = "Invalid user identity."
                    });
                }


                pageNumber = pageNumber < 1 ? 1 : pageNumber;
                pageSize = pageSize < 1 ? 10 : pageSize;
                pageSize = pageSize > 100 ? 100 : pageSize;

                if (fromDate.HasValue && toDate.HasValue &&
                    fromDate.Value.Date > toDate.Value.Date)
                {
                    return BadRequest(new
                    {
                        Status = 0,
                        Message = "From Date cannot be greater than To Date."
                    });
                }

                int totalRecords;

                    var data = _ticketRepository.GetTicketListPaged(
                    ticketNo,
                    status,
                    priority,
                    categoryID,
                    assignedTo,
                    fromDate,
                    toDate,
                    pageNumber,
                    pageSize,
                    currentUserID,
                    userRole,
                    out totalRecords
                );


                return Ok(new
                {
                    Data = data,
                    TotalRecords = totalRecords,
                    PageNumber = pageNumber,
                    PageSize = pageSize,
                    TotalPages = (int)Math.Ceiling(
                        (double)totalRecords / pageSize
                    ),
                    Status = 1,
                    Message = "Ticket list fetched successfully."
                });
            }
            catch (Exception ex)
            {
                return BadRequest(new
                {
                    Status = 0,
                    Message = $"Error fetching ticket list: {ex.Message}"
                });
            }
        }

        // =========================================
        // Get Escalated Tickets
        // =========================================

        [HttpGet]
        [Authorize]
        public IActionResult GetEscalatedTickets()
        {
            try
            {
                if (!string.Equals(
                        GetCurrentRole(),
                        "Admin",
                        StringComparison.OrdinalIgnoreCase)
                   && !HasTicketPermission("EscalatedTickets.View"))
                {
                    return Forbid();
                }

                var data = _ticketRepository.GetEscalatedTickets();

                return Ok(new
                {
                    Data = data,
                    Status = 1,
                    Message = "Escalated tickets fetched successfully."
                });
            }
            catch (Exception ex)
            {
                return BadRequest(new
                {
                    Status = 0,
                    Message = $"Error fetching escalated tickets: {ex.Message}"
                });
            }
        }

        // =========================================
        // Send Ticket Mail
        // =========================================
        [HttpPost]
        public async Task<IActionResult> SendTicketMail(
            string ToEmail,
            string Subject,
            string Body)
        {
            try
            {
                if (string.IsNullOrWhiteSpace(ToEmail))
                {
                    return BadRequest(new
                    {
                        Status = 0,
                        Message = "Email ID is required."
                    });
                }

                if (string.IsNullOrWhiteSpace(Subject))
                {
                    return BadRequest(new
                    {
                        Status = 0,
                        Message = "Email subject is required."
                    });
                }

                if (string.IsNullOrWhiteSpace(Body))
                {
                    return BadRequest(new
                    {
                        Status = 0,
                        Message = "Email body is required."
                    });
                }

                await _emailService.SendEmailAsync(
                    ToEmail,
                    Subject,
                    Body
                );

                return Ok(new
                {
                    Status = 1,
                    Message = "Mail sent successfully."
                });
            }
            catch (Exception ex)
            {
                return BadRequest(new
                {
                    Status = 0,
                    Message = $"Error sending mail: {ex.Message}"
                });
            }
        }


        // =========================================
        // 2. Get Ticket By ID
        // =========================================

        [HttpGet]
        public IActionResult GetTicketByID(decimal TicketID)
        {
            try
            {
                var userIdClaim = User.FindFirst(ClaimTypes.NameIdentifier)?.Value;
                var userRole = User.FindFirst(ClaimTypes.Role)?.Value;

                if (!decimal.TryParse(userIdClaim, out decimal currentUserID) ||
                    string.IsNullOrWhiteSpace(userRole))
                {
                    return Unauthorized(new
                    {
                        Status = 0,
                        Message = "Invalid user identity."
                    });
                }

                var data = _ticketRepository.GetTicketByID(
                               TicketID,
                               GetCurrentUserID(),
                               GetCurrentRole()
                           );

                if (data == null)
                {
                    return NotFound(new
                    {
                        Status = 0,
                        Message = "Ticket not found."
                    });
                }

                bool isAdmin = userRole.Equals(
                    "Admin", StringComparison.OrdinalIgnoreCase);

                bool isAssigned = data.AssignedTo == currentUserID;
                bool isCreator = data.CreatedBy == currentUserID;

                if (!isAdmin)
                {
                    if (!HasTicketPermission("Ticket.View"))
                    {
                        return PermissionDenied();
                    }

                    bool hasAccess =
                         (userRole.Equals(
                             "Support Executive",
                            StringComparison.OrdinalIgnoreCase) && isAssigned) ||
                         (userRole.Equals(
                             "Developer",
                            StringComparison.OrdinalIgnoreCase) && isAssigned) ||
                         (userRole.Equals(
                             "Sales/Marketing",
                            StringComparison.OrdinalIgnoreCase) && isCreator);

                    if (!hasAccess)
                    {
                        return StatusCode(403, new
                        {
                            Status = 0,
                            Message = "You are not authorized to access this ticket."
                        });
                    }
                }

                return Ok(new
                {
                    Data = data,
                    Status = 1,
                    Message = "Ticket fetched successfully."
                });
            }
            catch (Exception ex)
            {
                return BadRequest(new
                {
                    Status = 0,
                    Message = $"Error fetching ticket: {ex.Message}"
                });
            }
        }


        // =========================================
        // 3. Create Ticket
        // =========================================

        [HttpPost]
        public IActionResult AddTicket([FromBody] TicketModel model)
        {
            try
            {
                if (model == null)
                {
                    return BadRequest(new
                    {
                        Status = 0,
                        Message = "Invalid ticket data."
                    });
                }

                if (string.IsNullOrWhiteSpace(model.Title))
                {
                    return BadRequest(new
                    {
                        Status = 0,
                        Message = "Title is required."
                    });
                }

                if (model.CategoryID <= 0)
                {
                    return BadRequest(new
                    {
                        Status = 0,
                        Message = "Category is required."
                    });
                }

                if (string.IsNullOrWhiteSpace(model.Priority))
                {
                    return BadRequest(new
                    {
                        Status = 0,
                        Message = "Priority is required."
                    });
                }

                var userIdClaim = User.FindFirst(ClaimTypes.NameIdentifier)?.Value;
                var userRole = User.FindFirst(ClaimTypes.Role)?.Value;

                if (!decimal.TryParse(userIdClaim, out decimal currentUserID) ||
                    string.IsNullOrWhiteSpace(userRole))
                {
                    return Unauthorized(new
                    {
                        Status = 0,
                        Message = "Invalid user identity."
                    });
                }

                bool isAdmin = userRole.Equals(
                    "Admin", StringComparison.OrdinalIgnoreCase);

                if (!isAdmin && !HasTicketPermission("Ticket.Create"))
                {
                    return PermissionDenied();
                }

                //if (!isAdmin &&
                //    userRole != "Support Executive" &&
                //    userRole != "Sales/Marketing" &&
                //    userRole != "User")
                //{
                //    return StatusCode(403, new
                //    {
                //        Status = 0,
                //        Message = "Your role is not allowed to create tickets."
                //    });
                //}

                // Always trust the authenticated identity, not frontend data.
                model.CreatedBy = currentUserID;

                decimal ticketID = _ticketRepository.AddTicket(model);

                return Ok(new
                {
                    TicketID = ticketID,
                    Status = 1,
                    Message = "Ticket created successfully."
                });
            }
            catch (Exception ex)
            {
                return BadRequest(new
                {
                    Status = 0,
                    Message = $"Error creating ticket: {ex.Message}"
                });
            }
        }



        // =========================================
        // 4. Assign Ticket
        // =========================================

        [HttpPut]
        public IActionResult AssignTicket(
            decimal TicketID,
            decimal AssignedTo,
            decimal AssignBy)
        {
            try
            {
                if (TicketID <= 0 || AssignedTo <= 0)
                {
                    return BadRequest(new
                    {
                        Status = 0,
                        Message = "Invalid TicketID or AssignedTo."
                    });
                }

                var userIdClaim = User.FindFirst(ClaimTypes.NameIdentifier)?.Value;
                var userRole = User.FindFirst(ClaimTypes.Role)?.Value;

                if (!decimal.TryParse(userIdClaim, out decimal currentUserID) ||
                    string.IsNullOrWhiteSpace(userRole))
                {
                    return Unauthorized(new
                    {
                        Status = 0,
                        Message = "Invalid user identity."
                    });
                }

                // Admin bypasses individual permission checks.
                if (!HasTicketPermission("Ticket.Assign"))
                {
                    return PermissionDenied();
                }

                // Verify that the current user can access this ticket.
                var ticket = _ticketRepository.GetTicketByID(
                    TicketID,
                    currentUserID,
                    userRole);

                if (ticket == null)
                {
                    return NotFound(new
                    {
                        Status = 0,
                        Message = "Ticket not found."
                    });
                }

                if (!HasAccessToTicket(ticket))
                {
                    return PermissionDenied();
                }

                // Never trust AssignBy supplied by the frontend.
                AssignBy = currentUserID;

                var data = _ticketRepository.AssignTicket(
                    TicketID,
                    AssignedTo,
                    AssignBy);

                if (data == null)
                {
                    return NotFound(new
                    {
                        Status = 0,
                        Message = "Ticket not found."
                    });
                }

                return Ok(new
                {
                    Data = data,
                    Status = 1,
                    Message = "Ticket assigned successfully."
                });
            }
            catch (UnauthorizedAccessException)
            {
                return Unauthorized(new
                {
                    Status = 0,
                    Message = "Invalid user identity."
                });
            }
            catch (Microsoft.Data.SqlClient.SqlException ex)
            {
                if (ex.Number == 50001)
                {
                    return BadRequest(new
                    {
                        Status = 0,
                        Message = "Selected assignment user is inactive or has an invalid role."
                    });
                }

                if (ex.Number == 50002)
                {
                    return BadRequest(new
                    {
                        Status = 0,
                        Message = "Assigning user was not found."
                    });
                }

                // Log the exception internally; do not expose database details.
                return StatusCode(500, new
                {
                    Status = 0,
                    Message = "An error occurred while assigning the ticket."
                });
            }
            catch (Exception)
            {
                return StatusCode(500, new
                {
                    Status = 0,
                    Message = "An unexpected error occurred while assigning the ticket."
                });
            }
        }

        // =========================================
        // 5. Change Ticket Status
        // =========================================

        [HttpPut]
        public IActionResult ChangeStatus(
            decimal TicketID,
            string Status,
            string OldStatus,
            decimal ChangedBy)
        {
            try
            {
                var userIdClaim = User.FindFirst(ClaimTypes.NameIdentifier)?.Value;
                var userRole = User.FindFirst(ClaimTypes.Role)?.Value;

                if (!decimal.TryParse(userIdClaim, out decimal currentUserID) ||
                    string.IsNullOrWhiteSpace(userRole))
                {
                    return Unauthorized(new
                    {
                        Status = 0,
                        Message = "Invalid user identity."
                    });
                }

                if (TicketID <= 0 || string.IsNullOrWhiteSpace(Status))
                {
                    return BadRequest(new
                    {
                        Status = 0,
                        Message = "Valid TicketID and Status are required."
                    });
                }

                var ticket = _ticketRepository.GetTicketByID(
                                  TicketID,
                                  GetCurrentUserID(),
                                  GetCurrentRole()
                             );

                if (ticket == null)
                {
                    return NotFound(new
                    {
                        Status = 0,
                        Message = "Ticket not found."
                    });
                }

                string requestedStatus = Status.Trim();

                bool isAdmin = userRole.Equals(
                    "Admin", StringComparison.OrdinalIgnoreCase);

                if (!isAdmin)
                {
                    if (!HasTicketPermission("Ticket.ChangeStatus"))
                    {
                        return PermissionDenied();
                    }

                    bool isCreator = ticket.CreatedBy == currentUserID;
                    bool isAssigned = ticket.AssignedTo == currentUserID;

                    if (userRole.Equals(
                        "Sales/Marketing",
                        StringComparison.OrdinalIgnoreCase))
                    {
                        if (!isCreator)
                            return Forbid();
                    }
                    else if (userRole.Equals(
                        "Support Executive",
                        StringComparison.OrdinalIgnoreCase) ||
                             userRole.Equals(
                        "Developer",
                        StringComparison.OrdinalIgnoreCase))
                    {
                        if (!isAssigned)
                            return Forbid();

                        if (userRole.Equals(
                            "Developer",
                            StringComparison.OrdinalIgnoreCase))
                        {
                            if (!requestedStatus.Equals(
                                    "In Progress",
                                    StringComparison.OrdinalIgnoreCase) &&
                                !requestedStatus.Equals(
                                    "Resolved",
                                    StringComparison.OrdinalIgnoreCase))
                            {
                                return BadRequest(new
                                {
                                    Status = 0,
                                    Message = "Developers can only change status to In Progress or Resolved."
                                });
                            }
                        }
                    }
                    else
                    {
                        return Forbid();
                    }
                }

                // Always use the status currently stored in the database.
                // Never trust ChangedBy or OldStatus from the frontend.
                var data = _ticketRepository.ChangeStatus(
                    TicketID,
                    requestedStatus,
                    ticket.Status,
                    currentUserID);

                if (data == null)
                {
                    return NotFound(new
                    {
                        Status = 0,
                        Message = "Ticket not found."
                    });
                }

                return Ok(new
                {
                    Data = data,
                    Status = 1,
                    Message = "Ticket status updated successfully."
                });
            }
            catch (Exception ex)
            {
                return BadRequest(new
                {
                    Status = 0,
                    Message = $"Error updating ticket status: {ex.Message}"
                });
            }
        }

        // =========================================
        // 6. Get Ticket History
        // =========================================
        [HttpGet]
        public IActionResult GetTicketHistory(decimal TicketID)
        {
            try
            {
                if (TicketID <= 0)
                    return BadRequest(new { Status = 0, Message = "Invalid TicketID." });

                decimal currentUserID = GetCurrentUserID();
                string currentRole = GetCurrentRole();

                var ticket = _ticketRepository.GetTicketByID(
                    TicketID, currentUserID, currentRole);

                if (ticket == null)
                    return NotFound(new { Status = 0, Message = "Ticket not found." });

                if (!HasAccessToTicket(ticket))
                    return PermissionDenied();

                if (!HasTicketPermission("Ticket.ViewHistory"))
                    return PermissionDenied();

                var data = _ticketRepository.GetTicketHistory(TicketID);

                return Ok(new
                {
                    Data = data,
                    Status = 1,
                    Message = "Ticket history fetched successfully."
                });
            }
            catch (UnauthorizedAccessException)
            {
                return Unauthorized(new { Status = 0, Message = "Invalid user identity." });
            }
            catch (Exception ex)
            {
                return BadRequest(new
                {
                    Status = 0,
                    Message = $"Error fetching ticket history: {ex.Message}"
                });
            }
        }

        // =========================================
        //  GetTicketAssignmentHistory
        // =========================================
        [HttpGet]
        public IActionResult GetTicketAssignmentHistory(decimal TicketID)
        {
            try
            {
                if (TicketID <= 0)
                    return BadRequest(new { Status = 0, Message = "Invalid TicketID." });

                decimal currentUserID = GetCurrentUserID();
                string currentRole = GetCurrentRole();

                var ticket = _ticketRepository.GetTicketByID(
                    TicketID, currentUserID, currentRole);

                if (ticket == null)
                    return NotFound(new { Status = 0, Message = "Ticket not found." });

                if (!HasAccessToTicket(ticket))
                    return PermissionDenied();

                if (!HasTicketPermission("Ticket.ViewHistory"))
                    return PermissionDenied();

                var data = _ticketRepository.GetTicketAssignmentHistory(TicketID);

                return Ok(new
                {
                    Data = data,
                    Status = 1,
                    Message = "Ticket assignment history fetched successfully."
                });
            }
            catch (UnauthorizedAccessException)
            {
                return Unauthorized(new { Status = 0, Message = "Invalid user identity." });
            }
            catch (Exception ex)
            {
                return BadRequest(new
                {
                    Status = 0,
                    Message = $"Error fetching assignment history: {ex.Message}"
                });
            }
        }

        // =========================================
        // GetTicketPriorityHistory
        // =========================================
        [HttpGet]
        public IActionResult GetTicketPriorityHistory(decimal TicketID)
        {
            try
            {
                if (TicketID <= 0)
                    return BadRequest(new { Status = 0, Message = "Invalid TicketID." });

                decimal currentUserID = GetCurrentUserID();
                string currentRole = GetCurrentRole();

                var ticket = _ticketRepository.GetTicketByID(
                    TicketID, currentUserID, currentRole);

                if (ticket == null)
                    return NotFound(new { Status = 0, Message = "Ticket not found." });

                if (!HasAccessToTicket(ticket))
                    return PermissionDenied();

                if (!HasTicketPermission("Ticket.ViewHistory"))
                    return PermissionDenied();

                var data = _ticketRepository.GetTicketPriorityHistory(TicketID);

                return Ok(new
                {
                    Data = data,
                    Status = 1,
                    Message = "Ticket priority history fetched successfully."
                });
            }
            catch (UnauthorizedAccessException)
            {
                return Unauthorized(new { Status = 0, Message = "Invalid user identity." });
            }
            catch (Exception ex)
            {
                return BadRequest(new
                {
                    Status = 0,
                    Message = $"Error fetching priority history: {ex.Message}"
                });
            }
        }

        // =========================================
        // Add Ticket Comment
        // =========================================

        [HttpPost]
        public IActionResult AddTicketComment(
            decimal TicketID,
            string Comment,
            decimal CommentedBy)
        {
            try
            {
                if (TicketID <= 0)
                {
                    return BadRequest(new
                    {
                        Status = 0,
                        Message = "Invalid TicketID."
                    });
                }

                if (string.IsNullOrWhiteSpace(Comment))
                {
                    return BadRequest(new
                    {
                        Status = 0,
                        Message = "Comment is required."
                    });
                }

                var userIdClaim = User.FindFirst(ClaimTypes.NameIdentifier)?.Value;
                var userRole = User.FindFirst(ClaimTypes.Role)?.Value;

                if (!decimal.TryParse(userIdClaim, out decimal currentUserID) ||
                    string.IsNullOrWhiteSpace(userRole))
                {
                    return Unauthorized(new
                    {
                        Status = 0,
                        Message = "Invalid user identity."
                    });
                }

                var ticket = _ticketRepository.GetTicketByID(
                                 TicketID,
                                 GetCurrentUserID(),
                                 GetCurrentRole()
                             );

                if (ticket == null)
                {
                    return NotFound(new
                    {
                        Status = 0,
                        Message = "Ticket not found."
                    });
                }

                bool isAdmin = userRole.Equals(
                    "Admin", StringComparison.OrdinalIgnoreCase);

                if (!isAdmin)
                {
                    if (!HasTicketPermission("Ticket.AddComment"))
                    {
                        return PermissionDenied();
                    }

                    if (!HasAccessToTicket(ticket))
                    {
                        return PermissionDenied();
                    }
                }

                // Always use the authenticated user's ID.
                CommentedBy = currentUserID;

                var data = _ticketRepository.AddTicketComment(
                    TicketID,
                    Comment,
                    CommentedBy);

                return Ok(new
                {
                    Data = data,
                    Status = 1,
                    Message = "Comment added successfully."
                });
            }
            catch (Exception ex)
            {
                return BadRequest(new
                {
                    Status = 0,
                    Message = $"Error adding comment: {ex.Message}"
                });
            }
        }

        // =========================================
        // GetTicketCommentHistory
        // =========================================


        [HttpGet]
        public IActionResult GetTicketCommentHistory(decimal TicketID)
        {
            try
            {
                if (TicketID <= 0)
                    return BadRequest(new
                    {
                        Status = 0,
                        Message = "Invalid TicketID."
                    });

                decimal currentUserID = GetCurrentUserID();
                string currentRole = GetCurrentRole();

                var ticket = _ticketRepository.GetTicketByID(
                    TicketID, currentUserID, currentRole);

                if (ticket == null)
                    return NotFound(new
                    {
                        Status = 0,
                        Message = "Ticket not found."
                    });

                if (!HasAccessToTicket(ticket))
                    return PermissionDenied();

                if (!HasTicketPermission("Ticket.ViewHistory"))
                    return PermissionDenied();

                var data = _ticketRepository.GetTicketCommentHistory(TicketID);

                return Ok(new
                {
                    Data = data,
                    Status = 1,
                    Message = "Ticket comment history fetched successfully."
                });
            }
            catch (UnauthorizedAccessException)
            {
                return Unauthorized(new
                {
                    Status = 0,
                    Message = "Invalid user identity."
                });
            }
            catch (Exception ex)
            {
                return BadRequest(new
                {
                    Status = 0,
                    Message = $"Error fetching comment history: {ex.Message}"
                });
            }
        }



        // =========================================
        // 7. Get Categories
        // =========================================
        [HttpGet]
        public IActionResult GetCategories()
        {
            try
            {
                var data = _ticketRepository.GetCategories();

                return Ok(new
                {
                    Data = data,
                    Status = 1,
                    Message = "Ticket categories fetched successfully."
                });
            }
            catch (Exception ex)
            {
                return BadRequest(new
                {
                    Status = 0,
                    Message = $"Error fetching categories: {ex.Message}"
                });
            }
        }


        // =========================================
        // 8. Get Support Executives
        // =========================================
        [HttpGet]
        public IActionResult GetSupportExecutives()
        {
            try
            {
                if (!HasTicketPermission("Ticket.Assign"))
                {
                    return PermissionDenied();
                }

                var data = _ticketRepository.GetSupportExecutives();

                return Ok(new
                {
                    Data = data,
                    Status = 1,
                    Message = "Assignment candidates fetched successfully."
                });
            }
            catch (UnauthorizedAccessException)
            {
                return Unauthorized(new
                {
                    Status = 0,
                    Message = "Invalid user identity."
                });
            }
            catch (Exception ex)
            {
                return BadRequest(new
                {
                    Status = 0,
                    Message = $"Error fetching assignment candidates: {ex.Message}"
                });
            }
        }


        // =========================================
        // UpdateTicket
        // =========================================

        [HttpPut]
        public IActionResult UpdateTicket([FromBody] TicketModel model)
        {
            try
            {
                if (model == null)
                {
                    return BadRequest(new
                    {
                        Status = 0,
                        Message = "Invalid ticket data."
                    });
                }

                if (model.TicketID <= 0)
                {
                    return BadRequest(new
                    {
                        Status = 0,
                        Message = "TicketID is required."
                    });
                }

                var userIdClaim = User.FindFirst(ClaimTypes.NameIdentifier)?.Value;
                var userRole = User.FindFirst(ClaimTypes.Role)?.Value;

                if (!decimal.TryParse(userIdClaim, out decimal currentUserID) ||
                    string.IsNullOrWhiteSpace(userRole))
                {
                    return Unauthorized(new
                    {
                        Status = 0,
                        Message = "Invalid user identity."
                    });
                }

                var ticket = _ticketRepository.GetTicketByID(model.TicketID,
                                  GetCurrentUserID(),
                                  GetCurrentRole()
                             );

                if (ticket == null)
                {
                    return NotFound(new
                    {
                        Status = 0,
                        Message = "Ticket not found."
                    });
                }

                bool isAdmin = userRole.Equals(
                    "Admin", StringComparison.OrdinalIgnoreCase);

       
                if (!isAdmin)
                {
                    if (!HasTicketPermission("Ticket.Edit"))
                    {
                        return PermissionDenied();
                    }

                    if (!HasAccessToTicket(ticket))
                    {
                        return PermissionDenied();
                    }

                    // Preserve the existing rule: only Admin can change priority.
                    if (!string.Equals(
                            model.Priority?.Trim(),
                            ticket.Priority?.Trim(),
                            StringComparison.OrdinalIgnoreCase))
                    {
                        return StatusCode(403, new
                        {
                            Status = 0,
                            Message = "Only Admin can change ticket priority."
                        });
                    }
                }

                if (string.IsNullOrWhiteSpace(model.Title))
                {
                    return BadRequest(new
                    {
                        Status = 0,
                        Message = "Title is required."
                    });
                }

                if (model.CategoryID <= 0)
                {
                    return BadRequest(new
                    {
                        Status = 0,
                        Message = "Category is required."
                    });
                }

                if (string.IsNullOrWhiteSpace(model.Priority))
                {
                    return BadRequest(new
                    {
                        Status = 0,
                        Message = "Priority is required."
                    });
                }

                // Never trust the user identity supplied by the frontend.
                model.ChangedBy = currentUserID;

                var data = _ticketRepository.UpdateTicket(model);

                if (data == null)
                {
                    return NotFound(new
                    {
                        Status = 0,
                        Message = "Ticket not found."
                    });
                }

                return Ok(new
                {
                    Data = data,
                    Status = 1,
                    Message = "Ticket updated successfully."
                });
            }
            catch (Exception ex)
            {
                return BadRequest(new
                {
                    Status = 0,
                    Message = $"Error updating ticket: {ex.Message}"
                });
            }
        }

        // =========================================
        // DeleteTicket
        // =========================================

        [HttpDelete]
        public IActionResult DeleteTicket(decimal TicketID)
        {
            try
            {
                if (TicketID <= 0)
                {
                    return BadRequest(new
                    {
                        Status = 0,
                        Message = "Invalid TicketID."
                    });
                }

                var userIdClaim = User.FindFirst(ClaimTypes.NameIdentifier)?.Value;
                var userRole = User.FindFirst(ClaimTypes.Role)?.Value;

                if (!decimal.TryParse(userIdClaim, out decimal currentUserID) ||
                    string.IsNullOrWhiteSpace(userRole))
                {
                    return Unauthorized(new
                    {
                        Status = 0,
                        Message = "Invalid user identity."
                    });
                }

                var ticket = _ticketRepository.GetTicketByID(
                                  TicketID,
                                  GetCurrentUserID(),
                                  GetCurrentRole()
                             );

                if (ticket == null)
                {
                    return NotFound(new
                    {
                        Status = 0,
                        Message = "Ticket not found."
                    });
                }

                bool isAdmin = userRole.Equals(
                    "Admin", StringComparison.OrdinalIgnoreCase);

                if (!isAdmin)
                {
                    if (!HasTicketPermission("Ticket.Delete"))
                    {
                        return PermissionDenied();
                    }

                    if (!HasAccessToTicket(ticket))
                    {
                        return PermissionDenied();
                    }
                }

                decimal deletedTicketID =
                    _ticketRepository.DeleteTicket(TicketID);

                if (deletedTicketID <= 0)
                {
                    return NotFound(new
                    {
                        Status = 0,
                        Message = "Ticket not found."
                    });
                }

                return Ok(new
                {
                    TicketID = deletedTicketID,
                    Status = 1,
                    Message = "Ticket deleted successfully."
                });
            }
            catch (Exception ex)
            {
                return BadRequest(new
                {
                    Status = 0,
                    Message = $"Error deleting ticket: {ex.Message}"
                });
            }
        }


        // =========================================================
        // GENERATE TICKET SUMMARY REPORT
        // =========================================================
        //[Authorize(Roles = "Admin, Support Executive, User")]
        //[HttpGet]
        //public IActionResult GenerateTicketSummaryReport(
        //    string FromDate = null,
        //    string ToDate = null,
        //    string Status = null,
        //    string Priority = null,
        //    string AssignedToName = null)
        //{
        //    try
        //    {
        //        string reportUrl =
        //            "https://localhost:44390/CrystalReports/ReportViewer.aspx" +
        //            "?ReportName=TicketSummary" +
        //            "&TableName=TicketSummary" +
        //            "&FromDate=" + Uri.EscapeDataString(FromDate ?? "") +
        //            "&ToDate=" + Uri.EscapeDataString(ToDate ?? "") +
        //            "&Status=" + Uri.EscapeDataString(Status ?? "") +
        //            "&Priority=" + Uri.EscapeDataString(Priority ?? "") +
        //            "&AssignedToName=" + Uri.EscapeDataString(AssignedToName ?? "");

        //        return Ok(new
        //        {
        //            Data = new
        //            {
        //                ReportUrl = reportUrl
        //            },
        //            Status = 1,
        //            Message = "Ticket Summary report URL generated successfully."
        //        });
        //    }
        //    catch (Exception ex)
        //    {
        //        return BadRequest(new
        //        {
        //            Status = 0,
        //            Message = $"Error generating Ticket Summary report: {ex.Message}"
        //        });
        //    }
        //}

        // =========================================================
        // EXPORT TICKET SUMMARY TO EXCEL
        // =========================================================

        [HttpGet]
        [Authorize(Roles = "Admin,Support Executive,User")]
        public IActionResult ExportTicketSummaryExcel(
        DateTime? FromDate = null,
        DateTime? ToDate = null,
        string Status = null,
        string Priority = null,
        string AssignedToName = null)
        {
            try
            {
                var data = _ticketRepository.GetTicketSummaryReport(
                    FromDate,
                    ToDate,
                    Status,
                    Priority,
                    AssignedToName
                );

                using (var workbook = new ClosedXML.Excel.XLWorkbook())
                {
                    var worksheet = workbook.Worksheets.Add("Ticket Summary");

                    // =========================
                    // Headers
                    // =========================
                    worksheet.Cell(1, 1).Value = "Ticket No";
                    worksheet.Cell(1, 2).Value = "Title";
                    worksheet.Cell(1, 3).Value = "Category";
                    worksheet.Cell(1, 4).Value = "Priority";
                    worksheet.Cell(1, 5).Value = "Status";
                    worksheet.Cell(1, 6).Value = "AssignedToName";
                    worksheet.Cell(1, 7).Value = "Created Date";

                    // =========================
                    // Header Styling
                    // =========================
                    var headerRange = worksheet.Range(1, 1, 1, 7);

                    headerRange.Style.Font.Bold = true;

                    headerRange.Style.Alignment.Horizontal =
                        ClosedXML.Excel.XLAlignmentHorizontalValues.Center;

                    headerRange.Style.Alignment.Vertical =
                        ClosedXML.Excel.XLAlignmentVerticalValues.Center;

                    int row = 2;

                    // =========================
                    // Data
                    // =========================
                    foreach (var item in data)
                    {
                        worksheet.Cell(row, 1).Value =
                            item.TicketNo ?? "";

                        worksheet.Cell(row, 2).Value =
                            item.Title ?? "";

                        worksheet.Cell(row, 3).Value =
                            item.Category ?? "";

                        worksheet.Cell(row, 4).Value =
                            item.Priority ?? "";

                        worksheet.Cell(row, 5).Value =
                            item.Status ?? "";

                        worksheet.Cell(row, 6).Value =
                            item.AssignedToName ?? "";

                        // Created Date
                        // Write as formatted text so Excel does not
                        // automatically right-align or show ####
                        worksheet.Cell(row, 7).Value =
                            item.CreatedDate.ToString("dd-MM-yyyy HH:mm:ss");

                        // Exact center alignment for Created Date
                        worksheet.Cell(row, 7).Style.Alignment.Horizontal =
                            ClosedXML.Excel.XLAlignmentHorizontalValues.Center;

                        worksheet.Cell(row, 7).Style.Alignment.Vertical =
                            ClosedXML.Excel.XLAlignmentVerticalValues.Center;

                        row++;
                    }

                    // =========================
                    // Column Widths
                    // =========================
                    worksheet.Column(1).Width = 15;  // Ticket No

                    worksheet.Column(2).Width = 40;  // Title
                    worksheet.Column(2).Style.Alignment.WrapText = true;

                    worksheet.Column(3).Width = 18;  // Category
                    worksheet.Column(4).Width = 15;  // Priority
                    worksheet.Column(5).Width = 15;  // Status
                    worksheet.Column(6).Width = 22;  // Assigned To

                    // Created Date
                    worksheet.Column(7).Width = 24;

                    // =========================
                    // Alignment
                    // =========================

                    // Created Date column - center
                    worksheet.Range(1, 7, row - 1, 7)
                        .Style.Alignment.Horizontal =
                        ClosedXML.Excel.XLAlignmentHorizontalValues.Center;

                    worksheet.Range(1, 7, row - 1, 7)
                        .Style.Alignment.Vertical =
                        ClosedXML.Excel.XLAlignmentVerticalValues.Center;

                    // Title column - vertical center + wrap
                    worksheet.Column(2).Style.Alignment.Vertical =
                        ClosedXML.Excel.XLAlignmentVerticalValues.Center;

                    worksheet.Column(2).Style.Alignment.WrapText = true;

                    // =========================
                    // Row Height
                    // =========================
                    worksheet.Rows().AdjustToContents();

                    using (var stream = new MemoryStream())
                    {
                        workbook.SaveAs(stream);

                        var content = stream.ToArray();

                        return File(
                            content,
                            "application/vnd.openxmlformats-officedocument.spreadsheetml.sheet",
                            "TicketSummary.xlsx"
                        );
                    }
                }
            }
            catch (Exception ex)
            {
                return BadRequest(new
                {
                    Status = 0,
                    Message = $"Error exporting Ticket Summary: {ex.Message}"
                });
            }
        }
        // =========================================================
        // SEARCH TICKET SUMMARY REPORT
        // =========================================================
        [HttpGet]
        [Authorize(Roles = "Admin,Support Executive,User")]
        public IActionResult GetTicketSummaryReport(
            DateTime? FromDate = null,
            DateTime? ToDate = null,
            string Status = null,
            string Priority = null,
            string AssignedToName = null)
        {
            try
            {
                var data = _ticketRepository.GetTicketSummaryReport(
                    FromDate,
                    ToDate,
                    Status,
                    Priority,
                    AssignedToName
                );

                return Ok(new
                {
                    Data = data,
                    Status = 1,
                    Message = "Ticket Summary fetched successfully."
                });
            }
            catch (Exception ex)
            {
                return BadRequest(new
                {
                    Status = 0,
                    Message = $"Error fetching Ticket Summary: {ex.Message}"
                });
            }
        }


        // =========================================================
        // GetTicketPerformanceReport
        // =========================================================

        [HttpGet]
        [Authorize(Roles = "Admin,Support Executive,User")]
        public IActionResult GetTicketPerformanceReport(
        DateTime? FromDate = null,
        DateTime? ToDate = null,
        string Status = null,
        string Priority = null,
        string AssignedToName = null)
        {
            try
            {
                var data = _ticketRepository.GetTicketPerformanceReport(
                    FromDate,
                    ToDate,
                    Status,
                    Priority,
                    AssignedToName
                );

                return Ok(data);
            }
            catch (Exception ex)
            {
                return BadRequest(new
                {
                    Status = 0,
                    Message = $"Error getting Ticket Performance Report: {ex.Message}"
                });
            }
        }

        // =========================================================
        // EXPORT TICKET PERFORMANCE TO EXCEL
        // =========================================================
        [HttpGet]
        [Authorize(Roles = "Admin,Support Executive,User")]
        public IActionResult ExportTicketPerformanceExcel(
            DateTime? FromDate = null,
            DateTime? ToDate = null,
            string Status = null,
            string Priority = null,
            string AssignedToName = null)
        {
            try
            {
                var data = _ticketRepository.GetTicketPerformanceReport(
                    FromDate,
                    ToDate,
                    Status,
                    Priority,
                    AssignedToName
                );

                using (var workbook = new ClosedXML.Excel.XLWorkbook())
                {
                    var worksheet =
                        workbook.Worksheets.Add("Ticket Performance");

                    // =========================
                    // Headers
                    // =========================
                    worksheet.Cell(1, 1).Value =
                        "Support Executive";

                    worksheet.Cell(1, 2).Value =
                        "Total Assigned";

                    worksheet.Cell(1, 3).Value =
                        "Resolved";

                    worksheet.Cell(1, 4).Value =
                        "Pending";

                    worksheet.Cell(1, 5).Value =
                        "Average Resolution Time";

                    // =========================
                    // Header Styling
                    // =========================
                    var headerRange =
                        worksheet.Range(1, 1, 1, 5);

                    headerRange.Style.Font.Bold = true;

                    headerRange.Style.Alignment.Horizontal =
                        ClosedXML.Excel.XLAlignmentHorizontalValues.Center;

                    headerRange.Style.Alignment.Vertical =
                        ClosedXML.Excel.XLAlignmentVerticalValues.Center;

                    int row = 2;

                    // =========================
                    // Data
                    // =========================
                    foreach (var item in data)
                    {
                        worksheet.Cell(row, 1).Value =
                            item.SupportExecutive ?? "";

                        worksheet.Cell(row, 2).Value =
                            item.TotalAssigned;

                        worksheet.Cell(row, 3).Value =
                            item.Resolved;

                        worksheet.Cell(row, 4).Value =
                            item.Pending;

                        if (item.AverageResolutionTimeHours != null)
                        {
                            worksheet.Cell(row, 5).Value =
                                item.AverageResolutionTimeHours;

                            worksheet.Cell(row, 5)
                                .Style.NumberFormat.Format =
                                "0.00";
                        }
                        else
                        {
                            worksheet.Cell(row, 5).Value =
                                "";
                        }

                        row++;
                    }

                    // =========================
                    // Column Widths
                    // =========================
                    worksheet.Column(1).Width = 25;
                    worksheet.Column(2).Width = 18;
                    worksheet.Column(3).Width = 15;
                    worksheet.Column(4).Width = 15;
                    worksheet.Column(5).Width = 28;

                    // =========================
                    // Alignment
                    // =========================
                    worksheet.Range(
                        1,
                        2,
                        row - 1,
                        5
                    ).Style.Alignment.Horizontal =
                        ClosedXML.Excel.XLAlignmentHorizontalValues.Center;

                    worksheet.Range(
                        1,
                        1,
                        row - 1,
                        5
                    ).Style.Alignment.Vertical =
                        ClosedXML.Excel.XLAlignmentVerticalValues.Center;

                    // =========================
                    // Row Height
                    // =========================
                    worksheet.Rows().AdjustToContents();

                    using (var stream = new MemoryStream())
                    {
                        workbook.SaveAs(stream);

                        var content = stream.ToArray();

                        return File(
                            content,
                            "application/vnd.openxmlformats-officedocument.spreadsheetml.sheet",
                            "TicketPerformance.xlsx"
                        );
                    }
                }
            }
            catch (Exception ex)
            {
                return BadRequest(new
                {
                    Status = 0,
                    Message =
                        $"Error exporting Ticket Performance: {ex.Message}"
                });
            }
        }

        private decimal GetCurrentUserID()
        {
            var userID = User.FindFirst(ClaimTypes.NameIdentifier)?.Value;

            if (string.IsNullOrWhiteSpace(userID) ||
                !decimal.TryParse(userID, out decimal parsedUserID))
            {
                throw new UnauthorizedAccessException("Invalid user identity.");
            }

            return parsedUserID;
        }

        private string GetCurrentRole()
        {
            return User.FindFirst(ClaimTypes.Role)?.Value ?? string.Empty;
        }

        private bool HasTicketPermission(string permissionKey)
        {
            if (GetCurrentRole().Equals("Admin", StringComparison.OrdinalIgnoreCase))
            {
                return true;
            }

            return _ticketRepository.HasPermission(
                GetCurrentUserID(),
                permissionKey);
        }

        private bool HasAccessToTicket(TicketModel ticket)
        {
            if (ticket == null)
                return false;

            string role = GetCurrentRole();
            decimal userID = GetCurrentUserID();

            if (role.Equals("Admin", StringComparison.OrdinalIgnoreCase))
                return true;

            bool isAssigned = ticket.AssignedTo == userID;
            bool isCreator = ticket.CreatedBy == userID;

            if (role.Equals("Support Executive", StringComparison.OrdinalIgnoreCase) ||
                role.Equals("Developer", StringComparison.OrdinalIgnoreCase))
                return isAssigned;

            if (role.Equals("Sales/Marketing", StringComparison.OrdinalIgnoreCase))
                return isCreator;

            return false;
        }

        private IActionResult PermissionDenied()
        {
            return StatusCode(
                StatusCodes.Status403Forbidden,
                new { message = "You do not have permission to perform this action." });
        }
    }
}