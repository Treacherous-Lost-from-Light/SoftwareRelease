using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.EntityFrameworkCore;
using Microsoft.AspNetCore.Authorization;
using SoftwareReleaseVersion.Data;
using SoftwareReleaseVersion.Models;
using SoftwareReleaseVersion.ViewModels;
//FINAL FINAL
namespace SoftwareReleaseVersion.Pages
{
    [Authorize(Roles = "Administrator, Developer, ReleaseManager")]
    public class ReleaseModel : PageModel
    {
        private readonly AppDbContext _context;

        [BindProperty]
        public ReleaseInputModels Input { get; set; } = new();
        public int? EditingReleaseId { get; set; }
        public List<Release> Releases { get; set; } = new();
        [BindProperty(SupportsGet = true)]
        public string? SearchTerm { get; set; } 

        [BindProperty(SupportsGet = true)]
        public string? SearchHistory { get; set; }
        public int? SelectedReleaseId { get; set; }
        public Dictionary<int, List<FieldChange>> HistoryChanges { get; set; } = new();

        public List<ReleaseHistory> ReleaseHistories { get; set; } = new();
        public ReleaseModel(AppDbContext context)
        {
            _context = context;
        }

        //Records the changes made to a release
        // and saves them to the ReleaseHistories table
        public void RecordHistory(Release release, string actionType, string? comment = null){
            _context.ReleaseHistories.Add(new ReleaseHistory
            {
                ReleaseId = release.Id,
                ProjectName = release.ProjectName,
                Version = release.Version,
                Description = release.Description,
                Status = release.Status,
                ReleaseDate = release.ReleaseDate,

                ChangedAt = DateTime.Now,
                ApprovalStatus = release.ApprovalStatus,
                ApprovalDate = release.ApprovalDate,
                DeploymentStatus = release.DeploymentStatus,

                ActionType = actionType,
                Comment = comment,
                ChangedBy = User.Identity?.Name ?? "Unknown"
            });
        }

        //CREATE
        //Default post method.
        //Creates a new release and saves it to the database.
        public async Task<IActionResult> OnPostAsync() {

            if (!User.IsInRole("Administrator") && 
                !User.IsInRole("Developer"))
                return Forbid();

            if (!ModelState.IsValid){
                await LoadReleasesAsync();
                return Page();
            }

            var release = new Release{
                Version = Input.Version,
                Description = Input.Description,
                ReleaseDate = Input.ReleaseDate,
                ProjectName = Input.ProjectName
            };

            _context.Releases.Add(release);

            await _context.SaveChangesAsync();  
            return RedirectToPage("/Release");
        }

        //READ
        //Read data from the database then convert it to list.
        public async Task LoadReleasesAsync()
        {
            IQueryable<Release> query = _context.Releases;

            if (!string.IsNullOrEmpty(SearchTerm))
            {
                query = query.Where(r => 
                r.Version.Contains(SearchTerm) ||
                r.Description.Contains(SearchTerm) ||
                r.ProjectName.Contains(SearchTerm)
                );
            }
            Releases = await query.ToListAsync();
        }
        //Default Get method.
        //Forwarding method to load the releases from the database.
        public async Task OnGetAsync()
        {
            await LoadReleasesAsync();
        }

        //Load the release history of a specific release
        // and convert it to list.
        public async Task<IActionResult> OnGetHistoryAsync(int id) {

            var release = await _context.Releases.FindAsync(id);
            if (release == null)
                return NotFound();

            SelectedReleaseId = id;
            Releases = await _context.Releases.ToListAsync();

            IQueryable<ReleaseHistory> query = _context.ReleaseHistories;
            query = query.Where(rh => rh.ReleaseId == id);

            if (!string.IsNullOrEmpty(SearchHistory))
            {
                query = query.Where(rh =>
                    rh.Version.Contains(SearchHistory) ||
                    rh.Description.Contains(SearchHistory) ||
                    rh.ActionType.Contains(SearchHistory) ||
                    (rh.Comment != null && rh.Comment.Contains(SearchHistory)) ||
                    rh.ChangedBy.Contains(SearchHistory));
            }

            query = query.OrderByDescending(rh => rh.ChangedAt);

            ReleaseHistories = await query
            .OrderByDescending(rh => rh.ChangedAt)
            .ThenByDescending(rh => rh.Id)
            .ToListAsync();

            HistoryChanges = ReleaseChangeTracker.GetChangesByHistory(
                release,
                ReleaseHistories);

            return Page();
        }


