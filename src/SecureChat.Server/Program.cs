using System.Net;
using System.Net.Sockets;
using System.Text;

const int Port = 5050;

var listener = new TcpListener(IPAddress.Loopback, Port);
listener.Start();
Console.WriteLine($"Sunucu {Port} portunda dinliyor...");

using TcpClient client = await listener.AcceptTcpClientAsync();
Console.WriteLine($"İstemci bağlandı: {client.Client.RemoteEndPoint}");

using NetworkStream stream = client.GetStream();
using var reader = new StreamReader(stream, new UTF8Encoding(false));

string? line;
while ((line = await reader.ReadLineAsync()) is not null)
{
    Console.WriteLine($"İstemci: {line}");
}

Console.WriteLine("İstemci bağlantıyı kapattı.");
listener.Stop();