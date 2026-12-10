using System.Globalization;
using System.Security.Claims;
using System.Text;
using AI_FreelanceHub.Web.Repositories;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;

namespace AI_FreelanceHub.Web.Pages.Dashboard;

[Authorize(Roles = "Manager")]
public class ManagerReportsModel : PageModel
{
    private readonly ManagerRepository _repository;
    private readonly ILogger<ManagerReportsModel> _logger;

    public ManagerReportsModel(ManagerRepository repository, ILogger<ManagerReportsModel> logger)
    {
        _repository = repository;
        _logger = logger;
    }

    public string ReportType { get; private set; } = "projects";
    public string? From { get; private set; }
    public string? To { get; private set; }
    public ManagerReport? Report { get; private set; }
    public string? ErrorMessage { get; private set; }

    public Task<IActionResult> OnGetAsync(string type = "projects", string? from = null, string? to = null)
    {
        return LoadReportAsync(type, from, to, false);
    }

    public Task<IActionResult> OnGetExportAsync(string type = "projects", string? from = null, string? to = null)
    {
        return LoadReportAsync(type, from, to, true);
    }

    private async Task<IActionResult> LoadReportAsync(string type, string? from, string? to, bool export)
    {
        if (!int.TryParse(User.FindFirstValue(ClaimTypes.NameIdentifier), out int userId))
            return Challenge();

        if (!ManagerRepository.IsReportType(type))
            return BadRequest("Unknown report type.");

        ReportType = type;
        From = type == "services" ? null : from;
        To = type == "services" ? null : to;

        try
        {
            if (await _repository.GetActiveManagerNameAsync(userId) is null)
                return Forbid();

            if (!ValidDate(From) || !ValidDate(To) ||
                (!string.IsNullOrEmpty(From) && !string.IsNullOrEmpty(To) &&
                 string.CompareOrdinal(From, To) > 0))
            {
                ErrorMessage = "Enter a valid date range. The start date must not be after the end date.";
                return export ? BadRequest(ErrorMessage) : Page();
            }

            Report = await _repository.GenerateReportAsync(type,
                string.IsNullOrEmpty(From) ? null : From,
                string.IsNullOrEmpty(To) ? null : To);

            if (export)
            {
                var csv = new StringBuilder();
                csv.AppendLine(string.Join(",", Report.Columns.Select(EscapeCsv)));
                foreach (var row in Report.Rows)
                    csv.AppendLine(string.Join(",", row.Select(EscapeCsv)));

                // UTF-8 BOM supports Unicode names when opened in Excel.
                var bytes = Encoding.UTF8.GetPreamble().Concat(Encoding.UTF8.GetBytes(csv.ToString())).ToArray();
                return File(bytes, "text/csv; charset=utf-8", $"{type}-report-{DateTime.UtcNow:yyyy-MM-dd}.csv");
            }
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Failed to generate manager report.");
            ErrorMessage = "Unable to generate this report. Please try again.";
            if (export)
                return StatusCode(500, ErrorMessage);
        }

        return Page();
    }

    private static bool ValidDate(string? value)
    {
        return string.IsNullOrEmpty(value) || DateOnly.TryParseExact(value, "yyyy-MM-dd",
            CultureInfo.InvariantCulture, DateTimeStyles.None, out _);
    }

    private static string EscapeCsv(string value)
    {
        // Protect spreadsheet users from formula injection in user-supplied text.
        string trimmed = value.TrimStart();
        if (trimmed.Length > 0 && "=+-@".Contains(trimmed[0]))
            value = "'" + value;
        if (value.StartsWith('\t') || value.StartsWith('\r') || value.StartsWith('\n'))
            value = "'" + value;
        return "\"" + value.Replace("\"", "\"\"") + "\"";
    }
}
