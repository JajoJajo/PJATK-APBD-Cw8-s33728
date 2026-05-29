using APBD8.Data;
using APBD8.DTOs;
using APBD8.Exceptions;
using APBD8.Models;
using Microsoft.EntityFrameworkCore;

namespace APBD8.Services;

public class PatientService(HospitalContext ctx) : IPatientService
{
    public async Task<IEnumerable<GetPatientDto>> GetAllAsync(string? search, CancellationToken ct)
    {
        var query = ctx.Patients
            .Include(p => p.Admissions).ThenInclude(a => a.Ward)
            .Include(p => p.BedAssignments).ThenInclude(ba => ba.Bed).ThenInclude(b => b.BedType)
            .Include(p => p.BedAssignments).ThenInclude(ba => ba.Bed).ThenInclude(b => b.Room).ThenInclude(r => r.Ward)
            .AsQueryable();

        if (!string.IsNullOrWhiteSpace(search))
            query = query.Where(p =>
                EF.Functions.Like(p.FirstName, $"%{search}%") ||
                EF.Functions.Like(p.LastName, $"%{search}%"));

        return await query.Select(p => new GetPatientDto
        {
            Pesel = p.Pesel,
            FirstName = p.FirstName,
            LastName = p.LastName,
            Age = p.Age,
            Sex = p.Sex ? "Male" : "Female",
            Admissions = p.Admissions.Select(a => new AdmissionDto
            {
                Id = a.Id,
                AdmissionDate = a.AdmissionDate,
                DischargeDate = a.DischargeDate,
                Ward = new WardDto
                {
                    Id = a.Ward.Id,
                    Name = a.Ward.Name,
                    Description = a.Ward.Description
                }
            }).ToList(),
            BedAssignments = p.BedAssignments.Select(ba => new BedAssignmentDto
            {
                Id = ba.Id,
                From = ba.From,
                To = ba.To,
                Bed = new BedDto
                {
                    Id = ba.Bed.Id,
                    BedType = new BedTypeDto
                    {
                        Id = ba.Bed.BedType.Id,
                        Name = ba.Bed.BedType.Name,
                        Description = ba.Bed.BedType.Description
                    },
                    Room = new RoomDto
                    {
                        Id = ba.Bed.Room.Id,
                        HasTv = ba.Bed.Room.HasTv,
                        Ward = new WardDto
                        {
                            Id = ba.Bed.Room.Ward.Id,
                            Name = ba.Bed.Room.Ward.Name,
                            Description = ba.Bed.Room.Ward.Description
                        }
                    }
                }
            }).ToList()
        }).ToListAsync(ct);
    }

    public async Task<BedAssignmentDto> AssignBedAsync(int patientId, CreateBedAssigmentDto dto, CancellationToken ct)
    {
        var patient = await ctx.Patients.FindAsync([patientId.ToString()], ct)
            ?? throw new NotFoundException($"Patient with id {patientId} not found.");
        
        var ward = await ctx.Wards.FirstOrDefaultAsync(w => w.Name == dto.Ward, ct)
            ?? throw new NotFoundException($"Ward '{dto.Ward}' not found.");
        
        var bedType = await ctx.BedTypes.FirstOrDefaultAsync(bt => bt.Name == dto.BedType, ct)
            ?? throw new NotFoundException($"Bed type '{dto.BedType}' not found.");

        var toDate = dto.To ?? DateTime.MaxValue;
        
        var availableBed = await ctx.Beds
            .Include(b => b.Room)
            .Include(b => b.BedAssignments)
            .Where(b =>
                b.BedTypeId == bedType.Id &&
                b.Room.WardId == ward.Id &&
                !b.BedAssignments.Any(ba =>
                    ba.From < toDate &&
                    (ba.To == null || ba.To > dto.From)))
            .FirstOrDefaultAsync(ct)
            ?? throw new NotFoundException(
                $"No available bed of type '{dto.BedType}' in ward '{dto.Ward}' for the requested period.");

        var assignment = new BedAssignment
        {
            PatientPesel = patient.Pesel,
            BedId = availableBed.Id,
            From = dto.From,
            To = dto.To
        };

        ctx.BedAssignments.Add(assignment);
        await ctx.SaveChangesAsync(ct);
        await ctx.Entry(assignment).Reference(a => a.Bed).LoadAsync(ct);
        await ctx.Entry(availableBed).Reference(b => b.BedType).LoadAsync(ct);
        await ctx.Entry(availableBed).Reference(b => b.Room).LoadAsync(ct);
        await ctx.Entry(availableBed.Room).Reference(r => r.Ward).LoadAsync(ct);

        return new BedAssignmentDto
        {
            Id = assignment.Id,
            From = assignment.From,
            To = assignment.To,
            Bed = new BedDto
            {
                Id = availableBed.Id,
                BedType = new BedTypeDto
                {
                    Id = bedType.Id,
                    Name = bedType.Name,
                    Description = bedType.Description
                },
                Room = new RoomDto
                {
                    Id = availableBed.Room.Id,
                    HasTv = availableBed.Room.HasTv,
                    Ward = new WardDto
                    {
                        Id = ward.Id,
                        Name = ward.Name,
                        Description = ward.Description
                    }
                }
            }
        };
    }
}