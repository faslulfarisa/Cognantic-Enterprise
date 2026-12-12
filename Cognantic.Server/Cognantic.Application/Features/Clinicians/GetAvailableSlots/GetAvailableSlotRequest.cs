using MediatR;
using Cognantic.Application.Common;

namespace Cognantic.Application.Features.Clinicians.GetAvailableSlots;

public class GetAvailableSlotRequest : IRequest<Result<List<AvailableSlotResponse>>>
{
    public Guid ClinicianId { get; set; }
    public DateTime Date { get; set; }
}