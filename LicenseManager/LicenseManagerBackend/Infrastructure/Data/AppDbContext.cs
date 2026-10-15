using LicenseManagerBackend.Domain.Entities;
using Microsoft.EntityFrameworkCore;

namespace LicenseManagerBackend.Infrastructure.Data
{
    public class AppDbContext : DbContext
    {
        public AppDbContext(DbContextOptions<AppDbContext> options) : base(options)
        {
        }

        public DbSet<User> Users { get; set; } = null!;
        public DbSet<Role> Roles { get; set; } = null!;
        public DbSet<Permission> Permissions { get; set; } = null!;
        public DbSet<RolePermission> RolePermissions { get; set; } = null!;
        public DbSet<RefreshToken> RefreshTokens { get; set; } = null!;
        public DbSet<PasswordResetToken> PasswordResetTokens { get; set; } = null!;
        public DbSet<Client> Clients { get; set; } = null!;
        public DbSet<Product> Products { get; set; } = null!;
        public DbSet<ClientSerialNumber> ClientSerialNumbers { get; set; } = null!;
        public DbSet<LicenseRequest> LicenseRequests { get; set; } = null!;
        public DbSet<IssuedLicense> IssuedLicenses { get; set; } = null!;
        public DbSet<SerialNumberEvent> SerialNumberEvents { get; set; } = null!;
        public DbSet<LicenseEvent> LicenseEvents { get; set; } = null!;
        public DbSet<LicenseRequestEvent> LicenseRequestEvents { get; set; } = null!;
        public DbSet<ContractTemplate> ContractTemplates { get; set; } = null!;
        public DbSet<Contract> Contracts { get; set; } = null!;
        public DbSet<ClientEvent> ClientEvents { get; set; } = null!;

