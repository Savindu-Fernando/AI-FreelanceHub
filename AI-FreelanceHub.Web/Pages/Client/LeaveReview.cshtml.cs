using AI_FreelanceHub.Web.Repositories;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using System.ComponentModel.DataAnnotations;
using System.Security.Claims;

namespace AI_FreelanceHub.Web.Pages.Client;

[Authorize(Roles = "Client")]
public class LeaveReviewModel : PageModel
{
    private readonly ReviewRepository _repository;
    private readonly ILogger<LeaveReviewModel> _logger;

    public LeaveReviewModel(ReviewRepository repository, ILogger<LeaveReviewModel> logger)
    {
        _repository = repository;
        _logger = logger;
    }

    public ReviewOpportunity? Opportunity { get; private set; }
    public string? ErrorMessage { get; private set; }

    [BindProperty]
    [Range(1, 5, ErrorMessage = "Select a rating between 1 and 5.")]
    public int Rating { get; set; }

    [BindProperty]
    [Required(ErrorMessage = "Please write a review.")]
    [StringLength(1000)]
    public string Comment { get; set; } = string.Empty;

    public async Task<IActionResult> OnGetAsync(int id)
    {
        if (!TryGetUserId(out int userId))
        {
            return Challenge();
        }

        try
        {
            Opportunity = await _repository.GetOpportunityAsync(userId, id);
            return Opportunity == null ? NotFound() : Page();
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Unable to load review opportunity.");
            ErrorMessage = "Unable to load this review. Please try again.";
            return Page();
        }
    }

    public async Task<IActionResult> OnPostAsync(int id)
    {
        if (!TryGetUserId(out int userId))
        {
            return Challenge();
        }

        try
        {
            Opportunity = await _repository.GetOpportunityAsync(userId, id);
            if (Opportunity == null)
            {
                return NotFound();
            }

            if (!Opportunity.CanReview || !ModelState.IsValid)
            {
                return Page();
            }

            bool saved = await _repository.SubmitAsync(userId, id, Rating, Comment);
            if (!saved)
            {
                TempData["ReviewError"] = "The review could not be saved. Check the current assignment status.";
                return RedirectToPage(new { id });
            }

            TempData["ReviewSuccess"] = "Your review has been submitted successfully.";
            return RedirectToPage(new { id });
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Unable to submit review.");
            ErrorMessage = "Unable to submit your review. Please try again.";
            return Page();
        }
    }

    private bool TryGetUserId(out int userId)
    {
        return int.TryParse(User.FindFirstValue(ClaimTypes.NameIdentifier), out userId);
    }
}
