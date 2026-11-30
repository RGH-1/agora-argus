namespace Argus.Web.Models;

public class ErrorViewModel
{
    public string? RequestId { get; set; }


    /// <summary>Set for "not found" and similar answers; null for an unexpected error.</summary>
    public int? StatusCode { get; set; }

    public bool ShowRequestId => !string.IsNullOrEmpty(RequestId);
}