        protected override void OnModelCreating(ModelBuilder modelBuilder)
        {
            base.OnModelCreating(modelBuilder);

            // Client configuration
            modelBuilder.Entity<Client>(entity =>
            {
                entity.HasKey(e => e.ClientId);
                entity.Property(e => e.ClientId).ValueGeneratedOnAdd();
                entity.Property(e => e.ClientName).IsRequired().HasMaxLength(255);
                entity.Property(e => e.ClientCode).IsRequired().HasMaxLength(50);
                entity.HasIndex(e => e.ClientCode).IsUnique();
                entity.Property(e => e.Email).HasMaxLength(255);
                entity.HasQueryFilter(e => !e.IsDeleted);

                entity.HasMany(c => c.ClientEvents)
                      .WithOne(e => e.Client)
                      .HasForeignKey(e => e.ClientId)
                      .OnDelete(DeleteBehavior.Cascade);
            });

            // ClientEvent configuration
            modelBuilder.Entity<ClientEvent>(entity =>
            {
                entity.HasKey(e => e.ClientEventId);
                entity.Property(e => e.ClientEventId).ValueGeneratedOnAdd();
                entity.Property(e => e.EventType).IsRequired().HasMaxLength(100);
                entity.Property(e => e.Actor).IsRequired().HasMaxLength(100);
                entity.Property(e => e.ActorRole).HasMaxLength(100);
                entity.Property(e => e.Notes).HasMaxLength(1000);
            });

            // Product configuration
            modelBuilder.Entity<Product>(entity =>
            {
                entity.HasKey(e => e.ProductId);
                entity.Property(e => e.ProductId).ValueGeneratedOnAdd();
                entity.Property(e => e.ProductName).IsRequired().HasMaxLength(255);
                entity.HasIndex(e => e.ProductName).IsUnique();
                entity.Property(e => e.ProductCode).IsRequired().HasMaxLength(50);
                entity.HasIndex(e => e.ProductCode).IsUnique();
            });

            // ClientSerialNumber configuration
            modelBuilder.Entity<ClientSerialNumber>(entity =>
            {
                entity.HasKey(e => e.SerialNumberId);
                entity.Property(e => e.SerialNumberId).ValueGeneratedOnAdd();
                entity.Property(e => e.SerialNumber).IsRequired().HasMaxLength(100);
                entity.HasIndex(e => e.SerialNumber).IsUnique();
                entity.Property(e => e.SerialStatus).IsRequired().HasMaxLength(50);
                entity.Property(e => e.MachineFingerprintHash).IsRequired().HasMaxLength(255);
                entity.HasIndex(e => new { e.ClientId, e.ProductId, e.MachineFingerprintHash }).IsUnique();

                entity.HasOne(e => e.Client)
                      .WithMany(c => c.ClientSerialNumbers)
                      .HasForeignKey(e => e.ClientId)
                      .OnDelete(DeleteBehavior.Cascade);

                entity.HasOne(e => e.Product)
                      .WithMany(p => p.ClientSerialNumbers)
                      .HasForeignKey(e => e.ProductId)
                      .OnDelete(DeleteBehavior.Restrict);
            });

            // LicenseRequest configuration
            modelBuilder.Entity<LicenseRequest>(entity =>
            {
                entity.HasKey(e => e.LicenseRequestId);
                entity.Property(e => e.LicenseRequestId).ValueGeneratedOnAdd();
                entity.Property(e => e.RequestCode).IsRequired().HasMaxLength(100);
                entity.HasIndex(e => e.RequestCode).IsUnique();
                entity.Property(e => e.RequestSource).HasMaxLength(50);
                entity.Property(e => e.RequestType).HasMaxLength(50);
                entity.Property(e => e.RequestStatus).HasMaxLength(50);
                entity.Property(e => e.MachineFingerprintHash).IsRequired().HasMaxLength(255);

                entity.ToTable(t => {
                    t.HasCheckConstraint("CK_LicenseRequest_RequestType", "[RequestType] IN ('Activate', 'Renew')");
                    t.HasCheckConstraint("CK_LicenseRequest_RequestSource", "[RequestSource] IN ('API', 'Uploaded')");
                    t.HasCheckConstraint("CK_LicenseRequest_RequestStatus", "[RequestStatus] IN ('Pending', 'Approved', 'Rejected')");
                });

                entity.HasOne(e => e.Client)
                      .WithMany(c => c.LicenseRequests)
                      .HasForeignKey(e => e.ClientId)
                      .OnDelete(DeleteBehavior.Restrict);

                entity.HasOne(e => e.SerialNumber)
                      .WithMany(s => s.LicenseRequests)
                      .HasForeignKey(e => e.SerialNumberId)
                      .OnDelete(DeleteBehavior.Cascade);
            });

            // IssuedLicense configuration
            modelBuilder.Entity<IssuedLicense>(entity =>
            {
                entity.HasKey(e => e.IssuedLicenseId);
                entity.Property(e => e.IssuedLicenseId).ValueGeneratedOnAdd();
                entity.Property(e => e.ActivationKey).HasMaxLength(100);
                entity.Property(e => e.Status).IsRequired().HasMaxLength(50);

                entity.ToTable(t => t.HasCheckConstraint("CK_IssuedLicense_Status", "[Status] IN ('Pending', 'Running', 'Revoked', 'Expired')"));
                entity.Property(e => e.IssuedLicenseHash).HasMaxLength(255);
                entity.Property(e => e.ExpiryDate).IsRequired(false);

                entity.HasOne(e => e.Client)
                      .WithMany(c => c.IssuedLicenses)
                      .HasForeignKey(e => e.ClientId)
                      .OnDelete(DeleteBehavior.Restrict);

                entity.HasOne(e => e.SerialNumber)
                      .WithMany(s => s.IssuedLicenses)
                      .HasForeignKey(e => e.SerialNumberId)
                      .OnDelete(DeleteBehavior.Restrict);

                entity.HasOne(e => e.LicenseRequest)
                      .WithOne(lr => lr.IssuedLicense)
                      .HasForeignKey<IssuedLicense>(e => e.LicenseRequestId)
                      .OnDelete(DeleteBehavior.Restrict);

                entity.HasOne(e => e.Contract)
                      .WithMany()
                      .HasForeignKey(e => e.ContractId)
                      .OnDelete(DeleteBehavior.Restrict);
            });

            // ContractTemplate configuration
            modelBuilder.Entity<ContractTemplate>(entity =>
            {
                entity.HasKey(e => e.Id);
                entity.Property(e => e.Id).ValueGeneratedOnAdd();
                entity.Property(e => e.TemplateName).IsRequired().HasMaxLength(100);
                entity.Property(e => e.TemplateSchema).IsRequired();
                
                entity.HasOne(e => e.Product)
                      .WithMany()
                      .HasForeignKey(e => e.ProductId)
                      .OnDelete(DeleteBehavior.Cascade);
            });

            // Contract configuration
            modelBuilder.Entity<Contract>(entity =>
            {
                entity.HasKey(e => e.Id);
                entity.Property(e => e.Id).ValueGeneratedOnAdd();
                entity.Property(e => e.ContractData).IsRequired();

                entity.HasOne(e => e.SerialNumber)
                      .WithMany()
                      .HasForeignKey(e => e.SerialNumberId)
                      .OnDelete(DeleteBehavior.Restrict);

                entity.HasOne(e => e.Client)
                      .WithMany()
                      .HasForeignKey(e => e.ClientId)
                      .OnDelete(DeleteBehavior.Restrict);

                entity.HasOne(e => e.Product)
                      .WithMany()
                      .HasForeignKey(e => e.ProductId)
                      .OnDelete(DeleteBehavior.Restrict);

                entity.HasOne(e => e.Template)
                      .WithMany()
                      .HasForeignKey(e => e.TemplateId)
                      .OnDelete(DeleteBehavior.Restrict);
            });

            // SerialNumberEvent configuration
            modelBuilder.Entity<SerialNumberEvent>(entity =>
            {
                entity.HasKey(e => e.EventId);
                entity.Property(e => e.EventId).ValueGeneratedOnAdd();
                entity.Property(e => e.EventType).IsRequired().HasMaxLength(100);
                entity.Property(e => e.Actor).HasMaxLength(100);
                entity.Property(e => e.ActorRole).HasMaxLength(50);
                
                entity.HasOne(e => e.SerialNumber)
                      .WithMany()
                      .HasForeignKey(e => e.SerialNumberId)
                      .OnDelete(DeleteBehavior.Cascade);
            });

            // LicenseEvent configuration
            modelBuilder.Entity<LicenseEvent>(entity =>
            {
                entity.HasKey(e => e.EventId);
                entity.Property(e => e.EventId).ValueGeneratedOnAdd();
                entity.Property(e => e.EventType).IsRequired().HasMaxLength(100);
                entity.Property(e => e.OldStatus).HasMaxLength(50);
                entity.Property(e => e.NewStatus).HasMaxLength(50);
                entity.Property(e => e.Actor).HasMaxLength(100);
                entity.Property(e => e.ActorRole).HasMaxLength(50);

                entity.HasOne(e => e.IssuedLicense)
                      .WithMany()
                      .HasForeignKey(e => e.IssuedLicenseId)
                      .OnDelete(DeleteBehavior.Cascade);
            });

            // LicenseRequestEvent configuration
            modelBuilder.Entity<LicenseRequestEvent>(entity =>
            {
                entity.HasKey(e => e.EventId);
                entity.Property(e => e.EventId).ValueGeneratedOnAdd();
                entity.Property(e => e.EventType).IsRequired().HasMaxLength(100);
                entity.Property(e => e.OldStatus).HasMaxLength(50);
                entity.Property(e => e.NewStatus).HasMaxLength(50);
                entity.Property(e => e.Actor).HasMaxLength(100);
                entity.Property(e => e.ActorRole).HasMaxLength(50);

                entity.HasOne(e => e.LicenseRequest)
                      .WithMany()
                      .HasForeignKey(e => e.LicenseRequestId)
                      .OnDelete(DeleteBehavior.Cascade);
            });

            // User configuration
            modelBuilder.Entity<User>(entity =>
            {
                entity.HasKey(e => e.Id);
                entity.HasIndex(e => e.Email).IsUnique();
                entity.Property(e => e.Email).IsRequired().HasMaxLength(255);
                entity.Property(e => e.PasswordHash).IsRequired();
                
                entity.HasOne(e => e.Role)
                      .WithMany(r => r.Users)
                      .HasForeignKey(e => e.RoleId)
                      .OnDelete(DeleteBehavior.Restrict);

                entity.HasQueryFilter(e => !e.IsDeleted);
            });

            // Role configuration
            modelBuilder.Entity<Role>(entity =>
            {
                entity.HasKey(e => e.Id);
                entity.HasIndex(e => e.Name).IsUnique();
                entity.HasIndex(e => e.Code).IsUnique();
                entity.Property(e => e.Name).IsRequired().HasMaxLength(100);
                entity.Property(e => e.Code).IsRequired().HasMaxLength(50);
            });

            // Permission configuration
            modelBuilder.Entity<Permission>(entity =>
            {
                entity.HasKey(e => e.Id);
                entity.HasIndex(e => e.Name).IsUnique();
                entity.Property(e => e.Name).IsRequired().HasMaxLength(100);
            });

            // RolePermission configuration
            modelBuilder.Entity<RolePermission>(entity =>
            {
                entity.HasKey(e => new { e.RoleId, e.PermissionId });

                entity.HasOne(e => e.Role)
                      .WithMany(r => r.RolePermissions)
                      .HasForeignKey(e => e.RoleId)
                      .OnDelete(DeleteBehavior.Cascade);

                entity.HasOne(e => e.Permission)
                      .WithMany(p => p.RolePermissions)
                      .HasForeignKey(e => e.PermissionId)
                      .OnDelete(DeleteBehavior.Cascade);
            });

            // RefreshToken configuration
            modelBuilder.Entity<RefreshToken>(entity =>
            {
                entity.HasKey(e => e.Id);
                entity.Property(e => e.Token).IsRequired().HasMaxLength(255);
                entity.HasIndex(e => e.Token).IsUnique();

                entity.HasOne(e => e.User)
                      .WithMany(u => u.RefreshTokens)
                      .HasForeignKey(e => e.UserId)
                      .OnDelete(DeleteBehavior.Cascade);
            });

            // PasswordResetToken configuration
            modelBuilder.Entity<PasswordResetToken>(entity =>
            {
                entity.HasKey(e => e.Id);
                entity.Property(e => e.TokenHash).IsRequired().HasMaxLength(255);
                entity.HasIndex(e => e.TokenHash).IsUnique();

                entity.HasOne(e => e.User)
                      .WithMany(u => u.PasswordResetTokens)
                      .HasForeignKey(e => e.UserId)
                      .OnDelete(DeleteBehavior.Cascade);
            });

        }

        public override Task<int> SaveChangesAsync(System.Threading.CancellationToken cancellationToken = default)
        {
            var entries = ChangeTracker
                .Entries()
                .Where(e => e.Entity is IssuedLicense && (e.State == EntityState.Added || e.State == EntityState.Modified));

            foreach (var entityEntry in entries)
            {
                ((IssuedLicense)entityEntry.Entity).ChangedAtUtc = System.DateTime.UtcNow;
            }

            return base.SaveChangesAsync(cancellationToken);
        }
    }
}
