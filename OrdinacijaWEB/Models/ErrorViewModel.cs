namespace OrdinacijaWEB.Models
{
    public class ErrorViewModel
    {
        public string? RequestId { get; set; }
        public bool ShowRequestId => !string.IsNullOrEmpty(RequestId);

        public int StatusCode { get; set; } = 500;
        public string Title { get; set; } = "Something went wrong";
        public string Message { get; set; } = "An unexpected error occurred. Please try again.";
        public string Icon { get; set; } = "bi-exclamation-octagon";
        public string Tone { get; set; } = "danger";  
        public bool CanRetry { get; set; }
        public string? TechnicalDetails { get; set; }  
    }
}