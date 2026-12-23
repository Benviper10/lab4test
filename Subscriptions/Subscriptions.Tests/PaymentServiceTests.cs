using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Identity;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using Moq;
using Subscriptions.Data;
using Subscriptions.DTOs;
using Subscriptions.Models;
using Subscriptions.Services;

namespace Subscriptions.Tests;

[TestClass]
public partial class PaymentServiceTests
{
    [TestMethod]
    [DataRow("monthly", 2026, 2, 28)]
    [DataRow("yearly", 2027, 1, 31)]
    public async Task CreateAsync_ValidPayment_PassesExpectedNextDateToRepository(
    string period, int year, int month, int day)
    {
        const int userId = 7;
        const int subscriptionId = 12;
        var dueDate = new DateOnly(2026, 1, 31);
        var expectedNextDate = new DateOnly(year, month, day);

        var subscription = new Subscription
        {
            Id = subscriptionId,
            UserId = userId,
            IsActive = true,
            Period = period,
            NextPaymentDate = dueDate,
            Amount = 299m,
            Category = "entertainment"
        };

        var subscriptions = new Mock<ISubscriptionRepository>();
        subscriptions.Setup(repository => repository.FindAsync(subscriptionId, userId))
            .ReturnsAsync(subscription);

        var payments = new Mock<IPaymentRepository>();
        payments.Setup(repository => repository.ExistsAsync(subscriptionId, dueDate))
            .ReturnsAsync(false);
        payments.Setup(repository => repository.AddAndAdvanceAsync(
                It.IsAny<Payment>(), subscription, It.IsAny<DateOnly>()))
            .Returns(Task.CompletedTask);

        var clock = new Mock<TimeProvider>();
        clock.Setup(provider => provider.GetUtcNow())
            .Returns(new DateTimeOffset(2026, 2, 1, 12, 0, 0, TimeSpan.Zero));

        var service = new PaymentService(subscriptions.Object, payments.Object, clock.Object);

        await service.CreateAsync(userId, subscriptionId, new PaymentInput
        {
            DueDate = dueDate,
            PaidOn = dueDate
        });

        payments.Verify(repository => repository.AddAndAdvanceAsync(
            It.Is<Payment>(payment =>
                payment.SubscriptionId == subscriptionId &&
                payment.DueDate == dueDate &&
                payment.PaidOn == dueDate &&
                payment.Amount == 299m &&
                payment.Category == "entertainment"),
            subscription,
            expectedNextDate), Times.Once());
    }

    [TestMethod]
    [DataRow(true, "Этот период подписки уже оплачен.")]
    [DataRow(false, "Плановая дата не совпадает с датой следующей оплаты.")]
    public async Task CreateAsync_InvalidDueDate_RejectsWithoutSaving(
        bool alreadyPaid, string expectedMessage)
    {
        const int userId = 7;
        const int subscriptionId = 12;
        var dueDate = new DateOnly(2026, 1, 31);

        var subscription = new Subscription
        {
            Id = subscriptionId,
            UserId = userId,
            IsActive = true,
            NextPaymentDate = new DateOnly(2026, 2, 28)
        };

        var subscriptions = new Mock<ISubscriptionRepository>();
        subscriptions.Setup(repository => repository.FindAsync(subscriptionId, userId))
            .ReturnsAsync(subscription);

        var payments = new Mock<IPaymentRepository>();
        payments.Setup(repository => repository.ExistsAsync(subscriptionId, dueDate))
            .ReturnsAsync(alreadyPaid);

        var clock = new Mock<TimeProvider>();
        clock.Setup(provider => provider.GetUtcNow())
            .Returns(new DateTimeOffset(2026, 2, 1, 12, 0, 0, TimeSpan.Zero));

        var service = new PaymentService(subscriptions.Object, payments.Object, clock.Object);

        var error = await Assert.ThrowsExactlyAsync<ServiceException>(async () =>
        {
            await service.CreateAsync(userId, subscriptionId, new PaymentInput
            {
                DueDate = dueDate,
                PaidOn = dueDate
            });
        });

        Assert.AreEqual(expectedMessage, error.Message);

        payments.Verify(repository => repository.AddAndAdvanceAsync(
            It.IsAny<Payment>(), It.IsAny<Subscription>(), It.IsAny<DateOnly>()),
            Times.Never());
    }


