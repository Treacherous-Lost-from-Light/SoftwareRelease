
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.AspNetCore.Authorization;
using Microsoft.EntityFrameworkCore;
using SoftwareReleaseVersion.Data;
using SoftwareReleaseVersion.Models;
using SoftwareReleaseVersion.ViewModels;

namespace SoftwareReleaseVersion.Pages
{
    [Authorize(Roles = "ReleaseManager")]
    public class ApprovalModel : PageModel
    {
        private readonly AppDbContext _context;

        public List<Release> Releases { get; set; } = new();

        // Review changes
        public Release? ReviewRelease { get; set; }
        public List<FieldChange> ChangesSinceLastReview { get; set; } = new();
        public DateTime? LastReviewedAt { get; set; }
        public List<ChangeEntry> ChangeLog { get; set; } = new();
        public List<Release> ApprovedReleases { get; set; } = new();
        public List<Release> DeployedReleases { get; set; } = new();
        public ApprovalModel(AppDbContext context)
        {
            _context = context;
        }

        // Record release activity
        public void RecordHistory(
            Release release,
            string actionType,
            string? comment = null)
        {
            _context.ReleaseHistories.Add(new ReleaseHistory
            {
                ReleaseId = release.Id,
                ProjectName = release.ProjectName,
                Version = release.Version,
                Description = release.Description,
                Status = release.Status,
                ReleaseDate = release.ReleaseDate,

                ApprovalStatus = release.ApprovalStatus,
                ApprovalDate = release.ApprovalDate,
                DeploymentStatus = release.DeploymentStatus,

                ChangedAt = DateTime.Now,
                ActionType = actionType,
                Comment = comment,
                ChangedBy = User.Identity?.Name ?? "Unknown"
            });
        }

        // Record deployment events separately
        private void RecordDeployment(
            Release release,
            string actionType,
            string? comment = null)
        {
            _context.DeploymentHistories.Add(new DeploymentHistory
            {
                ReleaseId = release.Id,
                ProjectName = release.ProjectName,
                Version = release.Version,
                ActionType = actionType,
                Comment = comment,
                ChangedBy = User.Identity?.Name ?? "Unknown",
                ChangedAt = DateTime.Now
            });
        }

        // READ
        public async Task OnGetAsync(){
            Releases = await _context.Releases
           .Where(r => r.ApprovalStatus == "Pending")
           .OrderBy(r => r.ProjectName)
           .ThenBy(r => r.Version)
           .ToListAsync();

            ApprovedReleases = await _context.Releases
             .Where(r => r.ApprovalStatus == "Approved"
              && r.DeploymentStatus != "Deployed")
             .OrderBy(r => r.ProjectName)
             .ThenBy(r => r.Version)
             .ToListAsync();

            DeployedReleases = await _context.Releases
             .Where(r => r.ApprovalStatus == "Approved"
              && r.DeploymentStatus == "Deployed")
             .OrderBy(r => r.ProjectName)
             .ThenBy(r => r.Version)
             .ToListAsync();
        }

        // Open Review Changes
        public async Task<IActionResult> OnGetReviewAsync(int id)
        {
            ReviewRelease = await _context.Releases.FindAsync(id);

            if (ReviewRelease == null)
                return NotFound();

            Releases = await _context.Releases
              .Where(r => r.ApprovalStatus == "Pending")
              .OrderBy(r => r.ProjectName)
              .ThenBy(r => r.Version)
              .ToListAsync();

            ApprovedReleases = await _context.Releases
              .Where(r => r.ApprovalStatus == "Approved"
               && r.DeploymentStatus != "Deployed")
              .OrderBy(r => r.ProjectName)
              .ThenBy(r => r.Version)
              .ToListAsync();

            DeployedReleases = await _context.Releases
             .Where(r => r.ApprovalStatus == "Approved"
              && r.DeploymentStatus == "Deployed")
             .OrderBy(r => r.ProjectName)
             .ThenBy(r => r.Version)
             .ToListAsync();

            var histories = await _context.ReleaseHistories
                .Where(rh => rh.ReleaseId == id)
                .OrderBy(rh => rh.ChangedAt)
                .ToListAsync();

            ChangesSinceLastReview =
                ReleaseChangeTracker.GetChangesSinceLastReview(
                    ReviewRelease,
                    histories,
                    out var lastReviewedAt);

            LastReviewedAt = lastReviewedAt;

            ChangeLog = ReleaseChangeTracker.GetChangeLog(
                ReviewRelease,
                histories);

            return Page();
        }

        // APPROVE
        public async Task<IActionResult> OnPostApproveAsync(
            int id,
            string? comment)
        {
            var release = await _context.Releases.FindAsync(id);

            if (release == null)
                return NotFound();

            if (release.ApprovalStatus != "Pending" ||
                release.DeploymentStatus == "Deployed")
                return RedirectToPage("/Approval");

            RecordHistory(release, "Approved", comment);

            release.ApprovalStatus = "Approved";
            release.ApprovalDate = DateTime.Now;
            release.ApprovedBy = User.Identity?.Name ?? "Unknown";

            await _context.SaveChangesAsync();

            return RedirectToPage("/Approval");
        }

