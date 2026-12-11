namespace SoftwareReleaseVersion.Models
{
    public class DeploymentHistory
    {
        public int Id { get; set; } 
        public int ReleaseId { get; set; }
        public string ProjectName { get; set; } = string.Empty;
        public string Version { get; set; } = string.Empty;
        public string ActionType { get; set; } = string.Empty;
        public string? Comment { get; set; }
        public string ChangedBy { get; set; } = string.Empty;
        public DateTime ChangedAt { get; set; } = DateTime.Now;
    }
}