    [TestMethod]
    [DataRow("cancelled", 409)]
    [DataRow("missing-due-date", 400)]
    [DataRow("missing-paid-on", 400)]
    [DataRow("future-payment", 400)]
    [DataRow("unknown-period", 400)]
    [DataRow("date-overflow", 400)]
    public async Task CreateAsync_InvalidPayment_DoesNotSave(string scenario, int statusCode)
    {
        var dueDate = scenario == "date-overflow" ? DateOnly.MaxValue : TestClock.Today;
        var subscription = new Subscription
        {
            Id = 12,
            UserId = 7,
            NextPaymentDate = dueDate,
            IsActive = scenario != "cancelled",
            Period = scenario == "unknown-period" ? "weekly" : "monthly"
        };
        var input = new PaymentInput
        {
            DueDate = scenario == "missing-due-date" ? null : dueDate,
            PaidOn = scenario == "missing-paid-on" ? null
                : scenario == "future-payment" ? TestClock.Today.AddDays(1) : TestClock.Today
        };
        var subscriptions = new Mock<ISubscriptionRepository>();
        subscriptions.Setup(x => x.FindAsync(12, 7)).ReturnsAsync(subscription);
        var payments = new Mock<IPaymentRepository>();
        payments.Setup(x => x.ExistsAsync(12, dueDate)).ReturnsAsync(false);
        var service = new PaymentService(subscriptions.Object, payments.Object, new TestClock());

        var error = await Assert.ThrowsExactlyAsync<ServiceException>(
            () => service.CreateAsync(7, 12, input));

        Assert.AreEqual(statusCode, error.StatusCode);
        Assert.AreEqual(dueDate, subscription.NextPaymentDate);
        payments.Verify(x => x.AddAndAdvanceAsync(
            It.IsAny<Payment>(), It.IsAny<Subscription>(), It.IsAny<DateOnly>()), Times.Never());
    }

    [TestMethod]
    [DataRow(0, 400)]
    [DataRow(12, 404)]
    public async Task GetAllAsync_InvalidOrMissingSubscription_DoesNotReadPayments(int id, int statusCode)
    {
        var subscriptions = new Mock<ISubscriptionRepository>();
        subscriptions.Setup(x => x.FindAsync(12, 7)).ReturnsAsync((Subscription?)null);
        var payments = new Mock<IPaymentRepository>();
        var service = new PaymentService(subscriptions.Object, payments.Object, new TestClock());

        var error = await Assert.ThrowsExactlyAsync<ServiceException>(() => service.GetAllAsync(7, id));

        Assert.AreEqual(statusCode, error.StatusCode);
        payments.Verify(x => x.GetBySubscriptionAsync(It.IsAny<int>()), Times.Never());
    }

    [TestMethod]
    public async Task GetAllAsync_OwnedSubscription_ReturnsPaymentHistory()
    {
        var subscriptions = new Mock<ISubscriptionRepository>();
        subscriptions.Setup(x => x.FindAsync(12, 7))
            .ReturnsAsync(new Subscription { Id = 12, UserId = 7, IsActive = false });
        var payment = new Payment
        {
            Id = 3,
            SubscriptionId = 12,
            DueDate = TestClock.Today,
            PaidOn = TestClock.Today.AddDays(-1),
            Amount = 299m,
            Category = "education"
        };
        var payments = new Mock<IPaymentRepository>();
        payments.Setup(x => x.GetBySubscriptionAsync(12)).ReturnsAsync(new List<Payment> { payment });
        var service = new PaymentService(subscriptions.Object, payments.Object, new TestClock());

        var result = (await service.GetAllAsync(7, 12)).Single();

        Assert.AreEqual(payment.Id, result.Id);
        Assert.AreEqual(payment.SubscriptionId, result.SubscriptionId);
        Assert.AreEqual(payment.DueDate, result.DueDate);
        Assert.AreEqual(payment.PaidOn, result.PaidOn);
        Assert.AreEqual(payment.Amount, result.Amount);
        Assert.AreEqual(payment.Category, result.Category);
    }
}

[TestClass]
public class SubscriptionServiceTests
{
    private readonly Mock<ISubscriptionRepository> repository = new();

    private SubscriptionService CreateService() => new(repository.Object, new TestClock());

    private static SubscriptionInput ValidInput() => new()
    {
        Name = "  Music  ",
        Category = "entertainment",
        Period = "monthly",
        Amount = 299.50m,
        NextPaymentDate = TestClock.Today
    };

