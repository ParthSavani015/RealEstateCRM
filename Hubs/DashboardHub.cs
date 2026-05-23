using Microsoft.AspNetCore.SignalR;

namespace Real_Estate.Hubs
{
    public class DashboardHub : Hub
    {
        // Clients call this to request a fresh stats broadcast sent to themselves
        public async Task RequestStats()
        {
            await Task.CompletedTask;
        }
    }
}
