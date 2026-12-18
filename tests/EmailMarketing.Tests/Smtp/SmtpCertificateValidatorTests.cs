using System.Net.Security;
using System.Security.Cryptography;
using System.Security.Cryptography.X509Certificates;
using EmailMarketing.Core;

namespace EmailMarketing.Tests;

public sealed class SmtpCertificateValidatorTests
{
    [Fact]
    public void RejectsInvalidCertificateWhenNoPinIsConfigured()
    {
        using var certificate = CreateCertificate();

        Assert.False(SmtpCertificateValidator.Validate(
            certificate,
            SslPolicyErrors.RemoteCertificateChainErrors,
            null));
    }

    [Fact]
    public void RejectsNameMismatchEvenWhenPinMatches()
    {
        using var certificate = CreateCertificate();

        Assert.False(SmtpCertificateValidator.Validate(
            certificate,
            SslPolicyErrors.RemoteCertificateChainErrors | SslPolicyErrors.RemoteCertificateNameMismatch,
            certificate.GetCertHashString()));
    }

    [Fact]
    public void AcceptsMatchingPinWhenOnlyChainIsUntrusted()
    {
        using var certificate = CreateCertificate();

        Assert.True(SmtpCertificateValidator.Validate(
            certificate,
            SslPolicyErrors.RemoteCertificateChainErrors,
            certificate.GetCertHashString()));
    }

    [Fact]
    public void RejectsMismatchedPin()
    {
        using var certificate = CreateCertificate();

        Assert.False(SmtpCertificateValidator.Validate(
            certificate,
            SslPolicyErrors.RemoteCertificateChainErrors,
            new string('0', 40)));
    }

    [Fact]
    public void AcceptsValidCertificateWithoutPin()
    {
        using var certificate = CreateCertificate();

        Assert.True(SmtpCertificateValidator.Validate(certificate, SslPolicyErrors.None, null));
    }

    [Fact]
    public void RejectsExpiredPinnedCertificate()
    {
        using var certificate = CreateCertificate(
            DateTimeOffset.UtcNow.AddDays(-30),
            DateTimeOffset.UtcNow.AddDays(-1));

        Assert.False(SmtpCertificateValidator.Validate(
            certificate,
            SslPolicyErrors.RemoteCertificateChainErrors,
            certificate.GetCertHashString()));
    }

    [Fact]
    public void NormalizesThumbprintSeparatorsAndCase()
    {
        const string expected = "A3DFFF738712AFDC4D127968998616AFE49C3887";

        Assert.Equal(expected, SmtpCertificateValidator.NormalizeThumbprint(
            "a3:df:ff:73:87:12:af:dc:4d:12:79:68:99:86:16:af:e4:9c:38:87"));
        Assert.Equal(expected, SmtpCertificateValidator.NormalizeThumbprint(
            " A3DFFF73 8712AFDC 4D127968 998616AF E49C3887 "));
    }

    private static X509Certificate2 CreateCertificate(
        DateTimeOffset? notBefore = null,
        DateTimeOffset? notAfter = null)
    {
        using var rsa = RSA.Create(2048);
        var request = new CertificateRequest(
            "CN=marketing.kapika.test",
            rsa,
            HashAlgorithmName.SHA256,
            RSASignaturePadding.Pkcs1);

        return request.CreateSelfSigned(
            notBefore ?? DateTimeOffset.UtcNow.AddDays(-1),
            notAfter ?? DateTimeOffset.UtcNow.AddDays(30));
    }
}
