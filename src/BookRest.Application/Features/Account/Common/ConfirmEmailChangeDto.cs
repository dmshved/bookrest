using System.ComponentModel.DataAnnotations;

namespace BookRest.Application.Features.Account.Common;

public record ConfirmEmailChangeDto(
    [Required] Guid UserId,
    [Required, EmailAddress] string NewEmail,
    [Required] string ChangeToken);
