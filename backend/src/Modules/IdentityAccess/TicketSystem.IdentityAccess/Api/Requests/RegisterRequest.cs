using System.ComponentModel.DataAnnotations;

namespace TicketSystem.IdentityAccess.Api.Requests;

/// <summary>Body of <c>POST api/auth/register</c>. Syntax is checked here; the role is not a field: always Customer.</summary>
public sealed record RegisterRequest(
    [Required, EmailAddress] string Email,
    [Required, MinLength(10)] string Password);
