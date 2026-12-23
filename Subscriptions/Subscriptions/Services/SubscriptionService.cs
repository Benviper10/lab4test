using Subscriptions.Data;
using Subscriptions.DTOs;
using Subscriptions.Models;

namespace Subscriptions.Services
{
    public class SubscriptionService
    {
        private readonly ISubscriptionRepository _subscriptions;
        private readonly TimeProvider _timeProvider;

        public SubscriptionService(
            ISubscriptionRepository subscriptions,
            TimeProvider timeProvider)
        {
            _subscriptions = subscriptions;
            _timeProvider = timeProvider;
        }

        public async Task<List<SubscriptionResponse>> GetAllAsync(
            int userId)
        {
            var subscriptions =
                await _subscriptions.GetByUserAsync(userId);

            return subscriptions.Select(ToResponse).ToList();
        }

        //создаёт подписку.
        public async Task<SubscriptionResponse> CreateAsync(
            int userId,
            SubscriptionInput input)
        {
            Validate(input); //проверяет входные данные

            var subscription = new Subscription
            {
                UserId = userId,
                IsActive = true
            };

            ApplyFields(subscription, input);

            await _subscriptions.AddAsync(subscription);

            return ToResponse(subscription);
        }

        //изменяет подписку
        public async Task<SubscriptionResponse> UpdateAsync(
            int userId,
            int id,
            SubscriptionInput input)
        {
            var subscription = await GetOwnedAsync(id, userId);

            if (!subscription.IsActive)
            {
                throw new ServiceException(
                    409,
                    "Отменённую подписку нельзя изменять.");
            }

            Validate(input);
            ApplyFields(subscription, input);

            await _subscriptions.SaveAsync();

            return ToResponse(subscription);
        }

        //устанавливает IsActive = false, сохраняя запись и историю.
        public async Task CancelAsync(int userId, int id)
        {
            var subscription = await GetOwnedAsync(id, userId);

            if (!subscription.IsActive)
            {
                return;
            }

            subscription.IsActive = false;

            await _subscriptions.SaveAsync();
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

            var subscription =
                await _subscriptions.FindAsync(id, userId);

            if (subscription is null)
            {
                throw new ServiceException(
                    404,
                    "Подписка не найдена.");
            }

            return subscription;
        }

        private void Validate(SubscriptionInput input)
        {
            var name = (input.Name ?? string.Empty).Trim();

            if (name.Length == 0 || name.Length > 100)
            {
                throw new ServiceException(
                    400,
                    "Название должно содержать от 1 до 100 символов.");
            }

            if (input.Category is not
                ("entertainment" or "education" or "other"))
            {
                throw new ServiceException(
                    400,
                    "Категория: entertainment, education или other.");
            }

            if (input.Amount is not decimal amount
                || amount < 0.01m
                || amount > 1000000m
                || decimal.Round(amount, 2) != amount)
            {
                throw new ServiceException(
                    400,
                    "Стоимость: от 0.01 до 1000000 рублей, "
                    + "не более двух знаков после точки.");
            }

            if (input.Period is not ("monthly" or "yearly"))
            {
                throw new ServiceException(
                    400,
                    "Период должен быть monthly или yearly.");
            }

            var today = DateOnly.FromDateTime(
                _timeProvider.GetUtcNow().UtcDateTime);

            if (input.NextPaymentDate is not DateOnly date
                || date < today)
            {
                throw new ServiceException(
                    400,
                    "Укажите дату следующей оплаты не раньше сегодняшней.");
            }
        }

        private static void ApplyFields(
            Subscription subscription,
            SubscriptionInput input)
        {
            subscription.Name = input.Name.Trim();
            subscription.Category = input.Category;
            subscription.Amount = input.Amount!.Value;
            subscription.Period = input.Period;
            subscription.NextPaymentDate =
                input.NextPaymentDate!.Value;
        }

        //готовит данные для ответа клиенту.
        private static SubscriptionResponse ToResponse(
            Subscription subscription)
        {
            return new SubscriptionResponse
            {
                Id = subscription.Id,
                Name = subscription.Name,
                Category = subscription.Category,
                Amount = subscription.Amount,
                Period = subscription.Period,
                NextPaymentDate = subscription.NextPaymentDate,
                IsActive = subscription.IsActive
            };
        }
    }
}
