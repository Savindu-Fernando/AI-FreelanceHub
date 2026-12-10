using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using AI_FreelanceHub.Web.Repositories;
using System.ComponentModel.DataAnnotations;
using System.Security.Claims;

namespace AI_FreelanceHub.Web.Pages.Freelancer;

[Authorize(Roles="Freelancer")]
public class MyProfileModel : PageModel
{
    private readonly AccountRepository _repository;
    private readonly ILogger<MyProfileModel> _logger;
    public MyProfileModel(AccountRepository repository, ILogger<MyProfileModel> logger)
    { _repository=repository; _logger=logger; }

    [BindProperty, Required, StringLength(100)] public string FirstName { get; set; } = "";
    [BindProperty, Required, StringLength(100)] public string LastName { get; set; } = "";
    [BindProperty, Phone, StringLength(30)] public string? Phone { get; set; }
    [BindProperty, Required, StringLength(100)] public string Country { get; set; } = "";
    [BindProperty, Range(typeof(decimal), "0", "1000000000")] public decimal HourlyRate { get; set; }
    [BindProperty, StringLength(3000)] public string? Bio { get; set; }
    [BindProperty] public List<FreelancerSkillInput> Skills { get; set; } = new();
    public List<FreelancerSkillOption> AvailableSkills { get; set; } = new();
    public FreelancerProfile? Profile { get; set; }
    public string? ErrorMessage { get; set; }
    public bool CanEdit => Profile?.AccountStatus is "Active" or "Pending";
    public string Initials => string.Concat(new[] { Profile?.FirstName, Profile?.LastName }
        .Where(n => !string.IsNullOrWhiteSpace(n)).Select(n => char.ToUpperInvariant(n!.Trim()[0])));
    private bool TryUser(out int id) => int.TryParse(User.FindFirstValue(ClaimTypes.NameIdentifier), out id);

    public async Task<IActionResult> OnGetAsync()
    {
        if (!TryUser(out int id)) return Challenge();
        try
        {
            Profile = await _repository.GetFreelancerProfileAsync(id);
            if (Profile == null) return Forbid();
            AvailableSkills = await _repository.GetFreelancerSkillOptionsAsync();
            FirstName=Profile.FirstName; LastName=Profile.LastName; Phone=Profile.Phone;
            Country=Profile.Country; HourlyRate=Profile.HourlyRate; Bio=Profile.Bio;
            Skills=Profile.Skills;
        }
        catch (Exception ex) { _logger.LogError(ex,"Failed to load freelancer profile."); ErrorMessage="Unable to load your profile."; }
        return Page();
    }

    public async Task<IActionResult> OnPostAsync()
    {
        if (!TryUser(out int id)) return Challenge();
        try
        {
            Profile=await _repository.GetFreelancerProfileAsync(id);
            if (Profile == null || !CanEdit) return Forbid();
            AvailableSkills=await _repository.GetFreelancerSkillOptionsAsync();
            if (Skills.Select(s=>s.SkillID).Distinct().Count()!=Skills.Count)
                ModelState.AddModelError(nameof(Skills),"Do not select the same skill twice.");
            if (Skills.Any(s=>!AvailableSkills.Any(a=>a.SkillID==s.SkillID) ||
                !FreelancerSkillInput.Levels.Contains(s.ProficiencyLevel) || s.YearsExperience<0))
                ModelState.AddModelError(nameof(Skills),"Select valid skills, proficiency levels and non-negative years of experience.");
            if (!ModelState.IsValid) return Page();
            if (!await _repository.UpdateFreelancerProfileAsync(id,FirstName,LastName,Phone,Country,HourlyRate,Bio,Skills))
            { ErrorMessage="Your profile could not be updated."; return Page(); }
            TempData["SuccessMessage"]="Your profile has been updated successfully.";
            return RedirectToPage();
        }
        catch (Exception ex) { _logger.LogError(ex,"Failed to update freelancer profile."); ErrorMessage="Unable to save your profile. Please try again."; return Page(); }
    }
}
