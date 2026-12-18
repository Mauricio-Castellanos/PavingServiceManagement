using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Identity.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore;
using PavingServiceManagement.Models;
namespace PavingServiceManagement.Data;

// EF Core uses this context for both the paving tables and Identity's account tables.
public class ApplicationDbContext : IdentityDbContext<IdentityUser>
{
    public ApplicationDbContext(DbContextOptions<ApplicationDbContext> options) : base(options) { }
    public DbSet<ServiceRequest> ServiceRequests => Set<ServiceRequest>();
    public DbSet<Job> Jobs => Set<Job>();

    protected override void OnModelCreating(ModelBuilder builder)
    {
        base.OnModelCreating(builder);
        // Do not overwrite a status change made while another user was scheduling.
        builder.Entity<ServiceRequest>().Property(r => r.Status).IsConcurrencyToken();
        // Reject stale crew edits if the job was reassigned or updated in another session.
        builder.Entity<Job>().Property(j => j.UpdatedAt).IsConcurrencyToken();
        builder.Entity<ServiceRequest>().HasOne<IdentityUser>().WithMany()
            .HasForeignKey(r => r.CustomerId).OnDelete(DeleteBehavior.Restrict);
        // A request can have at most one job. Restrict keeps a deletion from
        // silently removing scheduled work along with the request.
        builder.Entity<Job>().HasOne(j => j.Request).WithOne(r => r.Job)
            .HasForeignKey<Job>(j => j.ServiceRequestId).OnDelete(DeleteBehavior.Restrict);
        builder.Entity<Job>().HasOne(j => j.Employee).WithMany()
            .HasForeignKey(j => j.EmployeeId).OnDelete(DeleteBehavior.Restrict);
    }
}
