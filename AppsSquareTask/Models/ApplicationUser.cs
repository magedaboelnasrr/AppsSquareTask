using AppsSquareTask.Enums;
using Microsoft.AspNetCore.Identity;

namespace AppsSquareTask.Models
{
    public class ApplicationUser : IdentityUser
    {
        public UserType UserType { get; set; }
    }
}
