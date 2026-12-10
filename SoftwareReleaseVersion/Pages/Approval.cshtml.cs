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
        public void RecordHistory(Release release)
        {
            _context.ReleaseHistories.Add(new ReleaseHistory
            {
                ReleaseId = release.Id,
                Version = release.Version,
                Description = release.Description,
                Status = release.Status,
                ReleaseDate = release.ReleaseDate,
                ChangedAt = DateTime.Now,
                ApprovalStatus = release.ApprovalStatus,
                ApprovalDate = release.ApprovalDate,
                DeploymentStatus = release.DeploymentStatus
            });
        }

        public async Task OnGetAsync(){
            Releases = await _context.Releases.ToListAsync();
        }

        //Read: show what changed in a release so the manager can check it before approving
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

        //Update
        public async Task<IActionResult> OnPostApproveAsync(int id) { 
            var Release = await _context.Releases.FindAsync(id);
            if (Release == null)
                return NotFound();
            else if(Release.ApprovalStatus == "Approved")
                return RedirectToPage("/Approval");
            RecordHistory(Release);
            Release.ApprovalStatus = "Approved";
            Release.ApprovalDate = DateTime.Now;
            await _context.SaveChangesAsync();
            return RedirectToPage("/Approval");
        }
        public async Task<IActionResult> OnPostRejectAsync(int id)
        {
            var Release = await _context.Releases.FindAsync(id);
            if (Release == null)
                return NotFound();
            else if (Release.ApprovalStatus == "Rejected")
                return RedirectToPage("/Approval");
            RecordHistory(Release);
            Release.ApprovalStatus = "Rejected";
            if (Release.DeploymentStatus == "Deployed")
                Release.DeploymentStatus = "Not Deployed";
            Release.ApprovalDate = DateTime.Now;
            await _context.SaveChangesAsync();
            return RedirectToPage("/Approval");
        }
        public async Task<IActionResult> OnPostDeployAsync(int id) {
            var Release = await _context.Releases.FindAsync(id);
            if (Release == null)
                return NotFound();
            else if(Release.DeploymentStatus == "Deployed")
               return RedirectToPage("/Approval");
            RecordHistory(Release);
            Release.DeploymentStatus = "Deployed";
            await _context.SaveChangesAsync();
            return RedirectToPage("/Approval");
        }

    }
}