    [TestMethod]
    public async Task CreateAsync_ValidInput_SavesNormalizedSubscription()
    {
        repository.Setup(x => x.AddAsync(It.IsAny<Subscription>()))
            .Callback<Subscription>(subscription => subscription.Id = 12)
            .Returns(Task.CompletedTask);

        var result = await CreateService().CreateAsync(7, ValidInput());

        repository.Verify(x => x.AddAsync(It.Is<Subscription>(subscription =>
            subscription.UserId == 7 && subscription.Name == "Music" &&
            subscription.IsActive && subscription.Category == "entertainment" &&
            subscription.Period == "monthly" && subscription.Amount == 299.50m &&
            subscription.NextPaymentDate == TestClock.Today)), Times.Once());
        Assert.AreEqual(12, result.Id);
        Assert.AreEqual("Music", result.Name);
    }

    [TestMethod]
    [DataRow("empty-name")]
    [DataRow("long-name")]
    [DataRow("invalid-category")]
    [DataRow("missing-amount")]
    [DataRow("below-minimum")]
    [DataRow("above-maximum")]
    [DataRow("fractional-kopek")]
    [DataRow("invalid-period")]
    [DataRow("missing-date")]
    [DataRow("past-date")]
    public async Task CreateAsync_InvalidInput_DoesNotSave(string scenario)
    {
        var input = ValidInput();
        switch (scenario)
        {
            case "empty-name": input.Name = "  "; break;
            case "long-name": input.Name = new string('x', 101); break;
            case "invalid-category": input.Category = "sports"; break;
            case "missing-amount": input.Amount = null; break;
            case "below-minimum": input.Amount = 0m; break;
            case "above-maximum": input.Amount = 1_000_000.01m; break;
            case "fractional-kopek": input.Amount = 10.001m; break;
            case "invalid-period": input.Period = "weekly"; break;
            case "missing-date": input.NextPaymentDate = null; break;
            case "past-date": input.NextPaymentDate = TestClock.Today.AddDays(-1); break;
            default: throw new ArgumentOutOfRangeException(nameof(scenario));
        }

        var error = await Assert.ThrowsExactlyAsync<ServiceException>(
            () => CreateService().CreateAsync(7, input));

        Assert.AreEqual(400, error.StatusCode);
        repository.Verify(x => x.AddAsync(It.IsAny<Subscription>()), Times.Never());
    }

    [TestMethod]
    public async Task UpdateAsync_ActiveSubscription_SavesEditedFields()
    {
        var subscription = new Subscription { Id = 12, UserId = 7, Name = "Old" };
        repository.Setup(x => x.FindAsync(12, 7)).ReturnsAsync(subscription);
        repository.Setup(x => x.SaveAsync()).Returns(Task.CompletedTask);
        var input = ValidInput();
        input.Category = "education";
        input.Period = "yearly";

        var result = await CreateService().UpdateAsync(7, 12, input);

        Assert.AreEqual("Music", subscription.Name);
        Assert.AreEqual("education", subscription.Category);
        Assert.AreEqual("yearly", subscription.Period);
        Assert.AreEqual(299.50m, subscription.Amount);
        Assert.AreEqual(TestClock.Today, subscription.NextPaymentDate);
        Assert.AreEqual(12, result.Id);
        Assert.AreEqual("Music", result.Name);
        repository.Verify(x => x.SaveAsync(), Times.Once());
    }

    [TestMethod]
    [DataRow(0, false, 400)]
    [DataRow(12, false, 404)]
    [DataRow(12, true, 409)]
    public async Task UpdateAsync_InvalidTarget_DoesNotSave(int id, bool found, int statusCode)
    {
        Subscription? subscription = found ? new Subscription { Id = id, IsActive = false } : null;
        repository.Setup(x => x.FindAsync(id, 7)).ReturnsAsync(subscription);

        var error = await Assert.ThrowsExactlyAsync<ServiceException>(
            () => CreateService().UpdateAsync(7, id, ValidInput()));

        Assert.AreEqual(statusCode, error.StatusCode);
        repository.Verify(x => x.SaveAsync(), Times.Never());
    }

    [TestMethod]
    public async Task CancelAsync_Twice_DeactivatesAndSavesOnlyOnce()
    {
        var subscription = new Subscription { Id = 12, UserId = 7, IsActive = true };
        repository.Setup(x => x.FindAsync(12, 7)).ReturnsAsync(subscription);
        repository.Setup(x => x.SaveAsync()).Returns(Task.CompletedTask);
        var service = CreateService();

        await service.CancelAsync(7, 12);
        Assert.IsFalse(subscription.IsActive);
        await service.CancelAsync(7, 12);

        repository.Verify(x => x.SaveAsync(), Times.Once());
    }

