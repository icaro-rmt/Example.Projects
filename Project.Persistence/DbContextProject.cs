using Microsoft.EntityFrameworkCore;
using Project.Api.Models;
using Project.Auditing.EntityFrameworkCore;
using Project.Persistence.Models;

namespace Project.Persistence;

public class DbContextProject(
    DbContextOptions<DbContextProject> options,
    TimeProvider timeProvider,
    IDatabaseProvider databaseProvider) : AuditedDbContext(options, timeProvider)
{
    public DbSet<Process> Processes => Set<Process>();
    public DbSet<ValidationRequest> ValidationRequests => Set<ValidationRequest>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        base.OnModelCreating(modelBuilder);
        databaseProvider.ConfigureSourceKeys(
            modelBuilder.Entity<Process>().Property(process => process.Id),
            modelBuilder.Entity<ValidationRequest>().Property(request => request.Id));
        ConfigureAuditHistory(modelBuilder, databaseProvider.ConfigureHistoryKey);
    }
}
