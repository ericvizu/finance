namespace Finance.Features.Summary;

public interface IProjectionService
{
    Task<ProjectionResponse> GetAsync(Guid userId, int months);
}
