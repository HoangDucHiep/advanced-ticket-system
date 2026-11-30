using System.ComponentModel.DataAnnotations;

using Microsoft.AspNetCore.Mvc;

using TicketSystem.Shared.Abstractions.Results;
using TicketSystem.Shared.Infrastructure.Web;

namespace TicketSystem.IntegrationTests.Web;

/// <summary>
/// Test-only controller, loaded through <c>AddApplicationPart</c> by <see cref="WebFoundationFactory"/>.
/// It behaves like a module controller: it inherits <see cref="ApiControllerBase"/>, returns <c>Result</c>
/// and never builds an error body itself. Route: <c>api/WebProbe/...</c>.
/// </summary>
public sealed class WebProbeController : ApiControllerBase
{
    public const string SecretInExceptionMessage = "Host=db;Password=hunter2";

    [HttpGet("failures/{type}")]
    public IActionResult Failure(ErrorType type) =>
        FromResult(Result.Failure(ProbeError(type)), NoContent);

    [HttpGet("seats-unavailable")]
    public IActionResult SeatsUnavailable() =>
        FromResult(
            Result.Failure(new Error
            {
                Code = "SEATS_UNAVAILABLE",
                Title = "Some seats are already taken",
                Action = "Pick other seats and try again.",
                Type = ErrorType.Conflict,
                Extensions = new Dictionary<string, object?>
                {
                    ["unavailableSeatIds"] = new[] { SeatA, SeatB },
                },
            }),
            NoContent);

    [HttpGet("boom")]
    public IActionResult Boom() =>
        throw new InvalidOperationException($"Query failed on {SecretInExceptionMessage}");

    [HttpPost("validated")]
    public IActionResult Validated(ProbeRequest request) => Ok(request);

    [HttpGet("snapshot")]
    public IActionResult Snapshot() =>
        FromResult(Result<ProbeSnapshot>.Success(SampleSnapshot), snapshot => Ok(snapshot));

    /// <summary>Success ⇒ the controller picks 201 + Location; failure ⇒ the base maps it to a problem.</summary>
    [HttpPost("snapshots")]
    public IActionResult CreateSnapshot([FromQuery] bool fail)
    {
        var result = fail
            ? Result<ProbeSnapshot>.Failure(ProbeError(ErrorType.BusinessRule))
            : Result<ProbeSnapshot>.Success(SampleSnapshot);

        return FromResult(result, snapshot => Created($"/api/WebProbe/snapshots/{snapshot.Id}", snapshot));
    }

    public static readonly Guid SeatA = Guid.Parse("8f0c2a51-3d4e-4b6a-9c1d-2e3f4a5b6c7d");
    public static readonly Guid SeatB = Guid.Parse("1a2b3c4d-5e6f-4a7b-8c9d-0e1f2a3b4c5d");

    public static readonly ProbeSnapshot SampleSnapshot = new(
        Guid.Parse("0d9e8f7a-6b5c-4d3e-8f1a-2b3c4d5e6f70"),
        ProbeStatus.OnSale,
        new DateTimeOffset(2026, 12, 1, 12, 0, 0, TimeSpan.Zero),
        SeatCount: 3);

    public static Error ProbeError(ErrorType type) => new()
    {
        Code = $"PROBE_{type.ToString().ToUpperInvariant()}",
        Title = $"Probe {type}",
        Action = "Do the next thing.",
        Type = type,
    };
}

public sealed class ProbeRequest
{
    [Required]
    public string? Name { get; init; }

    [Range(1, 6)]
    public int SeatCount { get; init; }
}

public enum ProbeStatus
{
    Draft,
    OnSale,
}

public sealed record ProbeSnapshot(Guid Id, ProbeStatus Status, DateTimeOffset StartsAt, int SeatCount);
