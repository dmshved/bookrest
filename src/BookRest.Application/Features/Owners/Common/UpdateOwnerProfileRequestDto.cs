using System.ComponentModel.DataAnnotations;

namespace BookRest.Application.Features.Owners.Common;

public record UpdateOwnerProfileRequestDto(
    [Required] string UserName);
