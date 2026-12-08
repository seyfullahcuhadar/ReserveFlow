using Microsoft.AspNetCore.Mvc;
using ReserveFlow.Api.Controllers.Scheduling.Dtos;
using ReserveFlow.Api.Extensions;
using ReserveFlow.Application.Messaging;
using ReserveFlow.Application.Scheduling.CreateProvider;
using ReserveFlow.Application.Scheduling.SetWeeklyAvailability;

namespace ReserveFlow.Api.Controllers.Scheduling;

[ApiController]
[Route("api/v1/providers")]
public sealed class ProvidersController : ControllerBase
{
    [HttpPost]
    [ProducesResponseType(typeof(CreateProviderResponse), StatusCodes.Status201Created)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status409Conflict)]
    public async Task<ActionResult<CreateProviderResponse>> Create(
        [FromBody] CreateProviderRequest request,
        [FromServices] ICommandHandler<CreateProviderCommand, Guid> handler,
        CancellationToken cancellationToken)
    {
        var result = await handler.HandleAsync(new CreateProviderCommand(request.UserId, request.DisplayName,
            request.Specialty, request.DefaultDurationMinutes), cancellationToken);
        if (result.IsFailure)
        {
            return result.ToProblemDetails();
        }

        return CreatedAtAction(nameof(Create), new CreateProviderResponse(result.Value));
    }

    [HttpPut("{providerId:guid}/weekly-availability")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status400BadRequest)]
    public async Task<IActionResult> SetWeeklyAvailability(
        Guid providerId,
        [FromBody] SetWeeklyAvailabilityRequest request,
        [FromServices] ICommandHandler<SetWeeklyAvailabilityCommand> handler,
        CancellationToken cancellationToken)
    {
        var result = await handler.HandleAsync(new SetWeeklyAvailabilityCommand(providerId, request.Availability), cancellationToken);
        if (result.IsFailure)
        {
            return result.ToProblemDetails();
        }

        return NoContent();
    }
}
