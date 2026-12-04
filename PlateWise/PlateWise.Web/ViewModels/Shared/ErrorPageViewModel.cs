namespace PlateWise.Web.ViewModels.Shared
{
    public class ErrorPageViewModel
    {
        public int StatusCode { get; set; }

        public string RequestId { get; set; } = string.Empty;

        public string Title => StatusCode switch
        {
            400 => "Bad request",
            401 => "Please log in",
            403 => "Access denied",
            _ => "Something went wrong"
        };

        public string Message => StatusCode switch
        {
            400 => "The request could not be understood. Please check it and try again.",
            401 => "You need to log in to see this page.",
            403 => "You don't have permission to view this page.",
            _ => "An unexpected problem occurred. Please try again in a moment."
        };
    }
}
