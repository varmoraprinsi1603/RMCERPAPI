using System.Collections.Generic;

namespace RMCERPAPI.Models
{
    public class PermissionModel
    {
        public int PermissionID { get; set; }
        public string PermissionKey { get; set; }
        public string PermissionName { get; set; }
        public string ModuleName { get; set; }
        public bool IsActive { get; set; }
        public bool IsAllowed { get; set; }
    }

    public class UpdateUserPermissionsModel
    {
        public decimal UserID { get; set; }
        public List<string> PermissionKeys { get; set; } = new List<string>();
    }
}