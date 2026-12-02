using Microsoft.AspNetCore.Identity;
using Optica.Application.PlatformUsers;

namespace Optica.Infrastructure.Security;

public class PasswordHasher : IPasswordHasher
{
    private readonly Microsoft.AspNetCore.Identity.PasswordHasher<object> _hasher = new();

    private static readonly object UsuarioMarcador = new();

    public string Hashear(string password)
    {
        return _hasher.HashPassword(UsuarioMarcador, password);
    }

    public bool Verificar(string password, string passwordHash)
    {
        var resultado = _hasher.VerifyHashedPassword(UsuarioMarcador, passwordHash, password);

        return resultado is PasswordVerificationResult.Success
            or PasswordVerificationResult.SuccessRehashNeeded;
    }
}
