using Subscriptions.Data;
using Subscriptions.DTOs;
using Subscriptions.Models;

namespace Subscriptions.Services
{
    public class PaymentService
    {
        private readonly ISubscriptionRepository _subscriptions;
        private readonly IPaymentRepository _payments;
        private readonly TimeProvider _timeProvider;

        public PaymentService(
            ISubscriptionRepository subscriptions,
            IPaymentRepository payments,
            TimeProvider timeProvider)
        {
            _subscriptions = subscriptions;
            _payments = payments;
            _timeProvider = timeProvider;
        }

        public async Task<PaymentResponse> CreateAsync(
            int userId,
            int subscriptionId,
            PaymentInput input)
        {
            var subscription = await GetOwnedAsync(
                subscriptionId,
                userId);

            if (!subscription.IsActive)
            {
                throw new ServiceException(
                    409,
                    "Отменённую подписку нельзя оплачивать.");
            }

            if (input.DueDate is not DateOnly dueDate
                || input.PaidOn is not DateOnly paidOn)
            {
                throw new ServiceException(
                    400,
                    "Укажите dueDate и paidOn.");
            }

            var today = DateOnly.FromDateTime(
                _timeProvider.GetUtcNow().UtcDateTime);

            if (paidOn > today)
            {
                throw new ServiceException(
                    400,
                    "Дата фактической оплаты не может быть в будущем.");
            }

            if (await _payments.ExistsAsync(subscriptionId, dueDate))
            {
                throw new ServiceException(
                    409,
                    "Этот период подписки уже оплачен.");
            }

            if (dueDate != subscription.NextPaymentDate)
            {
                throw new ServiceException(
                    409,
                    "Плановая дата не совпадает с датой следующей оплаты.");
            }

            DateOnly nextDate;

            try
            {
                nextDate = subscription.Period switch
                {
                    "monthly" => dueDate.AddMonths(1),
                    "yearly" => dueDate.AddYears(1),

                    _ => throw new ServiceException(
                        400,
                        "Неизвестный период подписки.")
                };
            }
            catch (ArgumentOutOfRangeException)
            {
                throw new ServiceException(
                    400,
                    "Невозможно рассчитать следующую дату оплаты.");
            }

            var payment = new Payment
            {
                SubscriptionId = subscription.Id,
                DueDate = dueDate,
                PaidOn = paidOn,
                Amount = subscription.Amount,
                Category = subscription.Category
            };

            await _payments.AddAndAdvanceAsync(
                payment,
                subscription,
                nextDate);

            return ToResponse(payment);
        }

        public async Task<List<PaymentResponse>> GetAllAsync(
            int userId,
            int subscriptionId)
        {
            await GetOwnedAsync(subscriptionId, userId);

            var payments = await _payments.GetBySubscriptionAsync(
                subscriptionId);

            return payments.Select(ToResponse).ToList();
        }

        private async Task<Subscription> GetOwnedAsync(
            int id,
            int userId)
        {
            if (id <= 0)
            {
                throw new ServiceException(
                    400,
                    "Номер подписки должен быть положительным.");
            }

            var subscription = await _subscriptions.FindAsync(
                id,
                userId);

            if (subscription is null)
            {
                throw new ServiceException(
                    404,
                    "Подписка не найдена.");
            }

            return subscription;
        }

        private static PaymentResponse ToResponse(Payment payment)
        {
            return new PaymentResponse
            {
                Id = payment.Id,
                SubscriptionId = payment.SubscriptionId,
                DueDate = payment.DueDate,
                PaidOn = payment.PaidOn,
                Amount = payment.Amount,
                Category = payment.Category
            };
        }
    }
}
