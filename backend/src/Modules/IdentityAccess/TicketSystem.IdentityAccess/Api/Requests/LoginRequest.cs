using System.ComponentModel.DataAnnotations;

namespace TicketSystem.IdentityAccess.Api.Requests;

public sealed record LoginRequest
(

    [Required]
    string Email,
    [Required] string Password
);
