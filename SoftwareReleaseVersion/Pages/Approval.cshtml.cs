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

        //Review changes
        public Release? ReviewRelease { get; set; }
        public List<FieldChange> ChangesSinceLastReview { get; set; } = new();
        public DateTime? LastReviewedAt { get; set; }
        public List<ChangeEntry> ChangeLog { get; set; } = new();

        public ApprovalModel(AppDbContext context){
            _context = context;
        }
        public void RecordHistory(Release release, string actionType, string? comment = null)
        {
            _context.ReleaseHistories.Add(new ReleaseHistory
            {
                //Release information
                ReleaseId = release.Id,
                ProjectName = release.ProjectName,
                Version = release.Version,
                Description = release.Description,
                Status = release.Status,
                ReleaseDate = release.ReleaseDate,

                //History information
                ApprovalStatus = release.ApprovalStatus,
                ApprovalDate = release.ApprovalDate,
                DeploymentStatus = release.DeploymentStatus,

                //Action information
                ChangedAt = DateTime.Now,
                ActionType = actionType,
                Comment = comment,
                ChangedBy = User.Identity?.Name ?? "Unknown"
            });
        }

        //READ
        public async Task OnGetAsync(){
            Releases = await _context.Releases.ToListAsync();
        }

        //Show what changed in a release so the manager can check it before approving
        public async Task<IActionResult> OnGetReviewAsync(int id)
        {
            ReviewRelease = await _context.Releases.FindAsync(id);
            if (ReviewRelease == null)
                return NotFound();

            Releases = await _context.Releases.ToListAsync();

            var histories = await _context.ReleaseHistories
                .Where(rh => rh.ReleaseId == id)
                .ToListAsync();

            ChangesSinceLastReview = ReleaseChangeTracker.GetChangesSinceLastReview(
                ReviewRelease, histories, out var lastReviewedAt);
            LastReviewedAt = lastReviewedAt;
            ChangeLog = ReleaseChangeTracker.GetChangeLog(ReviewRelease, histories);

            return Page();
        }

        //UPDATE
        //Approve a release
        public async Task<IActionResult> OnPostApproveAsync(int id, string? comment) { 
            var Release = await _context.Releases.FindAsync(id);
            if (Release == null)
                return NotFound();
            else if(Release.ApprovalStatus == "Approved" ||
                Release.DeploymentStatus == "Deployed")
                return RedirectToPage("/Approval");

            RecordHistory(Release, "Approval", comment);

            Release.ApprovalStatus = "Approved";
            Release.ApprovalDate = DateTime.Now;
            await _context.SaveChangesAsync();
            return RedirectToPage("/Approval");
        }

        //Reject a release
        public async Task<IActionResult> OnPostRejectAsync(int id, string? comment)
        {
            var Release = await _context.Releases.FindAsync(id);
            if (Release == null)
                return NotFound();
            else if (Release.ApprovalStatus == "Rejected")
                return RedirectToPage("/Approval");

            if (string.IsNullOrWhiteSpace(comment)){
                TempData["ActionError"] = "Please tell us why you are rejecting this release.";
                return RedirectToPage("/Approval");
            }
            RecordHistory(Release, "Rejected", comment);

            Release.ApprovalStatus = "Rejected";
            Release.ApprovalDate = DateTime.Now;
            Release.ApprovedBy = "None";

            if (Release.DeploymentStatus == "Deployed")
                Release.DeploymentStatus = "Not Deployed";

            await _context.SaveChangesAsync();
            return RedirectToPage("/Approval");
        }


        public async Task<IActionResult> OnPostDeployAsync(int id) {
            var Release = await _context.Releases.FindAsync(id);
            if (Release == null)
                return NotFound();
            if(Release.DeploymentStatus == "Deployed" ||
                    Release.ApprovalStatus != "Approved")
               return RedirectToPage("/Approval");
            RecordHistory(Release, "Deployed");
            Release.DeploymentStatus = "Deployed";
            await _context.SaveChangesAsync();
            return RedirectToPage("/Approval");
        }

        //Roll back a deployed release
        public async Task<IActionResult> OnPostRollbackAsync(int id, string? comment)
        {
            var release = await _context.Releases.FindAsync(id);
            if (release == null)
                return NotFound();

            // Only allow rollback if the release is currently deployed and approved
            if (release.DeploymentStatus != "Deployed" ||
                release.ApprovalStatus != "Approved")
                return RedirectToPage("/Approval");

            if (string.IsNullOrWhiteSpace(comment)){
                TempData["ActionError"] = "Please provide a reason for rollback.";
                return RedirectToPage("/Approval");
            }

            RecordHistory(release, "Rolled Back", comment);

            release.DeploymentStatus = "Rolled Back";

            await _context.SaveChangesAsync();
            return RedirectToPage("/Approval");
        }

    }
}
