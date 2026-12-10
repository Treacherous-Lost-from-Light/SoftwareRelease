using System.ComponentModel.DataAnnotations;

namespace SoftwareReleaseVersion.ViewModels
{
    public class ReleaseInputModels{
        [Required(ErrorMessage = "Project name is required.")]
        [StringLength(100)]
        public string ProjectName { get; set; } = string.Empty;
        [Required]
        public string Version { get; set; } = string.Empty;
        [Required]
        public string Description { get; set; } = string.Empty;
        public DateTime ReleaseDate { get; set; } = DateTime.Now;
        [Required]
        public string Status { get; set; } = "Pending";
    }
}
