

namespace LicenseManagerBackend.Application.DTOs
{

    public class UserStatsDto
    {
        public int TotalUsers { get; set; }
        public int AdminUsers { get; set; }
        public int StandardUsers { get; set; }
        public int InactiveUsers { get; set; }
    }

}

