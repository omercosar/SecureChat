using System.Net.Security;
using System.Net.Sockets;
using System.Security.Authentication;
using System.Security.Cryptography.X509Certificates;
using System.Text;

const string Host = "127.0.0.1";
const int Port = 5050;
const string ServerName = "localhost";
const string TrustedCertPath = "server.crt";

if (!File.Exists(TrustedCertPath))
{
    Console.WriteLine($"{TrustedCertPath} bulunamadı. Önce sunucuyu bu klasörden bir kez çalıştır.");
    return;
}
using X509Certificate2 trustedCertificate = X509CertificateLoader.LoadCertificateFromFile(TrustedCertPath);

using var client = new TcpClient();
await client.ConnectAsync(Host, Port);

using NetworkStream networkStream = client.GetStream();
using var stream = new SslStream(networkStream, leaveInnerStreamOpen: false, IsTrustedServer);

try
{
    await stream.AuthenticateAsClientAsync(ServerName);
}
catch (Exception ex) when (ex is AuthenticationException or IOException)
{
    Console.WriteLine($"Güvenli bağlantı kurulamadı: {ex.Message}");
    return;
}
Console.WriteLine($"Şifreli bağlantı kuruldu ({stream.SslProtocol}). Mesaj yaz (çıkmak için boş satır gönder):");

using var writer = new StreamWriter(stream, new UTF8Encoding(false)) { AutoFlush = true };
var reader = new StreamReader(stream, new UTF8Encoding(false));

_ = Task.Run(async () =>
{
    try
    {
        string? incoming;
        while ((incoming = await reader.ReadLineAsync()) is not null)
        {
            Console.WriteLine(incoming);
        }
        Console.WriteLine("Sunucu bağlantıyı kapattı.");

    }
    catch (Exception ex) when (ex is IOException or ObjectDisposedException)
    {

    }
});
while (true)
{
    string? line = Console.ReadLine();
    if (string.IsNullOrEmpty(line)) break;
    await writer.WriteLineAsync(line);
}

// Sunucunun sertifikası, bizdeki server.crt ile birebir aynı mı?
bool IsTrustedServer(object sender, X509Certificate? certificate, X509Chain? chain, SslPolicyErrors errors)
{
    if (certificate is null) return false;
    if (errors.HasFlag(SslPolicyErrors.RemoteCertificateNameMismatch)) return false;
    return certificate.GetRawCertData().AsSpan().SequenceEqual(trustedCertificate.RawData);
}
