using System.Net.Sockets;
using System.Text;

const string Host = "127.0.0.1";
const int Port = 5050;

using var client = new TcpClient();
await client.ConnectAsync(Host, Port);
Console.WriteLine("Sunucuya bağlanıldı. Mesaj yaz (çıkmak için boş satır gönder):");

using NetworkStream stream = client.GetStream();
using var writer = new StreamWriter(stream, new UTF8Encoding(false)) { AutoFlush = true };
var reader = new StreamReader(stream, new UTF8Encoding(false));

_ =Task.Run(async()=>
{
    try
    {
        string? incoming;
        while ((incoming= await reader.ReadLineAsync())is not null)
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