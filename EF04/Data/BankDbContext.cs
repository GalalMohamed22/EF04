using Microsoft.EntityFrameworkCore;
using EF04.Models;

namespace EF04.Data;

public class BankDbContext : DbContext
{
    public DbSet<Branch> Branches { get; set; }
    public DbSet<Manager> Managers { get; set; }
    public DbSet<Account> Accounts { get; set; }
    public DbSet<Customer> Customers { get; set; }
    public DbSet<CustomerAccount> CustomerAccounts { get; set; }
    public DbSet<Transaction> Transactions { get; set; }

    protected override void OnConfiguring(DbContextOptionsBuilder optionsBuilder)
    {
        optionsBuilder.UseSqlServer(
            "Server=GALAL\\SQLEXPRESS;Database=NationalBankDb;Trusted_Connection=True;TrustServerCertificate=True");
    }

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
 
        modelBuilder.Entity<Branch>(b =>
        {
            b.HasKey(x => x.Code);
            b.Property(x => x.Code).HasMaxLength(20);
            b.Property(x => x.Name).IsRequired().HasMaxLength(100);
            b.Property(x => x.Address).HasMaxLength(200);
            b.Property(x => x.PhoneNumber).HasMaxLength(20);
        });


        modelBuilder.Entity<Manager>(m =>
        {
            m.HasKey(x => x.Id);
            m.Property(x => x.FullName).IsRequired().HasMaxLength(100);
            m.Property(x => x.Email).HasMaxLength(100);
            m.Property(x => x.PhoneNumber).HasMaxLength(20);

            m.HasOne(x => x.Branch)
             .WithOne(x => x.Manager)
             .HasForeignKey<Manager>(x => x.BranchCode)
             .OnDelete(DeleteBehavior.Cascade);
        });

        modelBuilder.Entity<Account>(a =>
        {
            a.HasKey(x => x.AccountNumber);
            a.Property(x => x.AccountNumber).HasMaxLength(20);
            a.Property(x => x.CurrentBalance).HasColumnType("decimal(18,2)");

            a.HasOne(x => x.Branch)
             .WithMany(x => x.Accounts)
             .HasForeignKey(x => x.BranchCode)
             .OnDelete(DeleteBehavior.Cascade);
        });

        modelBuilder.Entity<Customer>(c =>
        {
            c.HasKey(x => x.Id);
            c.Property(x => x.FullName).IsRequired().HasMaxLength(100);
            c.Property(x => x.NationalId).IsRequired().HasMaxLength(14);
            c.HasIndex(x => x.NationalId).IsUnique();
            c.Property(x => x.Email).HasMaxLength(100);
            c.Property(x => x.PhoneNumber).HasMaxLength(20);
            c.Property(x => x.Address).HasMaxLength(200);
        });

        modelBuilder.Entity<CustomerAccount>(ca =>
        {
            ca.HasKey(x => new { x.CustomerId, x.AccountNumber });

            ca.HasOne(x => x.Customer)
              .WithMany(x => x.CustomerAccounts)
              .HasForeignKey(x => x.CustomerId)
              .OnDelete(DeleteBehavior.Cascade);

            ca.HasOne(x => x.Account)
              .WithMany(x => x.CustomerAccounts)
              .HasForeignKey(x => x.AccountNumber)
              .OnDelete(DeleteBehavior.Cascade);
        });


        modelBuilder.Entity<Transaction>(t =>
        {
            t.HasKey(x => x.TransactionNumber);
            t.Property(x => x.Amount).HasColumnType("decimal(18,2)");
            t.Property(x => x.Note).HasMaxLength(200);

            t.HasOne(x => x.Account)
             .WithMany(x => x.Transactions)
             .HasForeignKey(x => x.AccountNumber)
             .OnDelete(DeleteBehavior.Cascade);
        });

        modelBuilder.Entity<Branch>().HasData(
            new Branch
            {
                Code = "CAI-01",
                Name = "Cairo Main Branch",
                Address = "12 Tahrir St, Cairo",
                PhoneNumber = "0223456789"
            },
            new Branch
            {
                Code = "ALX-02",
                Name = "Alexandria Branch",
                Address = "45 Corniche Rd, Alexandria",
                PhoneNumber = "0334567890"
            }
        );

        modelBuilder.Entity<Manager>().HasData(
            new Manager
            {
                Id = 1,
                FullName = "Ahmed Hassan",
                Email = "ahmed.hassan@nationalbank.com",
                PhoneNumber = "01001234567",
                HireDate = new DateTime(2015, 3, 10),
                BranchCode = "CAI-01"
            },
            new Manager
            {
                Id = 2,
                FullName = "Sara Mahmoud",
                Email = "sara.mahmoud@nationalbank.com",
                PhoneNumber = "01123456789",
                HireDate = new DateTime(2018, 7, 1),
                BranchCode = "ALX-02"
            }
        );
    }
}
