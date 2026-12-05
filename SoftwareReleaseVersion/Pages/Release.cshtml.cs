using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.EntityFrameworkCore;
using System.Threading.Tasks;
using SoftwareReleaseVersion.Data;
using SoftwareReleaseVersion.Models;

namespace SoftwareReleaseVersion.Pages
{
    public class ReleaseModel : PageModel
    {
        private readonly AppDbContext _context;

        [BindProperty]
        public Release Release { get; set; } = new();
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

        //Create
        public async Task<IActionResult> OnPostAsync() {
            if (!ModelState.IsValid)
            return RedirectToPage("/Release");

            _context.Releases.Add(Release);

            await _context.SaveChangesAsync();  
            return RedirectToPage("/Release");
        }
        //Read
        public async Task OnGetAsync()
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

        
        //Update
        public async Task<IActionResult> OnPostUpdateStatusAsync(int id, string status)
        {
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
            var release = await _context.Releases.FindAsync(id);

            if(release == null)
                return NotFound();

            _context.Releases.Remove(release);  

            await _context.SaveChangesAsync();
            return RedirectToPage("/Release");
        }
    }
}
