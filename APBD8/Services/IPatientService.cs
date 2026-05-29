using APBD8.DTOs;

namespace APBD8.Services;

public interface IPatientService
{
    Task<IEnumerable<GetPatientDto>> GetAllAsync(string? search, CancellationToken ct);
    Task<BedAssignmentDto> AssignBedAsync(int patientId, CreateBedAssigmentDto dto, CancellationToken ct);
}