namespace WindowsFormsApp1
{
    public static class Session
    {
        public static int UserId { get; set; }
        public static string FullName { get; set; }
        public static string RoleName { get; set; }
        public static string Login { get; set; } = "";
        public static int RoleId { get; set; } = 0;

        // Флаг: база данных только что создана (ограниченный режим)
        public static bool IsNewDatabase { get; set; } = false;
    }
}