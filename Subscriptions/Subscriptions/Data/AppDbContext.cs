using Microsoft.EntityFrameworkCore;
using Subscriptions.Models;

namespace Subscriptions.Data
{
    public class AppDbContext : DbContext
    {
        public AppDbContext(DbContextOptions<AppDbContext> options)
            : base(options)
        {
        }

        public DbSet<User> Users => Set<User>(); //Доступ к таблицу

        public DbSet<Subscription> Subscriptions => Set<Subscription>(); //Доступ к таблицу

        public DbSet<Payment> Payments => Set<Payment>(); //Доступ к таблицу

        protected override void OnModelCreating(ModelBuilder modelBuilder)
        {
            var user = modelBuilder.Entity<User>();

            user.Property(x => x.Email)
                .IsRequired()
                .HasMaxLength(254);

            user.Property(x => x.PasswordHash)
                .IsRequired();

            user.HasIndex(x => x.Email)
                .IsUnique(); //	Запрещает повтор email и повторную оплату одной плановой даты

            var subscription = modelBuilder.Entity<Subscription>();

            subscription.Property(x => x.NextPaymentDate)
                .IsConcurrencyToken();

            subscription.Property(x => x.IsActive)
                .IsConcurrencyToken();

            subscription.Property(x => x.Amount)
                .IsConcurrencyToken();

            subscription.Property(x => x.Period)
                .IsConcurrencyToken();

            subscription.Property(x => x.Category)
                .IsConcurrencyToken();

            subscription.Property(x => x.Name)
                .IsRequired()
                .HasMaxLength(100);

            subscription.Property(x => x.Category)
                .IsRequired()
                .HasMaxLength(20);

            subscription.Property(x => x.Period)
                .IsRequired()
                .HasMaxLength(10);

            subscription.Property(x => x.Amount)
                .HasConversion(
                    amount => (long)(amount * 100m),
                    kopecks => kopecks / 100m); //В C# сумма остаётся в рублях, а в SQLite хранится целыми копейками

            subscription.HasOne<User>()
                .WithMany()
                .HasForeignKey(x => x.UserId) //Связывает подписку с пользователем, а платёж — с подпиской
                .OnDelete(DeleteBehavior.Restrict); //	Запрещает физическое удаление записи, если от неё зависят другие

            var payment = modelBuilder.Entity<Payment>();

            payment.Property(x => x.Category)
                .IsRequired()
                .HasMaxLength(20);

            payment.Property(x => x.Amount)
                .HasConversion(
                    amount => (long)(amount * 100m),
                    kopecks => kopecks / 100m);

            payment.HasOne<Subscription>()
                .WithMany()
                .HasForeignKey(x => x.SubscriptionId)
                .OnDelete(DeleteBehavior.Restrict);

            payment.HasIndex(x => new
            {
                x.SubscriptionId,
                x.DueDate
            }).IsUnique();
        }
    }
}
