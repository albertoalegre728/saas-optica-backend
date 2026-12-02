namespace Optica.Application.PlatformAuthentication.DTOs;

public record LoginResponseDto(string AccessToken, int ExpiresIn);
