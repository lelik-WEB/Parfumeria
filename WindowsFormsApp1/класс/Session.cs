using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace WindowsFormsApp1
{
    /// <summary>
    /// Данные текущего авторизованного пользователя
    /// </summary>
    public static class Session
    {
        public static int UserId { get; set; }
        public static string FullName { get; set; }
        public static string RoleName { get; set; }
        public static string Login { get; set; } = "";
        public static int RoleId { get; set; } = 0;
    }
}
