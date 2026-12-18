using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Identity;
namespace PavingServiceManagement.Models;

// A job links a single service request to the employee doing the work.
// The customer sees the schedule and estimate. Internal notes stay on staff pages.
public class Job
{
    public int Id { get; set; }
    public int ServiceRequestId { get; set; }
    public ServiceRequest Request { get; set; } = null!;
    public string EmployeeId { get; set; } = "";
    public IdentityUser Employee { get; set; } = null!;
    public DateTime ScheduledDate { get; set; }
    public decimal EstimatedCost { get; set; }
    public string Status { get; set; } = "Scheduled";
    public string? Notes { get; set; }
    public DateTime UpdatedAt { get; set; } = DateTime.UtcNow;
    public string UpdatedBy { get; set; } = "";
}

// Scheduling and progress use separate forms so a progress update cannot
// accidentally change the price or assign a different employee.
public class JobInput
{
    [Required, Display(Name = "Assigned employee")]
    public string EmployeeId { get; set; } = "";
    [Required, DataType(DataType.Date), Display(Name = "Scheduled date")]
    public DateTime? ScheduledDate { get; set; } = DateTime.Today.AddDays(1);
    [Range(0, 1000000), Display(Name = "Estimated cost ($)")]
    public decimal EstimatedCost { get; set; }
}

public class JobProgressInput
{
    [Required]
    public string Status { get; set; } = "Scheduled";
    [StringLength(2000), Display(Name = "Internal notes")]
    public string? Notes { get; set; }
}
