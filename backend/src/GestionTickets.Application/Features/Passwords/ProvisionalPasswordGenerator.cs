using System.Security.Cryptography;

namespace GestionTickets.Application.Features.Passwords;

public interface IProvisionalPasswordGenerator
{
    string Generate();
}

public sealed class ProvisionalPasswordGenerator : IProvisionalPasswordGenerator
{
    public const int Length = 12;

    private const string Alphabet =
        "abcdefghijklmnopqrstuvwxyzABCDEFGHIJKLMNOPQRSTUVWXYZ0123456789!@#$%&*+-_=";

    public string Generate() => RandomNumberGenerator.GetString(Alphabet, Length);
}
