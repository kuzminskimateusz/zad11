using zad11.DTO;

namespace zad11.Services;

public interface IPatientsService
{ 
    Task<List<PatientDTO>> GetPatientsAsync(string? search); 
    Task<(bool IsSuccess, string ErrorMessage)> AddBedAsync(string pesel, BedPostDTO request);
    
}