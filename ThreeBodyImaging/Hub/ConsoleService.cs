using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using Microsoft.AspNetCore.SignalR;

namespace ThreeBodyImaging.Hub
{
    public class ConsoleService
    {
        private readonly IHubContext<ConsoleHub> _hubContext;

        public ConsoleService(IHubContext<ConsoleHub> hubContext)
        {
            _hubContext = hubContext;
        }

        public async Task SendUpdate(string message)
        {
            await _hubContext.Clients.All.SendAsync("ReceiveUpdate", message);
        }
    }
}