        //Reads the data of specific release
        //and populate the input model with it for editing.
        public async Task<IActionResult> OnGetEditAsync(int id) {
            if (!User.IsInRole("Administrator") &&
               !User.IsInRole("Developer"))
                return Forbid();
            var release = await _context.Releases.FindAsync(id);

            if (release == null)
                return NotFound();

            Input = new ReleaseInputModels
            {
                Version = release.Version,
                Description = release.Description,
                ReleaseDate = release.ReleaseDate,
                ProjectName = release.ProjectName
            };

            EditingReleaseId = id;

            await LoadReleasesAsync();
            return Page();
        }


        //UPDATE
        //Updates the data of a specific release
        //and saves it to the database.
        public async Task<IActionResult> OnPostEditAsync(int id) {
            if (!User.IsInRole("Administrator") &&
               !User.IsInRole("Developer"))
                return Forbid();
            if (!ModelState.IsValid){ 
              await LoadReleasesAsync(); 
              return Page(); 
            }
           
            var existingRelease = await _context.Releases.FindAsync(id);
            if (existingRelease == null)
                return NotFound();
            if (existingRelease.DeploymentStatus == "Deployed")
            {
                TempData["ActionError"] =
                    "A deployed release cannot be edited.";

                return RedirectToPage("/Release");
            }
            bool hasChanges =
                existingRelease.ProjectName != Input.ProjectName ||
                existingRelease.Version != Input.Version ||
                existingRelease.Description != Input.Description ||
                existingRelease.ReleaseDate != Input.ReleaseDate ||
                existingRelease.Status != Input.Status;

            if (hasChanges){
                RecordHistory(existingRelease, "Edited");
                existingRelease.ProjectName = Input.ProjectName.Trim();
                existingRelease.Version = Input.Version;
                existingRelease.Description = Input.Description;
                existingRelease.ReleaseDate = Input.ReleaseDate;
                existingRelease.Status = Input.Status;

                // Reset approval status if the release is modified.
                // The developer must request another review.
                ChangeApprovalStatusIntoNotRequested(existingRelease);
                await _context.SaveChangesAsync();
            }

            return RedirectToPage("/Release");
        }

        //Request approval for a release
        //and change its status to pending.
        public async Task<IActionResult> OnPostRequestApprovalAsync(int id)
        {
            if (!User.IsInRole("Developer"))
                return Forbid();

            var release = await _context.Releases.FindAsync(id);

            if (release == null)
                return NotFound();

            // Only allow requests for releases that haven't been submitted
            // or releases that were previously rejected.
            if (release.ApprovalStatus != "Not Requested" &&
                release.ApprovalStatus != "Rejected")
                return RedirectToPage("/Release");

            // Prevent changes to an already deployed release.
            if (release.DeploymentStatus == "Deployed")
                return RedirectToPage("/Release");

            RecordHistory(release, "Approval Requested");
            ChangeApprovalStatusIntoPending(release);

            await _context.SaveChangesAsync();

            return RedirectToPage("/Release");
        }
        //DELETE
        public async Task<IActionResult> OnPostDeleteReleaseAsync(int id) {
            if (!User.IsInRole("Administrator"))
                return Forbid();
            var release = await _context.Releases.FindAsync(id);

            if(release == null)
                return NotFound();

            _context.Releases.Remove(release);  

            await _context.SaveChangesAsync();
            return RedirectToPage("/Release");
        }

        //HELPERS
        private void ChangeApprovalStatusIntoPending(Release release)
        {
            release.ApprovalStatus = "Pending";
            release.ApprovalDate = null;
            release.ApprovedBy = string.Empty;
        }

        private void ChangeApprovalStatusIntoNotRequested(Release release){
            release.ApprovalStatus = "Not Requested";
            release.ApprovalDate = null;
            release.ApprovedBy = string.Empty;
        }
    }
}
