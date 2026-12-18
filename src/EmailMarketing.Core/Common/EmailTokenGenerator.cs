using System.Security.Cryptography;

namespace EmailMarketing.Core;

public sealed class EmailTokenGenerator
{
    public string CreateToken()
    {
        var bytes = RandomNumberGenerator.GetBytes(24);
        return Convert.ToBase64String(bytes)
            .TrimEnd('=')
            .Replace('+', '-')
            .Replace('/', '_');
    }
}
