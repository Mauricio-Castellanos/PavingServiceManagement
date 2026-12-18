namespace PavingServiceManagement.Models;

// The saved record adds fields controlled by the server to the form fields.
// A guest has no CustomerId. An unscheduled request has no linked Job yet.
public class ServiceRequest : ServiceRequestInput
{
    public int Id { get; set; }
    public string? CustomerId { get; set; }
    public string Status { get; set; } = "New";
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
    public Job? Job { get; set; }
}
