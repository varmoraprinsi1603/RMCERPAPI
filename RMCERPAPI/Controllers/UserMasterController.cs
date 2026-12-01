using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.IdentityModel.Tokens;
using System;
using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using System.Text;
using RMCERPAPI.Models;
using RMCERPAPI.Repository;
using Microsoft.Extensions.Configuration;
using RMCERPAPI.Services;
using System.Threading.Tasks;

namespace RMCERPAPI.Controllers
{
    [Route("api/[controller]/[action]")]
    [ApiController]
    public class UserMasterController : ControllerBase
    {
        private readonly UserMasterRepository _userMasterRepository;
        private readonly IConfiguration _configuration;
        private readonly PermissionService _permissionService;

        public UserMasterController(
             UserMasterRepository userMasterRepository,
             IConfiguration configuration,
             PermissionService permissionService)
        {
            _userMasterRepository = userMasterRepository;
            _configuration = configuration;
            _permissionService = permissionService;
        }

        // =========================================================
        // LOGIN
        // =========================================================
        [AllowAnonymous]
        [HttpPost]
        public IActionResult Login([FromBody] UserMasterModel model)
        {
            try
            {
                var data = _userMasterRepository.Login(
                    model.UserName,
                    model.Password
                );

                if (data == null)
                {
                    return NotFound(new
                    {
                        Status = 0,
                        Message = "Invalid Username or Password."
                    });
                }

                var claims = new[]
                {
                    new Claim(
                        ClaimTypes.NameIdentifier,
                        data.UserID.ToString()
                    ),

                    new Claim(
                        ClaimTypes.Name,
                        data.UserName
                    ),

                    new Claim(
                        ClaimTypes.Role,
                        data.RoleName
                    ),

                    new Claim(
                        "RoleID",
                        data.RoleID.ToString()
                    )
                };

                var key = new SymmetricSecurityKey(
                    Encoding.UTF8.GetBytes(
                        _configuration["JwtSettings:Key"]
                    )
                );

                var credentials = new SigningCredentials(
                    key,
                    SecurityAlgorithms.HmacSha256
                );

                var token = new JwtSecurityToken(
                    issuer: _configuration["JwtSettings:Issuer"],
                    audience: _configuration["JwtSettings:Audience"],
                    claims: claims,
                    expires: DateTime.Now.AddMinutes(
                        Convert.ToDouble(
                            _configuration["JwtSettings:ExpiryMinutes"]
                        )
                    ),
                    signingCredentials: credentials
                );

                var tokenString = new JwtSecurityTokenHandler()
                    .WriteToken(token);

                return Ok(new
                {
                    Data = data,
                    Token = tokenString,
                    Status = 1,
                    Message = "Login Successfully."
                });
            }
            catch (Exception ex)
            {
                return BadRequest(new
                {
                    Status = 0,
                    Message = $"Error Login data: {ex.Message}"
                });
            }
        }


        private async Task<bool> HasAllPermissionsAsync(params string[] permissionKeys)
        {
            // Admin bypass
            if (User.IsInRole("Admin"))
                return true;

            string userIdValue =
                User.FindFirst(ClaimTypes.NameIdentifier)?.Value;

            if (!decimal.TryParse(userIdValue, out decimal userID))
                return false;

            foreach (string permissionKey in permissionKeys)
            {
                bool hasPermission =
                    await _permissionService.HasPermissionAsync(
                        userID,
                        permissionKey);

                if (!hasPermission)
                    return false;
            }

            return true;
        }

        private async Task<bool> HasAnyPermissionAsync(params string[] permissionKeys)
        {
            // Admin bypass
            if (User.IsInRole("Admin"))
                return true;

            string userIdValue =
                User.FindFirst(ClaimTypes.NameIdentifier)?.Value;

            if (!decimal.TryParse(userIdValue, out decimal userID))
                return false;

            foreach (string permissionKey in permissionKeys)
            {
                bool hasPermission =
                    await _permissionService.HasPermissionAsync(
                        userID,
                        permissionKey);

                if (hasPermission)
                    return true;
            }

            return false;
        }

        // =========================================================
        // GET ALL USERS
        // =========================================================

        [Authorize]
        [HttpGet]
        public async Task<IActionResult> GetUserList()
        {
            // Admin bypass OR User.View OR User.ManagePermissions
            if (!await HasAnyPermissionAsync(
                "User.View",
                "User.ManagePermissions"))
            {
                return Forbid();
            }

            try
            {
                var data = _userMasterRepository.GetUserList();

                return Ok(new
                {
                    Data = data,
                    Status = 1,
                    Message = "User list fetched successfully."
                });
            }
            catch (Exception ex)
            {
                return BadRequest(new
                {
                    Status = 0,
                    Message = $"Error fetching user list: {ex.Message}"
                });
            }
        }



