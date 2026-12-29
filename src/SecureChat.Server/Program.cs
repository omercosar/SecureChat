using System.Net.Security;
using System.Security.Authentication;
using System.Security.Cryptography;
using System.Security.Cryptography.X509Certificates;
using System.Collections.Concurrent;
using System.Net;
using System.Net.Sockets;
using System.Text;

const int Port = 5050;

const string CertPath = "server.pfx";
const string PublicCertPath = "server.crt";
const string CertPassword = "securechat-dev";

X509Certificate2 serverCertificate = LoadOrCreateCertificate();
Console.WriteLine($"Sertifika parmak izi (SHA-256): {serverCertificate.GetCertHashString(HashAlgorithmName.SHA256)}");


var listener = new TcpListener(IPAddress.Loopback, Port);
listener.Start();
Console.WriteLine($"Sunucu {Port} portunda dinliyor...");

int nextId = 0;
var clients = new ConcurrentDictionary<int, StreamWriter>();
var sendLock = new SemaphoreSlim(1, 1);


while (true)
{
    TcpClient client = await listener.AcceptTcpClientAsync();
    int id = ++nextId;
    _ = HandleClientAsync(client, id);
}

async Task HandleClientAsync(TcpClient client, int id)
{
    using (client)
    {
        Console.WriteLine($"Kullanıcı{id} bağlandı: {client.Client.RemoteEndPoint}");


        using NetworkStream networkStream = client.GetStream();
        using var stream = new SslStream(networkStream, leaveInnerStreamOpen: false);

        try
        {
            await stream.AuthenticateAsServerAsync(serverCertificate);
            Console.WriteLine($"Kullanıcı{id}: TLS kuruldu ({stream.SslProtocol})");
        }
        catch (Exception ex) when (ex is AuthenticationException or IOException)
        {
            Console.WriteLine($"Kullanıcı{id}: TLS başarısız ({ex.Message})");
            return;
        }

        using var reader = new StreamReader(stream, new UTF8Encoding(false));
        using var writer = new StreamWriter(stream, new UTF8Encoding(false)) { AutoFlush = true };



        try
        {
            await writer.WriteLineAsync($"Hoş geldin, Kullanıcı{id}!");
            clients[id] = writer;
            await BroadcastAsync($"* Kullanıcı{id} sohbete katıldı", exceptId: id);
            string? line;
            while ((line = await reader.ReadLineAsync()) is not null)
            {
                Console.WriteLine($"Kullanıcı{id}: {line}");
                await BroadcastAsync($"Kullanıcı{id}: {line}", exceptId: id);
            }
        }

        catch (IOException)
        {

        }
        finally
        {
            clients.TryRemove(id, out _);
        }
        Console.WriteLine($"Kullanıcı{id} ayrıldı.");
        await BroadcastAsync($"* Kullanıcı{id} sohbetten ayrıldı", exceptId: id);

    }
}
async Task BroadcastAsync(string message, int exceptId)
{
    await sendLock.WaitAsync();
    try
    {
        foreach (var (otherId, otherWriter) in clients)
        {
            if (otherId == exceptId) continue;
            try
            {
                await otherWriter.WriteLineAsync(message);
            }
            catch (Exception ex) when (ex is IOException or ObjectDisposedException)
            {
                // Bağlantısı kopmuş; kendi HandleClientAsync'i onu listeden çıkaracak
            }
        }
    }
    finally
    {
        sendLock.Release();
    }
}

X509Certificate2 LoadOrCreateCertificate()
{
    if (!File.Exists(CertPath))
    {
        
        using RSA rsa= RSA.Create(2048);
        var request = new CertificateRequest(
            "CN=localhost", rsa, HashAlgorithmName.SHA256,RSASignaturePadding.Pkcs1);


        var san = new SubjectAlternativeNameBuilder();
        san.AddDnsName("localhost");
        san.AddIpAddress(IPAddress.Loopback);
        request.CertificateExtensions.Add(san.Build());
        request.CertificateExtensions.Add(new X509KeyUsageExtension(
            X509KeyUsageFlags.DigitalSignature | X509KeyUsageFlags.KeyEncipherment, critical: true));
        request.CertificateExtensions.Add(new X509EnhancedKeyUsageExtension(
            new OidCollection { new Oid("1.3.6.1.5.5.7.3.1")}, critical: false));
        

        using X509Certificate2 created =request.CreateSelfSigned(
            DateTimeOffset.UtcNow.AddDays(-1), DateTimeOffset.UtcNow.AddYears(1));
        File.WriteAllBytes(CertPath, created.Export(X509ContentType.Pfx, CertPassword));
        Console.WriteLine($"Yeni sertifika oluşturuldu: {CertPath}");
    }

    X509Certificate2 cert = X509CertificateLoader.LoadPkcs12FromFile(CertPath, CertPassword);
    File.WriteAllBytes(PublicCertPath, cert.Export(X509ContentType.Cert));
    return cert;
    }
