using System.Globalization;
using System.Security.Claims;
using AI_FreelanceHub.Web.Repositories;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;

namespace AI_FreelanceHub.Web.Pages.Dashboard;

[Authorize(Roles = "Manager")]
public class ManagerDashboardModel : PageModel
{
    private readonly ManagerRepository _repository;
    private readonly ILogger<ManagerDashboardModel> _logger;

    public ManagerDashboardModel(ManagerRepository repository, ILogger<ManagerDashboardModel> logger)
    {
        _repository = repository;
        _logger = logger;
    }

    public string ManagerName { get; private set; } = "Manager";
    public ManagerOverview? Overview { get; private set; }
    public List<ManagerTrend> Trends { get; private set; } = new();
    public List<ManagerActivity> Activity { get; private set; } = new();
    public string EndMonth { get; private set; } = "";
    public string? ErrorMessage { get; private set; }

    public async Task<IActionResult> OnGetAsync(string? endMonth)
    {
        if (!int.TryParse(User.FindFirstValue(ClaimTypes.NameIdentifier), out int userId))
            return Challenge();

        var today = DateOnly.FromDateTime(DateTime.UtcNow);
        var month = new DateOnly(today.Year, today.Month, 1);

        if (!string.IsNullOrEmpty(endMonth))
        {
            if (!DateOnly.TryParseExact(endMonth + "-01", "yyyy-MM-dd", CultureInfo.InvariantCulture,
                    DateTimeStyles.None, out month) || month.Year < 1900 || month > today)
                return BadRequest("Invalid trend month.");
        }

        EndMonth = month.ToString("yyyy-MM", CultureInfo.InvariantCulture);

        try
        {
            var name = await _repository.GetActiveManagerNameAsync(userId);
            if (name is null)
                return Forbid();

            ManagerName = name;
            Overview = await _repository.GetOverviewAsync();
            Trends = await _repository.GetTrendsAsync(month);
            Activity = await _repository.GetActivityAsync();
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Failed to load manager dashboard.");
            ErrorMessage = "Unable to load dashboard data. Please try again.";
        }

        return Page();
    }
}