        // =========================================================
        // GET USER BY ID
        // =========================================================
        [Authorize]
        [HttpGet]
        public async Task<IActionResult> GetUserByID(decimal UserID)
        {
            if (!await HasAllPermissionsAsync("User.View"))
                return Forbid();

            try
            {
                var data = _userMasterRepository.GetUserByID(UserID);

                if (data == null)
                {
                    return NotFound(new
                    {
                        Status = 0,
                        Message = "User not found."
                    });
                }
                 
                return Ok(new
                {
                    Data = data,
                    Status = 1,
                    Message = "User fetched successfully."
                });
            }
            catch (Exception ex)
            {
                return BadRequest(new
                {
                    Status = 0,
                    Message = $"Error fetching user: {ex.Message}"
                });
            }
        }

        // =========================================================
        // ADD USER
        // =========================================================
        [Authorize]
        [HttpPost]
        public async Task<IActionResult> AddUser([FromBody] UserMasterModel model)
        {
            if (!await HasAllPermissionsAsync("User.Create"))
                return Forbid();

            try
            {
                if (model == null)
                {
                    return BadRequest(new
                    {
                        Status = 0,
                        Message = "Invalid user data."
                    });
                }

                decimal userID = _userMasterRepository.AddUser(model);

                return Ok(new
                {
                    UserID = userID,
                    Status = 1,
                    Message = "User added successfully."
                });
            }
            catch (Exception ex)
            {
                return BadRequest(new
                {
                    Status = 0,
                    Message = $"Error adding user: {ex.Message}"
                });
            }
        }


        // =========================================================
        // UPDATE USER
        // =========================================================
        [Authorize]
        [HttpPut]
        public async Task<IActionResult> UpdateUser([FromBody] UserMasterModel model)
        {
            if (!await HasAllPermissionsAsync("User.Edit"))
                return Forbid();

            try
            {
                if (model == null || model.UserID <= 0)
                {
                    return BadRequest(new
                    {
                        Status = 0,
                        Message = "Invalid user data."
                    });
                }

                var data =
                    _userMasterRepository.UpdateUser(model);

                if (data == null)
                {
                    return NotFound(new
                    {
                        Status = 0,
                        Message = "User not found."
                    });
                }

                return Ok(new
                {
                    Data = data,
                    Status = 1,
                    Message = "User updated successfully."
                });
            }
            catch (Exception ex)
            {
                return BadRequest(new
                {
                    Status = 0,
                    Message = $"Error updating user: {ex.Message}"
                });
            }
        }

        // =========================================================
        // CHANGE USER PASSWORD
        // =========================================================
        [Authorize]
        [HttpPut]
        public async Task<IActionResult> ChangeUserPassword(
            [FromBody] ChangeUserPasswordModel model)
        {
            if (!await HasAllPermissionsAsync("User.Edit"))
                return Forbid();

            try
            {
                if (model == null || model.UserID <= 0)
                {
                    return BadRequest(new
                    {
                        Status = 0,
                        Message = "Invalid user data."
                    });
                }

                if (string.IsNullOrWhiteSpace(model.NewPassword))
                {
                    return BadRequest(new
                    {
                        Status = 0,
                        Message = "New password is required."
                    });
                }

                if (model.NewPassword != model.ConfirmPassword)
                {
                    return BadRequest(new
                    {
                        Status = 0,
                        Message = "New password and confirm password do not match."
                    });
                }

                var data = _userMasterRepository.ChangeUserPassword(
                    model.UserID,
                    model.NewPassword,
                    model.ConfirmPassword
                );

                if (data == null)
                {
                    return NotFound(new
                    {
                        Status = 0,
                        Message = "User not found."
                    });
                }

                return Ok(new
                {
                    Data = data,
                    Status = 1,
                    Message = "Password changed successfully."
                });
            }
            catch (Exception ex)
            {
                return BadRequest(new
                {
                    Status = 0,
                    Message = $"Error changing password: {ex.Message}"
                });
            }
        }

        // =========================================================
        // DEACTIVATE USER
        // =========================================================
        [Authorize]
        [HttpDelete]
        public async Task<IActionResult> DeactivateUser(decimal UserID)
        {
            if (!await HasAllPermissionsAsync("User.Deactivate"))
                return Forbid();

            try
            {
                var data =
                    _userMasterRepository.DeactivateUser(UserID);

                if (data == null)
                {
                    return NotFound(new
                    {
                        Status = 0,
                        Message = "User not found."
                    });
                }

                return Ok(new
                {
                    Data = data,
                    Status = 1,
                    Message = "User deactivated successfully."
                });
            }
            catch (Exception ex)
            {
                return BadRequest(new
                {
                    Status = 0,
                    Message = $"Error deactivating user: {ex.Message}"
                });
            }
        }

