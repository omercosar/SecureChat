using System.Net;
using System.Net.Sockets;
using System.Text;

const int Port = 5050;

var listener = new TcpListener(IPAddress.Loopback, Port);
listener.Start();
Console.WriteLine($"Sunucu {Port} portunda dinliyor...");

int nextId= 0;

while (true)
{
    TcpClient client = await   listener.AcceptTcpClientAsync();
    int id = ++nextId;
    _ =HandleClientAsync(client, id);
}

async Task HandleClientAsync(TcpClient client, int id)
{
    using (client)
    {
        Console.WriteLine($"kullanıcı{id} bağlandı: {client.Client.RemoteEndPoint}");


        using NetworkStream stream = client.GetStream();
        using var reader = new StreamReader(stream, new UTF8Encoding(false));
        using var writer = new StreamWriter(stream, new UTF8Encoding(false)) {AutoFlush = true};

        

        try
        {
            await writer.WriteLineAsync($"Hoş geldin, Kullanıcı{id}!");
            string? line;
            while((line = await reader.ReadLineAsync())is not null)
            {
                Console.WriteLine($"Kullanıcı{id}: {line}");
            }
        }
            
                catch (IOException)
                {
            
        }
                Console.WriteLine($"Kullanıcı{id} ayrıldı.");
            
        
    }
}
