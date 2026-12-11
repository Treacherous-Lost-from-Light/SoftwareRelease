using SoftwareReleaseVersion.Models;

namespace SoftwareReleaseVersion.ViewModels
{
    // One field that changed, e.g. Version: 1.0.0 -> 1.1.0
    public class FieldChange
    {
        public string Field { get; set; } = string.Empty;
        public string OldValue { get; set; } = string.Empty;
        public string NewValue { get; set; } = string.Empty;
    }

    // One saved change to a release (one history record), with the fields it changed
    public class ChangeEntry
    {
        public DateTime ChangedAt { get; set; }
        public List<FieldChange> Changes { get; set; } = new();
    }

    // Builds the "what changed" information the release manager sees before approving.
    // It only reads Releases and ReleaseHistories, so it does not change any data.
    public static class ReleaseChangeTracker
    {
        // The values of a release at one point in time
        private class Snapshot
        {
            public string Version = string.Empty;
            public string Description = string.Empty;
            public string Status = string.Empty;
            public DateTime ReleaseDate;
            public string ApprovalStatus = string.Empty;
            public string DeploymentStatus = string.Empty;
            public DateTime ChangedAt;
        }

        private static Snapshot FromHistory(ReleaseHistory h) => new()
        {
            Version = h.Version,
            Description = h.Description,
            Status = h.Status,
            ReleaseDate = h.ReleaseDate,
            ApprovalStatus = h.ApprovalStatus,
            DeploymentStatus = h.DeploymentStatus,
            ChangedAt = h.ChangedAt
        };

        private static Snapshot FromRelease(Release r) => new()
        {
            Version = r.Version,
            Description = r.Description,
            Status = r.Status,
            ReleaseDate = r.ReleaseDate,
            ApprovalStatus = r.ApprovalStatus,
            DeploymentStatus = r.DeploymentStatus
        };

        private static List<FieldChange> Compare(Snapshot before, Snapshot after)
        {
            var changes = new List<FieldChange>();

            void Add(string field, string oldValue, string newValue)
            {
                if (oldValue != newValue)
                    changes.Add(new FieldChange { Field = field, OldValue = oldValue, NewValue = newValue });
            }

            Add("Version", before.Version, after.Version);
            Add("Description", before.Description, after.Description);
            Add("Status", before.Status, after.Status);
            Add("Release Date", before.ReleaseDate.ToString("MMM dd, yyyy"), after.ReleaseDate.ToString("MMM dd, yyyy"));
            Add("Approval Status", before.ApprovalStatus, after.ApprovalStatus);
            Add("Deployment", before.DeploymentStatus, after.DeploymentStatus);

            return changes;
        }

        // Every history record stores the values BEFORE a change, so the states of a
        // release in order are: history 1, history 2, ..., current release.
        private static List<Snapshot> States(Release release, IEnumerable<ReleaseHistory> histories)
        {
            var states = histories
                .OrderBy(h => h.ChangedAt)
                .ThenBy(h => h.Id)
                .Select(FromHistory)
                .ToList();
            states.Add(FromRelease(release));
            return states;
        }

        // Full change log, newest first. Saves that changed nothing are skipped.
        public static List<ChangeEntry> GetChangeLog(Release release, IEnumerable<ReleaseHistory> histories)
        {
            var states = States(release, histories);
            var log = new List<ChangeEntry>();

            for (int i = 0; i < states.Count - 1; i++)
            {
                var changes = Compare(states[i], states[i + 1]);
                if (changes.Any())
                    log.Add(new ChangeEntry { ChangedAt = states[i].ChangedAt, Changes = changes });
            }

            log.Reverse();
            return log;
        }

        // Gets the changes associated with each individual history record.
        public static Dictionary<int, List<FieldChange>> GetChangesByHistory(
            Release release,
            IEnumerable<ReleaseHistory> histories)
        {
            var orderedHistories = histories
                .OrderBy(h => h.ChangedAt)
                .ThenBy(h => h.Id)
                .ToList();

            var states = States(release, orderedHistories);

            var result = new Dictionary<int, List<FieldChange>>();

            for (int i = 0; i < orderedHistories.Count; i++)
            {
                result[orderedHistories[i].Id] =
                    Compare(states[i], states[i + 1]);
            }

            return result;
        }


        // Summary of what is different now compared with right after the last approve/reject.
        // If the release was never reviewed, compares with how it was first registered.
        // lastReviewedAt is null when the release has never been approved or rejected.
        public static List<FieldChange> GetChangesSinceLastReview(
            Release release, IEnumerable<ReleaseHistory> histories, out DateTime? lastReviewedAt)
        {
            var states = States(release, histories);
            int baseline = 0;
            lastReviewedAt = null;

            for (int i = 0; i < states.Count - 1; i++)
            {
                bool reviewed =
                    states[i].ApprovalStatus != states[i + 1].ApprovalStatus &&
                    (states[i + 1].ApprovalStatus == "Approved" || states[i + 1].ApprovalStatus == "Rejected");

                if (reviewed)
                {
                    baseline = i + 1;
                    lastReviewedAt = states[i].ChangedAt;
                }
            }

            return Compare(states[baseline], states[^1]);
        }
    }
}