        // REJECT
        public async Task<IActionResult> OnPostRejectAsync(
            int id,
            string? comment)
        {
            var release = await _context.Releases.FindAsync(id);

            if (release == null)
                return NotFound();

            if (release.ApprovalStatus != "Pending" ||
               release.DeploymentStatus == "Deployed")
                return RedirectToPage("/Approval");

            if (string.IsNullOrWhiteSpace(comment))
            {
                TempData["ActionError"] =
                    "Please tell us why you are rejecting this release.";

                return RedirectToPage("/Approval");
            }

            RecordHistory(release, "Rejected", comment);

            release.ApprovalStatus = "Rejected";
            release.ApprovalDate = DateTime.Now;
            release.ApprovedBy = "None";

            await _context.SaveChangesAsync();

            return RedirectToPage("/Approval");
        }

        // DEPLOY
        public async Task<IActionResult> OnPostDeployAsync(
            int id,
            string? comment)
        {
            var release = await _context.Releases.FindAsync(id);

            if (release == null)
                return NotFound();

            if (release.ApprovalStatus != "Approved" ||
                release.DeploymentStatus == "Deployed")
            {
                return RedirectToPage("/Approval");
            }

            // Find any deployed release of the same project.
            var previousActive = await _context.Releases
                .Where(r =>
                    r.ProjectName == release.ProjectName &&
                    r.Id != release.Id &&
                    r.DeploymentStatus == "Deployed")
                .ToListAsync();

            // Mark previous active releases as superseded.
            foreach (var previous in previousActive)
            {
                RecordHistory(
                    previous,
                    "Superseded",
                    $"Superseded by v{release.Version}.");

                RecordDeployment(
                    previous,
                    "Superseded",
                    $"Superseded by v{release.Version}.");

                previous.DeploymentStatus = "Not Deployed";
            }

            // Deploy the selected release.
            RecordHistory(release, "Deployed", comment);
            RecordDeployment(release, "Deployed", comment);

            release.DeploymentStatus = "Deployed";
            release.DeployedBy = User.Identity?.Name ?? "Unknown";

            await _context.SaveChangesAsync();

            return RedirectToPage("/Approval");
        }

        // ROLLBACK
        public async Task<IActionResult> OnPostRollbackAsync(
            int id,
            string? comment)
        {
            var release = await _context.Releases.FindAsync(id);

            if (release == null)
                return NotFound();

            if (release.DeploymentStatus != "Deployed" ||
                release.ApprovalStatus != "Approved")
            {
                return RedirectToPage("/Approval");
            }

            if (string.IsNullOrWhiteSpace(comment))
            {
                TempData["ActionError"] =
                    "Please provide a reason for rollback.";

                return RedirectToPage("/Approval");
            }

            // Find the most recent eligible previous deployment
            // belonging to the same project.
            var deploymentEvents = await _context.DeploymentHistories
                .Where(d =>
                    d.ProjectName == release.ProjectName &&
                    d.ReleaseId != release.Id)
                .OrderByDescending(d => d.ChangedAt)
                .ToListAsync();

            var latestEventPerRelease = deploymentEvents
                .GroupBy(d => d.ReleaseId)
                .Select(g => g.First())
                .Where(d =>
                    d.ActionType == "Deployed" ||
                    d.ActionType == "Superseded" ||
                    d.ActionType == "Restored")
                .OrderByDescending(d => d.ChangedAt)
                .ToList();

            Release? previousRelease = null;

            foreach (var deploymentEvent in latestEventPerRelease)
            {
                var candidate = await _context.Releases
                    .FirstOrDefaultAsync(r =>
                        r.Id == deploymentEvent.ReleaseId &&
                        r.ProjectName == release.ProjectName &&
                        r.ApprovalStatus == "Approved" &&
                        r.DeploymentStatus != "Deployed");

                if (candidate != null)
                {
                    previousRelease = candidate;
                    break;
                }
            }

            // Record the rollback of the current release.
            RecordHistory(release, "Rolled Back", comment);
            RecordDeployment(release, "Rolled Back", comment);

            release.DeploymentStatus = "Rolled Back";

            // Restore the previous release, if one exists.
            if (previousRelease != null)
            {
                RecordHistory(
                    previousRelease,
                    "Restored",
                    $"Restored after rollback of v{release.Version}. Reason: {comment}");

                RecordDeployment(
                    previousRelease,
                    "Restored",
                    $"Restored after rollback of v{release.Version}. Reason: {comment}");

                previousRelease.DeploymentStatus = "Deployed";
                previousRelease.DeployedBy =
                    User.Identity?.Name ?? "Unknown";
            }

            await _context.SaveChangesAsync();

            if (previousRelease == null)
            {
                TempData["ActionError"] =
                    "Rollback completed, but no previous eligible release was available to restore.";
            }

            return RedirectToPage("/Approval");
        }
    }
}