        // =========================================================
        // ACTIVATE / DEACTIVATE USER
        // =========================================================
        [Authorize]
        [HttpPut]
        public async Task<IActionResult> UpdateUserStatus(
            decimal UserID,
            bool IsActive)
        {
            if (!await HasAllPermissionsAsync("User.Deactivate"))
                return Forbid();

            try
            {
                if (UserID <= 0)
                {
                    return BadRequest(new
                    {
                        Status = 0,
                        Message = "Invalid UserID."
                    });
                }

                var data = _userMasterRepository.UpdateUserStatus(
                    UserID,
                    IsActive
                );

                if (data == null)
                {
                    return NotFound(new
                    {
                        Status = 0,
                        Message = "User not found."
                    });
                }

                return Ok(new
                {
                    Data = data,
                    Status = 1,
                    Message = IsActive
                        ? "User activated successfully."
                        : "User deactivated successfully."
                });
            }
            catch (Exception ex)
            {
                return BadRequest(new
                {
                    Status = 0,
                    Message = $"Error updating user status: {ex.Message}"
                });
            }
        }

        // =========================================================
        // GET ACTIVE ROLES
        // =========================================================
        [Authorize]
        [HttpGet]
        public async Task<IActionResult> GetRoles()
        {
            if (!await HasAnyPermissionAsync(
                "User.View",
                "User.Create",
                "User.Edit"))
            {
                return Forbid();
            }

            try
            {
                var data = _userMasterRepository.GetRoles();

                return Ok(new
                {
                    Data = data,
                    Status = 1,
                    Message = "Roles fetched successfully."
                });
            }
            catch (Exception ex)
            {
                return BadRequest(new
                {
                    Status = 0,
                    Message = $"Error fetching roles: {ex.Message}"
                });
            }
        }

        // =========================================================
        // ADD NEW ROLE
        // =========================================================
        [Authorize]
        [HttpPost]
        public async Task<IActionResult> AddRole([FromBody] RoleModel model)
        {
            if (!await HasAllPermissionsAsync("User.ManagePermissions"))
                return Forbid();

            try
            {
                if (model == null || string.IsNullOrWhiteSpace(model.RoleName))
                {
                    return BadRequest(new
                    {
                        Status = 0,
                        Message = "Role name is required."
                    });
                }

                var data = _userMasterRepository.AddRole(model.RoleName);

                return Ok(new
                {
                    Data = data,
                    Status = 1,
                    Message = "Role added successfully."
                });
            }
            catch (Exception ex)
            {
                return BadRequest(new
                {
                    Status = 0,
                    Message = ex.Message
                });
            }
        }

        // =========================
        // GET MY PERMISSIONS
        // Any authenticated user can view their own permissions
        // =========================
        [Authorize]
        [HttpGet]
        public IActionResult GetMyPermissions()
        {
            try
            {
                string userIdValue =
                    User.FindFirst(ClaimTypes.NameIdentifier)?.Value;

                if (!decimal.TryParse(userIdValue, out decimal userID))
                    return Unauthorized();

                var data =
                    _userMasterRepository.GetPermissionsForUser(userID);

                return Ok(new
                {
                    Data = data,
                    Status = 1,
                    Message = "Your permissions fetched successfully."
                });
            }
            catch (Exception ex)
            {
                return BadRequest(new
                {
                    Status = 0,
                    Message = ex.Message
                });
            }
        }


        // =========================
        // GET PERMISSIONS FOR A USER
        // =========================
        [Authorize]
        [HttpGet]
        public async Task<IActionResult> GetUserPermissions(decimal UserID)
        {
            if (!await HasAllPermissionsAsync("User.ManagePermissions"))
                return Forbid();
            try
            {
                if (UserID <= 0)
                    return BadRequest(new
                    {
                        Status = 0,
                        Message = "Invalid UserID."
                    });

                var data =
                    _userMasterRepository.GetPermissionsForUser(UserID);

                return Ok(new
                {
                    Data = data,
                    Status = 1,
                    Message = "User permissions fetched successfully."
                });
            }
            catch (Exception ex)
            {
                return BadRequest(new
                {
                    Status = 0,
                    Message = ex.Message
                });
            }
        }


        // =========================
        // UPDATE USER PERMISSIONS
        // =========================
        [Authorize]
        [HttpPut]
        public async Task<IActionResult> UpdateUserPermissions(
            [FromBody] UpdateUserPermissionsModel model)
        {
            try
            {
                if (!await HasAllPermissionsAsync("User.ManagePermissions"))
                    return Forbid();

                if (model == null || model.UserID <= 0)
                    return BadRequest(new
                    {
                        Status = 0,
                        Message = "Invalid permission data."
                    });

                string adminIdValue =
                    User.FindFirst(ClaimTypes.NameIdentifier)?.Value;

                if (!decimal.TryParse(adminIdValue, out decimal adminUserID))
                    return Unauthorized();

                _userMasterRepository.UpdateUserPermissions(
                    model.UserID,
                    model.PermissionKeys,
                    adminUserID
                );

                return Ok(new
                {
                    Status = 1,
                    Message = "User permissions updated successfully."
                });
            }
            catch (Exception ex)
            {
                return BadRequest(new
                {
                    Status = 0,
                    Message = ex.Message
                });
            } 
        }
    }
}