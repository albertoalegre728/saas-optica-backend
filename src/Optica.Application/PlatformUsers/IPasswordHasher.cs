namespace Optica.Application.PlatformUsers;

public interface IPasswordHasher
{
    string Hashear(string password);

    bool Verificar(string password, string passwordHash);
}
