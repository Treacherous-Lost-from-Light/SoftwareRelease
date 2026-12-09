using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;

namespace SoftwareReleaseVersion.Pages.Account
{
    public class LoginModel : PageModel
    {
        [BindProperty]
        public string Email { get; set; } = "";

        [BindProperty]
        public string Password { get; set; } = "";

        [BindProperty]
        public bool RememberMe { get; set; }

        public string ErrorMessage { get; set; } = "";

        private readonly SignInManager<IdentityUser> _signInManager;
        public LoginModel(SignInManager<IdentityUser> signInManager){
            _signInManager = signInManager;
        }

        public void OnGet(){
        }

        public async Task<IActionResult> OnPostAsync() {

            var result = await _signInManager.PasswordSignInAsync(
                Email,
                Password,
                RememberMe,
                lockoutOnFailure: false
                );

            if (result.Succeeded)
                return RedirectToPage("../Release");
            ErrorMessage = "Invalid login attempt.";
            return Page();
        }
    }
}
