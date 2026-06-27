using Microsoft.AspNetCore.SignalR;

namespace ThreeBodyImaging.Hub
{
    public class ConsoleHub : Microsoft.AspNetCore.SignalR.Hub
    {
        public async Task SendUpdate(string message)
        {
            await Clients.All.SendAsync("ReceiveUpdate", message);
        }
    }
}