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
        modelBuilder.Entity<Category>(e =>
        {
            e.ToTable("Categories");
            e.HasKey(x => x.CategoryId);
        });

        modelBuilder.Entity<ServiceRequest>(e =>
        {
            e.ToTable("ServiceRequests");
            e.HasKey(x => x.RequestId);
            // SR-0001 style code is computed by the database, so EF must never write it
            e.Property(x => x.ReferenceCode).ValueGeneratedOnAddOrUpdate();
            // CreatedAt has a database default (SYSUTCDATETIME)
            e.Property(x => x.CreatedAt).HasDefaultValueSql("SYSUTCDATETIME()");
        });

        modelBuilder.Entity<RequestStatusHistory>(e =>
        {
            e.ToTable("RequestStatusHistory");
            e.HasKey(x => x.HistoryId);
            e.Property(x => x.ChangedAt).HasDefaultValueSql("SYSUTCDATETIME()");
        });
    }
}