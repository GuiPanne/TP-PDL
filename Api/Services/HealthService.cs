namespace LaTournante.Api.Services;

public class HealthService : IHealthService
{
    public string GetStatus() => "Healthy";
}
