using Microsoft.EntityFrameworkCore;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Identity.EntityFrameworkCore;
using SoftwareReleaseVersion.Models;

namespace SoftwareReleaseVersion.Data
{
    public class AppDbContext : IdentityDbContext
    {
        public DbSet<Release> Releases { get; set; }
        public DbSet<ReleaseHistory> ReleaseHistories { get; set; }
        public DbSet<DeploymentHistory> DeploymentHistories { get; set; }
        public AppDbContext(DbContextOptions<AppDbContext> options)
           : base(options)
        {
        }
    }
}
