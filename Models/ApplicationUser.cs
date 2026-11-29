using Microsoft.AspNetCore.Identity;

namespace RoyalVilla_Api.Models
{
    public class ApplicationUser : IdentityUser
    {
        public string Name { get; set; }
    }
}
