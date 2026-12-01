using System.ComponentModel.DataAnnotations;

using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

using TicketSystem.IdentityAccess.Contracts;
using TicketSystem.Shared.Abstractions.Application;
using TicketSystem.Shared.Infrastructure.Web;
using TicketSystem.Testing.Sample.Seats.Application;

namespace TicketSystem.Testing.Sample.Seats.Api;

/// <summary>
/// The endpoint of the sample module, shaped like a real controller (B6, B15): a role policy by name, the handler
/// injected by its interface, no business <c>if</c>. Route: <c>api/SampleSeats/claims</c>.
/// </summary>
[Authorize(Policy = Roles.Customer)]
public sealed class SampleSeatsController(
    ICommandHandler<ClaimSeatCommand, SeatClaimResponse> claimSeat, ICurrentUser currentUser) : ApiControllerBase
{
    /// <summary>Claims a seat for the caller: 200, or 409 when it is taken.</summary>
    [HttpPost("claims")]
    public async Task<IActionResult> Claim(ClaimSeatRequest request, CancellationToken cancellationToken)
    {
        var result = await claimSeat.HandleAsync(
            new ClaimSeatCommand(request.SeatLabel!, currentUser.UserId!.Value), cancellationToken);

        return FromResult(result, response => Ok(response));
    }
}

/// <summary>Body of <c>POST api/SampleSeats/claims</c>.</summary>
public sealed class ClaimSeatRequest
{
    /// <summary>Gets the label of the seat to claim.</summary>
    [Required]
    [StringLength(8)]
    public string? SeatLabel { get; init; }
}
