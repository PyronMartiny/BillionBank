using Microsoft.EntityFrameworkCore;
using BillionBankAPI.Models;

namespace BillionBankAPI.Data
{
    public class BankDbContext : DbContext
    {
        public BankDbContext(DbContextOptions<BankDbContext> options) : base(options) { }

        public DbSet<Customer> Customers { get; set; }
        public DbSet<Account> Accounts { get; set; }
        public DbSet<Transaction> Transactions { get; set; }

        protected override void OnModelCreating(ModelBuilder modelBuilder)
        {
            base.OnModelCreating(modelBuilder);

            modelBuilder.Entity<Account>(entity =>
            {
                entity.HasKey(e => e.AccountID);
                entity.Property(e => e.AccountID).HasColumnName("AccountID");
                entity.Property(e => e.CustomerID).HasColumnName("CustomerID");
                entity.Property(e => e.AccountNumber).HasColumnName("AccountNumber");
                entity.Property(e => e.Balance).HasColumnName("Balance");
                entity.Property(e => e.CreationDate).HasColumnName("CreationDate");
                entity.Ignore(e => e.Transactions);
            });

            modelBuilder.Entity<Transaction>(entity =>
            {
                entity.HasKey(e => e.TransactionID);
                entity.Property(e => e.TransactionID).HasColumnName("TransactionID");
                entity.Property(e => e.SourceAccountID).HasColumnName("SourceAccountID");
                entity.Property(e => e.DestinationAccountID).HasColumnName("DestinationAccountID");
                entity.Property(e => e.Amount).HasColumnName("Amount");
                entity.Property(e => e.TransactionDate).HasColumnName("TransactionDate");
            });

            modelBuilder.Entity<Customer>(entity =>
            {
                entity.HasKey(e => e.CustomerID);
                entity.Property(e => e.CustomerID).HasColumnName("CustomerID");
                entity.Property(e => e.FullName).HasColumnName("FullName");
                entity.Property(e => e.Email).HasColumnName("Email");
                entity.Property(e => e.PasswordHash).HasColumnName("PasswordHash");
                entity.Property(e => e.IDNumber).HasColumnName("IDNumber");
                entity.Property(e => e.Address).HasColumnName("Address");
                entity.Property(e => e.PhoneNumber).HasColumnName("PhoneNumber");
                entity.Property(e => e.SecurityQuestion).HasColumnName("SecurityQuestion");
                entity.Property(e => e.SecurityAnswerHash).HasColumnName("SecurityAnswerHash");
            });
        }
    }
}
