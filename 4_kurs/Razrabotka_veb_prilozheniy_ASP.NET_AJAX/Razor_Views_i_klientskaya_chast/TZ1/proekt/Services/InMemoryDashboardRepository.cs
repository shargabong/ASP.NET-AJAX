using System.Collections.Generic;
using System.Linq;
using DashboardAdmin.Models;

namespace DashboardAdmin.Services
{
    public class InMemoryDashboardRepository : IDashboardRepository
    {
        private static readonly List<DashboardCard> _cards = new()
        {
            new DashboardCard { Id = 1, Title = "Выручка", Value = 1500000m, Trend = Trend.Up, Unit = "руб.", Description = "Общий объем продаж за месяц" },
            new DashboardCard { Id = 2, Title = "Новые клиенты", Value = 350m, Trend = Trend.Up, Unit = "шт.", Description = "Регистрации на платформе" },
            new DashboardCard { Id = 3, Title = "Конверсия", Value = 2.4m, Trend = Trend.Stable, Unit = "%", Description = "Процент успешных заказов" },
            new DashboardCard { Id = 4, Title = "Операционные расходы", Value = -45000m, Trend = Trend.Down, Unit = "руб.", Description = "Внеплановые издержки" },
            new DashboardCard { Id = 5, Title = "Средний чек", Value = 4500m, Trend = Trend.Up, Unit = "руб.", Description = "Средняя стоимость покупки" },
            new DashboardCard { Id = 6, Title = "Отказы", Value = 12m, Trend = Trend.Down, Unit = "%", Description = "Пользователи, ушедшие без корзины" }
        };

        public IEnumerable<DashboardCard> GetAllCards() => _cards;

        public DashboardCard? GetById(int id) => _cards.FirstOrDefault(c => c.Id == id);

        public IEnumerable<DashboardCard> GetLatest(int count) => _cards.OrderByDescending(c => c.Id).Take(count);
    }
}
