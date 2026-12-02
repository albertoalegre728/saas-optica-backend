using Optica.Application.PlatformUsers;

namespace Optica.Application.Tests;

internal sealed class PasswordHasherFake : IPasswordHasher
{
    public string Hashear(string password)
    {
        return $"hashed::{password}";
    }

    public bool Verificar(string password, string passwordHash)
    {
        return passwordHash == $"hashed::{password}";
    }
}
