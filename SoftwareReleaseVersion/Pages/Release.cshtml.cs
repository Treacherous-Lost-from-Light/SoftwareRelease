using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.EntityFrameworkCore;
using Microsoft.AspNetCore.Authorization;
using SoftwareReleaseVersion.Data;
using SoftwareReleaseVersion.Models;
using SoftwareReleaseVersion.ViewModels;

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

        public List<ReleaseHistory> ReleaseHistories { get; set; } = new();
        public ReleaseModel(AppDbContext context)
        {
            _context = context;
        }

        public void RecordHistory(Release release){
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

        //Create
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
               
            };

            _context.Releases.Add(release);

            await _context.SaveChangesAsync();  
            return RedirectToPage("/Release");
        }
        //Read
        public async Task LoadReleasesAsync()
        {
            IQueryable<Release> query = _context.Releases;

            if (!string.IsNullOrEmpty(SearchTerm))
            {
                query = query.Where(r => r.Version.Contains(SearchTerm) ||
                r.Description.Contains(SearchTerm) 
                );
            }
            Releases = await query.ToListAsync();
        }
        public async Task OnGetAsync()
        {
            await LoadReleasesAsync();
        }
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
                rh.Description.Contains(SearchHistory));
            }

            ReleaseHistories = await query.ToListAsync();
            return Page();
        }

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
                ReleaseDate = release.ReleaseDate
            };

            EditingReleaseId = id;

            await LoadReleasesAsync();
            return Page();
        }


        //Update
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

            bool hasChanges =
                existingRelease.Version != Input.Version ||
                existingRelease.Description != Input.Description ||
                existingRelease.ReleaseDate != Input.ReleaseDate;

            if(hasChanges)
            {
                RecordHistory(existingRelease);
                existingRelease.Version = Input.Version;
                existingRelease.Description = Input.Description;
                existingRelease.ReleaseDate = Input.ReleaseDate;
                await _context.SaveChangesAsync();

            }

            return RedirectToPage("/Release");
        }
        public async Task<IActionResult> OnPostUpdateStatusAsync(int id, string status)
        {
            if (!User.IsInRole("Administrator") &&
               !User.IsInRole("Developer"))
                return Forbid();
            var release = await _context.Releases.FindAsync(id);

            if (release == null)
                return NotFound();
            else if (release.Status == status)
            return RedirectToPage("/Release");


            _context.ReleaseHistories.Add(new ReleaseHistory{
                ReleaseId = release.Id, 
                Version = release.Version, 
                Description = release.Description,
                Status = release.Status,
                ReleaseDate = release.ReleaseDate});

            release.Status = status;
            
            await _context.SaveChangesAsync();
            return RedirectToPage("/Release");
        }
        //Delete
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
    }
}
