using Microsoft.AspNetCore.Mvc;
using zad11.DTO;
using zad11.Services;

namespace zad11.Controllers;

[Route("api/[controller]")]
[ApiController]
public class PatientsController : Controller
{
    private readonly IPatientsService _patientsService;
    
    public PatientsController(IPatientsService patientsService)
    {
        _patientsService = patientsService;
    }

    [HttpGet]
    public async Task<IActionResult> GetPatients([FromQuery] string? search)
    {
        var patients = await _patientsService.GetPatientsAsync(search);
        return Ok(patients);
    }
    
    [HttpPost("{pesel}/bedassignments")]
    public async Task<IActionResult> AssignBed(string pesel, [FromBody] BedPostDTO request) 
    {
        var result = await _patientsService.AddBedAsync(pesel, request);

        if (!result.IsSuccess)
        {
            return NotFound(result.ErrorMessage);
        }

        return StatusCode(StatusCodes.Status201Created);
    }
}

