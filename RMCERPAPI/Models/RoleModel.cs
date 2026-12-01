using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;

namespace RMCERPAPI.Models
{
    public class RoleModel
    {
        public decimal RoleID { get; set; }
        public string RoleName { get; set; }
        public bool IsActive { get; set; }
    }
}