    [TestMethod]
    public async Task GetAllAsync_ReturnsBothActiveAndCancelledSubscriptions()
    {
        repository.Setup(x => x.GetByUserAsync(7)).ReturnsAsync(new List<Subscription>
        {
            new() { Id = 12, Name = "Music", IsActive = true },
            new() { Id = 13, Name = "Books", IsActive = false }
        });

        var result = await CreateService().GetAllAsync(7);

        CollectionAssert.AreEqual(new[] { 12, 13 }, result.Select(x => x.Id).ToArray());
        CollectionAssert.AreEqual(new[] { true, false }, result.Select(x => x.IsActive).ToArray());
    }
}

[TestClass]
public class ReportServiceTests
{
    [TestMethod]
    [DataRow(true)]
    [DataRow(false)]
    public async Task GetExpensesAsync_ValidRange_ReturnsTotalAndEveryCategory(bool hasPayments)
    {
        var start = TestClock.Today.AddDays(-2);
        var end = TestClock.Today;
        var payments = hasPayments ? new List<Payment>
        {
            new() { PaidOn = start, Category = "entertainment", Amount = 100m },
            new() { PaidOn = end, Category = "entertainment", Amount = 25m },
            new() { PaidOn = end, Category = "education", Amount = 50m }
        } : new List<Payment>();
        var repository = new Mock<IReportRepository>(MockBehavior.Strict);
        repository.Setup(x => x.GetPaymentsAsync(7, start, end)).ReturnsAsync(payments);
        var service = new ReportService(repository.Object, new TestClock());

        var result = await service.GetExpensesAsync(7, start, end);

        Assert.AreEqual(start, result.From);
        Assert.AreEqual(end, result.To);
        Assert.AreEqual(hasPayments ? 175m : 0m, result.Total);
        CollectionAssert.AreEqual(new[] { "entertainment", "education", "other" },
            result.ByCategory.Select(x => x.Category).ToArray());
        CollectionAssert.AreEqual(hasPayments ? new[] { 125m, 50m, 0m } : new[] { 0m, 0m, 0m },
            result.ByCategory.Select(x => x.Amount).ToArray());
        repository.Verify(x => x.GetPaymentsAsync(7, start, end), Times.Once());
    }

    [TestMethod]
    [DataRow(null, 0)]
    [DataRow(0, null)]
    [DataRow(0, -1)]
    [DataRow(0, 1)]
    public async Task GetExpensesAsync_InvalidRange_DoesNotQueryRepository(int? from, int? to)
    {
        var repository = new Mock<IReportRepository>();
        var service = new ReportService(repository.Object, new TestClock());

        var error = await Assert.ThrowsExactlyAsync<ServiceException>(() => service.GetExpensesAsync(
            7, from.HasValue ? TestClock.Today.AddDays(from.Value) : null,
            to.HasValue ? TestClock.Today.AddDays(to.Value) : null));

        Assert.AreEqual(400, error.StatusCode);
        repository.VerifyNoOtherCalls();
    }
}

[TestClass]
public class AuthServiceTests
{
    private const string Email = "student@example.com";
    private const string Password = "test-password";
    private readonly Mock<IUserRepository> users = new();
    private readonly Mock<ITokenService> tokens = new();
    private readonly PasswordHasher<User> hasher = new();

    private AuthService CreateService() => new(users.Object, hasher, tokens.Object);

    [TestMethod]
    public async Task RegisterAsync_ValidInput_NormalizesEmailAndStoresPasswordHash()
    {
        User? saved = null;
        users.Setup(x => x.FindByEmailAsync(Email)).ReturnsAsync((User?)null);
        users.Setup(x => x.AddAsync(It.IsAny<User>()))
            .Callback<User>(user => { user.Id = 7; saved = user; })
            .Returns(Task.CompletedTask);

        var result = await CreateService().RegisterAsync(new RegisterRequest
        {
            Email = "  STUDENT@EXAMPLE.COM  ",
            Password = Password
        });

        Assert.IsNotNull(saved);
        Assert.AreEqual(Email, saved!.Email);
        Assert.AreNotEqual(Password, saved.PasswordHash);
        Assert.AreEqual(PasswordVerificationResult.Success,
            hasher.VerifyHashedPassword(saved, saved.PasswordHash, Password));
        Assert.AreEqual(Email, result.Email);
        Assert.AreEqual(7, result.Id);
        users.Verify(x => x.FindByEmailAsync(Email), Times.Once());
        users.Verify(x => x.AddAsync(It.IsAny<User>()), Times.Once());
    }

