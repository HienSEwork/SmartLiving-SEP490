using System.Net.Mail;
using AutoMapper;
using SmartLiving.BLL.Constants;
using SmartLiving.BLL.DTOs.Maintenance;
using SmartLiving.BLL.DTOs.Technicians;
using SmartLiving.BLL.Exceptions;
using SmartLiving.BLL.Services.Interfaces;
using SmartLiving.DAL.Models;
using SmartLiving.DAL.Repositories.Interfaces;

namespace SmartLiving.BLL.Services.Implementations;

/// <summary>FE-14 Technician Management (UC-51, UC-65 … UC-69).</summary>
public sealed class TechnicianService(
    ITechnicianRepository technicianRepository,
    IMaintenanceAssignmentRepository assignmentRepository,
    IMaintenanceTaskRepository taskRepository,
    IUserRepository userRepository,
    IUnitOfWork unitOfWork,
    IMapper mapper,
    TimeProvider clock) : ITechnicianService
{
    // Messages from Report 3 §5.3.
    private static string Msg02(string label) => $"The {label} field is required.";
    private const string Msg03 = "Invalid input. Please check again.";
    private const string Msg04 = "This record already exists.";

    private DateTime Now => clock.GetUtcNow().UtcDateTime;

    // ---------------------------------------------------------------- UC-51 View Available Technicians
    public async Task<IReadOnlyList<TechnicianResponse>> ListAvailableAsync(MaintenanceActor actor, string? specialty,
        CancellationToken cancellationToken)
    {
        var technicians = await technicianRepository.SearchAsync(new TechnicianFilter
        {
            OwnerId = actor.UserId,
            Specialty = string.IsNullOrWhiteSpace(specialty) ? null : specialty.Trim(),
            Status = ActiveStatus.Active,
            Availability = TechnicianAvailability.Available,
        }, cancellationToken);
        var result = await WithOpenTaskCountsAsync(technicians, cancellationToken);
        return result.OrderBy(t => t.OpenTaskCount).ThenBy(t => t.FullName, StringComparer.CurrentCulture).ToList();
    }

    // ---------------------------------------------------------------- UC-65 Add Technician
    public async Task<TechnicianDetailResponse> CreateAsync(MaintenanceActor actor, CreateTechnicianRequest request,
        CancellationToken cancellationToken)
    {
        var (fullName, phone, specialty) = ValidateInfo(request.FullName, request.Phone, request.Specialty);
        if (await technicianRepository.PhoneExistsAsync(actor.UserId, phone, null, cancellationToken))
        {
            throw new BusinessException(ErrorKind.Conflict, "MSG04", Msg04, "phone");
        }

        Guid? userId = null;
        if (!string.IsNullOrWhiteSpace(request.UserEmail))
        {
            userId = (await GetLinkableUserAsync(request.UserEmail, cancellationToken)).Id;
        }

        var technician = new Technician(Guid.NewGuid(), actor.UserId, userId, fullName, phone, specialty, Now);
        await technicianRepository.AddAsync(technician, cancellationToken);
        await unitOfWork.SaveChangesAsync(cancellationToken);
        return await GetAsync(actor, technician.Id, cancellationToken);
    }

    // ---------------------------------------------------------------- UC-66 View Technician List and Details
    public async Task<IReadOnlyList<TechnicianResponse>> ListAsync(MaintenanceActor actor, TechnicianQuery query,
        CancellationToken cancellationToken)
    {
        var technicians = await technicianRepository.SearchAsync(new TechnicianFilter
        {
            OwnerId = actor.Role == AppRoles.Admin ? null : actor.UserId,
            Search = string.IsNullOrWhiteSpace(query.Search) ? null : query.Search.Trim(),
            Specialty = string.IsNullOrWhiteSpace(query.Specialty) ? null : query.Specialty.Trim(),
            Status = OneOf(query.Status, [ActiveStatus.Active, ActiveStatus.Inactive], "status"),
            Availability = OneOf(query.Availability, TechnicianAvailability.All, "availability"),
        }, cancellationToken);
        return await WithOpenTaskCountsAsync(technicians, cancellationToken);
    }

    public async Task<TechnicianDetailResponse> GetAsync(MaintenanceActor actor, Guid id, CancellationToken cancellationToken)
    {
        var technician = await technicianRepository.FindAsync(t => t.Id == id, cancellationToken) is [var found, ..] ? found : null;
        if (technician is null || (actor.Role != AppRoles.Admin && technician.OwnerId != actor.UserId))
        {
            throw BusinessException.NotFound("technician");
        }
        var open = await taskRepository.ListForTechnicianAsync(technician.Id, DateTime.MaxValue, cancellationToken);
        var response = mapper.Map<TechnicianResponse>(technician) with { OpenTaskCount = open.Count };
        return new TechnicianDetailResponse(response, mapper.Map<List<MaintenanceTaskSummaryResponse>>(open));
    }

    // ---------------------------------------------------------------- UC-67 Update Technician Information
    public async Task<TechnicianDetailResponse> UpdateAsync(MaintenanceActor actor, Guid id, UpdateTechnicianRequest request,
        CancellationToken cancellationToken)
    {
        var technician = await GetOwnedAsync(actor, id, cancellationToken);
        var (fullName, phone, specialty) = ValidateInfo(request.FullName, request.Phone, request.Specialty);
        if (await technicianRepository.PhoneExistsAsync(actor.UserId, phone, technician.Id, cancellationToken))
        {
            throw new BusinessException(ErrorKind.Conflict, "MSG04", Msg04, "phone");
        }

        technician.UpdateInfo(fullName, phone, specialty, Now);
        await unitOfWork.SaveChangesAsync(cancellationToken);
        return await GetAsync(actor, id, cancellationToken);
    }

    // ---------------------------------------------------------------- UC-68 Update Technician Availability
    public async Task<TechnicianResponse> GetMyProfileAsync(MaintenanceActor actor, CancellationToken cancellationToken)
    {
        var technician = await technicianRepository.GetByUserIdAsync(actor.UserId, cancellationToken)
                         ?? throw BusinessException.NotFound("technician profile");
        var open = await assignmentRepository.CountOpenByTechnicianAsync([technician.Id], cancellationToken);
        return mapper.Map<TechnicianResponse>(technician) with { OpenTaskCount = open.GetValueOrDefault(technician.Id) };
    }

    public async Task<TechnicianResponse> UpdateMyAvailabilityAsync(MaintenanceActor actor, UpdateAvailabilityRequest request,
        CancellationToken cancellationToken)
    {
        var availability = OneOf(request.Availability, TechnicianAvailability.All, "availability")
                           ?? throw new BusinessException(ErrorKind.Validation, "MSG02", Msg02("availability"), "availability");
        var technician = await technicianRepository.GetByUserIdAsync(actor.UserId, cancellationToken)
                         ?? throw BusinessException.NotFound("technician profile");

        // Only future assignments look at availability; tasks already assigned are left as they are.
        technician.SetAvailability(availability, Now);
        await unitOfWork.SaveChangesAsync(cancellationToken);
        var open = await assignmentRepository.CountOpenByTechnicianAsync([technician.Id], cancellationToken);
        return mapper.Map<TechnicianResponse>(technician) with { OpenTaskCount = open.GetValueOrDefault(technician.Id) };
    }

    // ---------------------------------------------------------------- UC-69 Activate or Deactivate Technician
    public async Task<TechnicianDetailResponse> ChangeStatusAsync(MaintenanceActor actor, Guid id,
        ChangeTechnicianStatusRequest request, CancellationToken cancellationToken)
    {
        var status = OneOf(request.Status, [ActiveStatus.Active, ActiveStatus.Inactive], "status")
                     ?? throw new BusinessException(ErrorKind.Validation, "MSG02", Msg02("status"), "status");
        var technician = await GetOwnedAsync(actor, id, cancellationToken);
        if (technician.Status == status)
        {
            throw new BusinessException(ErrorKind.Conflict, "INVALID_STATUS", $"The technician is already {status}.", "status");
        }

        if (status == ActiveStatus.Inactive)
        {
            // BR-32: work in progress must be completed, reassigned or cancelled first.
            if (await assignmentRepository.AnyAsync(a => a.TechnicianId == id && a.Status == AssignmentStatus.Active, cancellationToken))
            {
                throw new BusinessException(ErrorKind.Conflict, "TECHNICIAN_HAS_OPEN_TASKS",
                    "The technician still has incomplete assignments. Reassign or cancel them first.");
            }
            technician.Deactivate(Now);
        }
        else
        {
            // Eligibility is restored only after the owner has reviewed the contact and the specialty.
            if (string.IsNullOrWhiteSpace(request.Phone))
            {
                throw new BusinessException(ErrorKind.Validation, "MSG02", Msg02("phone"), "phone");
            }
            if (string.IsNullOrWhiteSpace(request.Specialty))
            {
                throw new BusinessException(ErrorKind.Validation, "MSG02", Msg02("specialty"), "specialty");
            }
            var (fullName, phone, specialty) = ValidateInfo(technician.FullName, request.Phone, request.Specialty);
            if (await technicianRepository.PhoneExistsAsync(actor.UserId, phone, technician.Id, cancellationToken))
            {
                throw new BusinessException(ErrorKind.Conflict, "MSG04", Msg04, "phone");
            }
            technician.UpdateInfo(fullName, phone, specialty, Now);
            technician.Activate(Now);
        }
        await unitOfWork.SaveChangesAsync(cancellationToken);
        return await GetAsync(actor, id, cancellationToken);
    }

    // ---------------------------------------------------------------- helpers
    private async Task<Technician> GetOwnedAsync(MaintenanceActor actor, Guid id, CancellationToken cancellationToken)
    {
        var technician = await technicianRepository.GetByIdAsync(id, cancellationToken);
        return technician is not null && technician.OwnerId == actor.UserId
            ? technician
            : throw BusinessException.NotFound("technician");
    }

    /// <summary>BR-16: the account must exist, be usable and already hold the Technician role; one roster entry per account.</summary>
    private async Task<User> GetLinkableUserAsync(string email, CancellationToken cancellationToken)
    {
        var normalized = User.NormalizeEmail(email);
        if (normalized.Length > 254 || !MailAddress.TryCreate(normalized, out _))
        {
            throw Invalid("userEmail");
        }
        var user = await userRepository.GetByEmailAsync(normalized, cancellationToken);
        if (user is null)
        {
            throw BusinessException.NotFound("user account");
        }
        if (user.Role != UserRoles.Technician)
        {
            throw new BusinessException(ErrorKind.Validation, "TECHNICIAN_ROLE_REQUIRED",
                "The linked account does not have the Technician role. Ask an administrator to grant it first.", "userEmail");
        }
        if (user.Status == UserStatus.Locked)
        {
            throw new BusinessException(ErrorKind.Validation, "ACCOUNT_LOCKED", "The linked account is locked.", "userEmail");
        }
        if (await technicianRepository.AnyAsync(t => t.UserId == user.Id, cancellationToken))
        {
            throw new BusinessException(ErrorKind.Conflict, "MSG04", Msg04, "userEmail");
        }
        return user;
    }

    private static (string FullName, string Phone, string Specialty) ValidateInfo(string? fullName, string? phone, string? specialty)
    {
        var name = Required(fullName, "fullName", "full name", 150);
        var number = Required(phone, "phone", "phone", 20);
        if (!IsValidPhone(number))
        {
            throw Invalid("phone");
        }
        return (name, number, Required(specialty, "specialty", "specialty", 80));
    }

    private async Task<List<TechnicianResponse>> WithOpenTaskCountsAsync(IReadOnlyList<Technician> technicians,
        CancellationToken cancellationToken)
    {
        var counts = technicians.Count == 0
            ? new Dictionary<Guid, int>()
            : await assignmentRepository.CountOpenByTechnicianAsync(technicians.Select(t => t.Id).ToList(), cancellationToken);
        return technicians
            .Select(t => mapper.Map<TechnicianResponse>(t) with { OpenTaskCount = counts.GetValueOrDefault(t.Id) })
            .ToList();
    }

    private static bool IsValidPhone(string phone) =>
        phone.Length is >= 8 and <= 15 && phone.Select((c, i) => char.IsDigit(c) || (i == 0 && c == '+')).All(ok => ok);

    private static string Required(string? value, string field, string label, int maxLength)
    {
        if (string.IsNullOrWhiteSpace(value))
        {
            throw new BusinessException(ErrorKind.Validation, "MSG02", Msg02(label), field);
        }
        var trimmed = value.Trim();
        return trimmed.Length > maxLength ? throw Invalid(field) : trimmed;
    }

    private static string? OneOf(string? value, IReadOnlyList<string> allowed, string field)
    {
        if (string.IsNullOrWhiteSpace(value))
        {
            return null;
        }
        return allowed.FirstOrDefault(a => string.Equals(a, value.Trim(), StringComparison.OrdinalIgnoreCase))
               ?? throw Invalid(field);
    }

    private static BusinessException Invalid(string field) => new(ErrorKind.Validation, "MSG03", Msg03, field);
}
