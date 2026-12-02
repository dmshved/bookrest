using System.ComponentModel.DataAnnotations;

namespace BookRest.Application.Features.Account.Common;

public record ConfirmEmailChangeDto(
    [Required] Guid ApplicationUserId,
    [Required, EmailAddress] string NewEmail,
    [Required] string ChangeToken);
