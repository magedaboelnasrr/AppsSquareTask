using AppsSquareTask.Models;
using Microsoft.AspNetCore.Identity.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore;

namespace AppsSquareTask.Context
{
    public class ApplicationDbContext : IdentityDbContext<ApplicationUser>
    {
        public ApplicationDbContext(DbContextOptions<ApplicationDbContext> options) : base (options) { }

        public DbSet<RefreshToken> RefreshTokens { get; set; }
        public DbSet<EmailOtp> EmailOtps { get; set; }


    }
}
