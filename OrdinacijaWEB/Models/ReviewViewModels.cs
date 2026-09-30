using System.ComponentModel.DataAnnotations;

namespace OrdinacijaWEB.Models
{
    public class DoctorReviewViewModel
    {
        public int Id { get; set; }
        public int DoctorId { get; set; }
        public int Rating { get; set; }
        public string? ReviewText { get; set; }
        public bool IsAnonymous { get; set; }
        public string? AuthorName { get; set; }
        public DateTime CreatedAt { get; set; }
    }

    public class DoctorRatingSummaryViewModel
    {
        public int DoctorId { get; set; }
        public int ReviewCount { get; set; }
        public double AverageRating { get; set; }
        public Dictionary<int, int> Distribution { get; set; } = new() { [1] = 0, [2] = 0, [3] = 0, [4] = 0, [5] = 0 };
    }

    public class ReviewCreateViewModel
    {
        public int AppointmentId { get; set; }

        [Range(1, 5, ErrorMessage = "Please choose a rating from 1 to 5 stars.")]
        public int Rating { get; set; }

        [StringLength(1000, ErrorMessage = "Review cannot exceed 1000 characters.")]
        [Display(Name = "Your review (optional)")]
        public string? ReviewText { get; set; }

        [Display(Name = "Post anonymously")]
        public bool IsAnonymous { get; set; }

        public string? DoctorName { get; set; }
        public string? Specialty { get; set; }
        public DateTime AppointmentDate { get; set; }
    }

    public class DoctorRatingListItem
    {
        public Doctor Doctor { get; set; } = new();
        public DoctorRatingSummaryViewModel Summary { get; set; } = new();
    }

    public class DoctorReviewsPageViewModel
    {
        public Doctor Doctor { get; set; } = new();
        public DoctorRatingSummaryViewModel Summary { get; set; } = new();
        public List<DoctorReviewViewModel> Reviews { get; set; } = new();
    }
}