using System.ComponentModel.DataAnnotations;

namespace BookRest.Application.Features.Account.Common;

public sealed record RequestEmailChangeDto(
    [Required, EmailAddress] string NewEmail,
    [Required] string CurrentPassword);