    [TestMethod]
    [DataRow("empty-email")]
    [DataRow("long-email")]
    [DataRow("malformed-email")]
    [DataRow("null-password")]
    [DataRow("short-password")]
    [DataRow("long-password")]
    public async Task RegisterAsync_InvalidInput_RejectsBeforeQuery(string scenario)
    {
        var request = new RegisterRequest { Email = Email, Password = Password };
        switch (scenario)
        {
            case "empty-email": request.Email = " "; break;
            case "long-email": request.Email = new string('x', 255) + "@example.com"; break;
            case "malformed-email": request.Email = "invalid"; break;
            case "null-password": request.Password = null!; break;
            case "short-password": request.Password = "1234567"; break;
            case "long-password": request.Password = new string('x', 129); break;
            default: throw new ArgumentOutOfRangeException(nameof(scenario));
        }

        var error = await Assert.ThrowsExactlyAsync<ServiceException>(
            () => CreateService().RegisterAsync(request));

        Assert.AreEqual(400, error.StatusCode);
        users.VerifyNoOtherCalls();
    }

    [TestMethod]
    public async Task RegisterAsync_DuplicateEmail_DoesNotAddUser()
    {
        users.Setup(x => x.FindByEmailAsync(Email)).ReturnsAsync(new User { Email = Email });

        var error = await Assert.ThrowsExactlyAsync<ServiceException>(() =>
            CreateService().RegisterAsync(new RegisterRequest { Email = Email, Password = Password }));

        Assert.AreEqual(409, error.StatusCode);
        users.Verify(x => x.AddAsync(It.IsAny<User>()), Times.Never());
    }

    [TestMethod]
    [DataRow(false, false)]
    [DataRow(true, false)]
    [DataRow(true, true)]
    public async Task LoginAsync_ChecksCredentialsBeforeIssuingToken(bool userExists, bool correctPassword)
    {
        User? user = userExists ? new User { Id = 7, Email = Email } : null;
        if (user is not null)
        {
            user.PasswordHash = hasher.HashPassword(user, Password);
            tokens.Setup(x => x.CreateToken(user)).Returns(new LoginResponse
            {
                AccessToken = "test-token",
                ExpiresIn = 3600
            });
        }
        users.Setup(x => x.FindByEmailAsync(Email)).ReturnsAsync(user);
        var request = new LoginRequest
        {
            Email = "  STUDENT@EXAMPLE.COM  ",
            Password = correctPassword ? Password : "wrong-password"
        };

        if (correctPassword)
        {
            var result = await CreateService().LoginAsync(request);
            Assert.AreEqual("test-token", result.AccessToken);
            Assert.AreEqual(3600, result.ExpiresIn);
            tokens.Verify(x => x.CreateToken(user!), Times.Once());
        }
        else
        {
            var error = await Assert.ThrowsExactlyAsync<ServiceException>(
                () => CreateService().LoginAsync(request));
            Assert.AreEqual(401, error.StatusCode);
            tokens.VerifyNoOtherCalls();
        }
        users.Verify(x => x.FindByEmailAsync(Email), Times.Once());
    }

    [TestMethod]
    [DataRow("empty-email")]
    [DataRow("long-email")]
    [DataRow("null-password")]
    [DataRow("short-password")]
    [DataRow("long-password")]
    public async Task LoginAsync_InvalidInput_DoesNotQueryOrIssueToken(string scenario)
    {
        var request = new LoginRequest { Email = Email, Password = Password };
        switch (scenario)
        {
            case "empty-email": request.Email = " "; break;
            case "long-email": request.Email = new string('x', 255) + "@example.com"; break;
            case "null-password": request.Password = null!; break;
            case "short-password": request.Password = "1234567"; break;
            case "long-password": request.Password = new string('x', 129); break;
            default: throw new ArgumentOutOfRangeException(nameof(scenario));
        }

        var error = await Assert.ThrowsExactlyAsync<ServiceException>(
            () => CreateService().LoginAsync(request));

        Assert.AreEqual(401, error.StatusCode);
        users.VerifyNoOtherCalls();
        tokens.VerifyNoOtherCalls();
    }
}

internal sealed class TestClock : TimeProvider
{
    internal static DateOnly Today { get; } = new(2026, 2, 1);

    public override DateTimeOffset GetUtcNow() =>
        new(2026, 2, 1, 12, 0, 0, TimeSpan.Zero);
}
