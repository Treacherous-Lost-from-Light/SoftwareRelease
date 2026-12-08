using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.EntityFrameworkCore;
using SoftwareReleaseVersion.Data;
using SoftwareReleaseVersion.Models;

namespace SoftwareReleaseVersion.Pages
{
    public class ApprovalModel : PageModel
    {
        private readonly AppDbContext _context;

        public List<Release> Releases { get; set; } = new();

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
                ChangedAt = DateTime.Now
            });
        }

        public async Task OnGetAsync(){
            Releases = await _context.Releases.ToListAsync();
        }
        public async Task<IActionResult> OnPostApproveAsync(int id) { 
            var Release = await _context.Releases.FindAsync(id);
            if (Release == null){
                return NotFound();
            }
            RecordHistory(Release);
            Release.ApprovalStatus = "Approved";
            Release.ApprovalDate = DateTime.Now;
            await _context.SaveChangesAsync();
            return RedirectToPage("/Approval");
        }

    }
}
