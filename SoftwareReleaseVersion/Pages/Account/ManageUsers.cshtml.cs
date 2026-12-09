using Microsoft.AspNetCore.Authorization;
using Microsoft.EntityFrameworkCore;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;


namespace SoftwareReleaseVersion.Pages.Account
{
    [Authorize(Roles = "Administrator")]
    public class ManageUsersModel : PageModel {
        private readonly UserManager<IdentityUser> _userManager;
        private readonly RoleManager<IdentityRole> _roleManager;
        public ManageUsersModel(
            UserManager<IdentityUser> userManager, 
            RoleManager<IdentityRole> roleManager) 
        {
            _userManager = userManager;
            _roleManager = roleManager;
        }
        [BindProperty]
        public string Email { get; set; } = "";

        [BindProperty]
        public string Password { get; set; } = "";

        [BindProperty]
        public string SelectedRole { get; set; } = "";

        public List<string> Roles { get; set; } = new();
        public string SuccessMessage { get; set; } = "";
        private async Task LoadRolesAsync(){
            Roles = await _roleManager.Roles
                .Select(r => r.Name!)
                .ToListAsync();
        }
        public async Task OnGetAsync(){
            await LoadRolesAsync();
        }
        public async Task<IActionResult> OnPostAsync() {
            await LoadRolesAsync();

            if (string.IsNullOrWhiteSpace(Email) ||
               string.IsNullOrWhiteSpace(Password) ||
               string.IsNullOrWhiteSpace(SelectedRole)) {
                ModelState.AddModelError("", "All fields are required.");
            }
            if (!Roles.Contains(SelectedRole)){
                ModelState.AddModelError("", "Invalid role selected.");
                return Page();
            }

            var user = new IdentityUser{
                UserName = Email,
                Email = Email,
                EmailConfirmed = true
            };
            var result = await _userManager.CreateAsync(user, Password);

            if (!result.Succeeded){
                foreach (var error in result.Errors){
                    ModelState.AddModelError("", error.Description);
                }
                return Page();
            }
            var roleResult = await _userManager.AddToRoleAsync(
                user, SelectedRole
            );
            if (!roleResult.Succeeded)
            {
                await _userManager.DeleteAsync(user);

                foreach (var error in roleResult.Errors)
                {
                    ModelState.AddModelError("", error.Description);
                }
                return Page();
            }

            Email = "";
            Password = "";
            SelectedRole = "";

            SuccessMessage = "Account created successfully!";

            return Page();
        }
    }
}
