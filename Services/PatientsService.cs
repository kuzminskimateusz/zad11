using Microsoft.EntityFrameworkCore;
using zad11.Models;
using zad11.DTO;
using zad11.Services;

namespace zad11.Services
{
    public class PatientsService : IPatientsService
    {
        private readonly HospitalDbContext _context;
        private IPatientsService _patientsServiceImplementation;

        public PatientsService(HospitalDbContext context)
        {
            _context = context;
        }

        public async Task<List<PatientDTO>> GetPatientsAsync(string? search)
        {
            var query = _context.Patients.AsQueryable();
            if (!string.IsNullOrWhiteSpace(search))
            {
                string searchPattern = $"%{search}%";
                query = query.Where(p => 
                    EF.Functions.Like(p.FirstName, searchPattern) || 
                    EF.Functions.Like(p.LastName, searchPattern));
            }
            return await query
                .Select(p => new PatientDTO
                {
                    Pesel = p.Pesel,
                    FirstName = p.FirstName,
                    LastName = p.LastName,
                    Age = p.Age,
                    Sex = p.Sex ? "Male" : "Female", 
                    Admissions = p.Admissions.Select(a => new AdmissionDTO
                    {
                        Id = a.Id,
                        AdmissionDate = a.AdmissionDate,
                        DischargeDate = a.DischargeDate,
                        Ward = new WardDTO
                        {
                            Id = a.Ward.Id,
                            Name = a.Ward.Name,
                            Description = a.Ward.Description
                        }
                    }).ToList(),
                    BedAssignments = p.BedAssignments.Select(ba => new BedAssignmentDTO
                    {
                        Id = ba.Id,
                        From = ba.From,
                        To = ba.To,
                        Bed = new BedDTO
                        {
                            Id = ba.Bed.Id,
                            BedType = new BedTypeDTO
                            {
                                Id = ba.Bed.BedType.Id,
                                Name = ba.Bed.BedType.Name,
                                Description = ba.Bed.BedType.Description
                            },
                            Room = new RoomDTO
                            {
                                Id = ba.Bed.Room.Id,
                                HasTv = ba.Bed.Room.HasTv,
                                Ward = new WardDTO
                                {
                                    Id = ba.Bed.Room.Ward.Id,
                                    Name = ba.Bed.Room.Ward.Name,
                                    Description = ba.Bed.Room.Ward.Description
                                }
                            }
                        }
                    }).ToList()
                })
                .ToListAsync();
        }

        public async Task<(bool IsSuccess, string ErrorMessage)> AddBedAsync(string pesel, BedPostDTO request)
        {
            var patientExists = await _context.Patients.AnyAsync(p => p.Pesel == pesel);
            if (!patientExists)
            {
                return (false, $"Pacjent o numerze PESEL '{pesel}' nie istnieje w systemie.");
            }

            var availableBed = await _context.Beds
                .Include(b => b.Room)
                    .ThenInclude(r => r.Ward)
                .Include(b => b.BedType)
                .Where(b => b.Room.Ward.Name == request.Ward && b.BedType.Name == request.BedType)
                .Where(b => !b.BedAssignments.Any(ba =>
                    ba.From < (request.To ?? DateTime.MaxValue) && 
                    (ba.To == null || ba.To > request.From)
                ))
                .FirstOrDefaultAsync();

            if (availableBed == null)
            {
                return (false, $"Brak wolnych łóżek typu '{request.BedType}' na oddziale '{request.Ward}' we wskazanym przedziale czasowym.");
            }

            var newAssignment = new BedAssignment
            {
                PatientPesel = pesel,
                BedId = availableBed.Id,
                From = request.From,
                To = request.To
            };

            _context.BedAssignments.Add(newAssignment);
            await _context.SaveChangesAsync();

            return (true, string.Empty);
        }
    }
}