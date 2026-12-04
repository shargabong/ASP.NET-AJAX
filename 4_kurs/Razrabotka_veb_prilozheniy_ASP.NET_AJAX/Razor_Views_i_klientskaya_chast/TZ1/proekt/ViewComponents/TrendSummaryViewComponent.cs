using DashboardAdmin.Models;
using DashboardAdmin.Services;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Razor.Compilation;

namespace DashboardAdmin.ViewComponents
{
    public class TrendSummaryViewComponent : ViewComponent
    {
        private readonly IDashboardRepository _repository;

        public TrendSummaryViewComponent(IDashboardRepository repository)
        {
            _repository = repository;
        }
        public IViewComponentResult Invoke()
        {
            var cards = _repository.GetAllCards();
            var summary = cards.GroupBy(c => c.Trend)
                .Select(g => new TrendSummaryItem
                {
                    Trend = g.Key,
                    Count = g.Count(),
                    TotalValue = g.Sum(c => c.Value)
                })
                .ToList();
            return View(summary);
        }
    }
}
