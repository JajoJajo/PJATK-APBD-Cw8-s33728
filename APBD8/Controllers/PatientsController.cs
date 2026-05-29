using APBD8.DTOs;
using APBD8.Exceptions;
using APBD8.Services;
using Microsoft.AspNetCore.Mvc;

namespace APBD8.Controllers;

[ApiController]
[Route("api/patients")]
public class PatientsController(IPatientService patientService) : ControllerBase
{
    [HttpGet]
    public async Task<IActionResult> GetAll(
        [FromQuery] string? search,
        CancellationToken cancellationToken)
    {
        var result = await patientService.GetAllAsync(search, cancellationToken);
        return Ok(result);
        
    }

    [HttpPost("{id}/bedassignments")]
    public async Task<IActionResult> AssignBed(
        [FromRoute] int id,
        [FromBody] CreateBedAssigmentDto dto,
        CancellationToken cancellationToken)
    {
        try
        {
            var result = await patientService.AssignBedAsync(id, dto, cancellationToken);
            return CreatedAtAction(nameof(GetAll), result);
        }
        catch (NotFoundException e)
        {
            return NotFound(new { error = e.Message });
        }
    }
}