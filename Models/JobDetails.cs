namespace PavingServiceManagement.Models;

// The detail view combines saved job data with a temporary weather result.
public record JobDetails(Job Job, string Zip, Forecast? Forecast, string? WeatherMessage);
public record Forecast(string Location, DateTime RetrievedUtc, List<ForecastDay> Days);
public record ForecastDay(DateOnly Date, double Low, double High, int? Precipitation);
