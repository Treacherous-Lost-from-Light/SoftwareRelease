using System.ComponentModel.DataAnnotations;

namespace SoftwareReleaseVersion.Models
    {
        public class Release
        {
            public int Id { get; set; }
            [Required]
            [StringLength(100)]
            public string ProjectName { get; set; } = string.Empty;
            [Required]
            public string Version { get; set; } = string.Empty;
            [Required]
            public string Description { get; set; } = string.Empty;

            public string Status { get; set; } = "In Development";

            public DateTime ReleaseDate { get; set; } = DateTime.Today;

            //For approval
            public string ApprovalStatus { get; set; } = "Not Requested";
            public DateTime? ApprovalDate { get; set; }
            public string ApprovedBy { get; set; } = string.Empty;

            public string DeploymentStatus { get; set; } = "Not Deployed";
            public string DeployedBy { get; set; } = string.Empty;

            public List<ReleaseHistory> ReleaseHistories { get; set; } = new();
  
    }
}
