using Microsoft.EntityFrameworkCore;
using ServiceRequestTracker.Web.Models;

namespace ServiceRequestTracker.Web.Data;

public class AppDbContext : DbContext
{
    public AppDbContext(DbContextOptions<AppDbContext> options) : base(options) { }

    public DbSet<Category> Categories => Set<Category>();
    public DbSet<ServiceRequest> ServiceRequests => Set<ServiceRequest>();
    public DbSet<RequestStatusHistory> StatusHistory => Set<RequestStatusHistory>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.Entity<Category>().ToTable("Categories");

        modelBuilder.Entity<ServiceRequest>(e =>
        {
            e.ToTable("ServiceRequests");
            // SR-0001 style code is computed by the database, so EF must never write it
            e.Property(x => x.ReferenceCode).ValueGeneratedOnAddOrUpdate();
            // CreatedAt has a database default (SYSUTCDATETIME)
            e.Property(x => x.CreatedAt).HasDefaultValueSql("SYSUTCDATETIME()");
        });

        modelBuilder.Entity<RequestStatusHistory>(e =>
        {
            e.ToTable("RequestStatusHistory");
            e.Property(x => x.ChangedAt).HasDefaultValueSql("SYSUTCDATETIME()");
        });
    }
}