using System.Net.Sockets;
using System.Text;

const string Host = "127.0.0.1";
const int Port = 5050;

using var client = new TcpClient();
await client.ConnectAsync(Host, Port);
Console.WriteLine("Sunucuya bağlanıldı. Mesaj yaz (çıkmak için boş satır gönder):");

using NetworkStream stream = client.GetStream();
using var writer = new StreamWriter(stream, new UTF8Encoding(false)) { AutoFlush = true };

while (true)
{
    string? line = Console.ReadLine();
    if (string.IsNullOrEmpty(line)) break;
    await writer.WriteLineAsync(line);
}