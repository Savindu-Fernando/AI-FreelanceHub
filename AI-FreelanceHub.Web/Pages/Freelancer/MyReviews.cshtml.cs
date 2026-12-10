using AI_FreelanceHub.Web.Repositories;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using System.Security.Claims;

namespace AI_FreelanceHub.Web.Pages.Freelancer;

[Authorize(Roles = "Freelancer")]
public class MyReviewsModel : PageModel
{
    private readonly ReviewRepository _repository;
    private readonly ILogger<MyReviewsModel> _logger;

    public MyReviewsModel(ReviewRepository repository, ILogger<MyReviewsModel> logger)
    {
        _repository = repository;
        _logger = logger;
    }

    public List<FreelancerReview> Reviews { get; private set; } = new();
    public string? ErrorMessage { get; private set; }
    public double AverageRating => Reviews.Count == 0 ? 0 : Reviews.Average(r => r.Rating);

    public async Task<IActionResult> OnGetAsync()
    {
        if (!int.TryParse(User.FindFirstValue(ClaimTypes.NameIdentifier), out int userId))
        {
            return Challenge();
        }

        try
        {
            Reviews = await _repository.GetMyReviewsAsync(userId);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Unable to load freelancer reviews.");
            ErrorMessage = "Unable to load your reviews. Please try again.";
        }

        return Page();
    }
}
