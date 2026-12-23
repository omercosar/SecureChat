using System.Collections.Concurrent;
using System.Net;
using System.Net.Sockets;
using System.Text;

const int Port = 5050;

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


        using NetworkStream stream = client.GetStream();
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
                await BroadcastAsync($"kullanıcı{id}: {line}", exceptId: id);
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
