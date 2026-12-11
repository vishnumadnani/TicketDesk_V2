using System;
using Microsoft.AspNet.SignalR;
using Owin;

namespace TicketDesk.Web.Client
{
    public partial class Startup
    {
        public void ConfigureSignalR(IAppBuilder app)
        {
            var idProvider = new SignalRUserIdProvider();
            GlobalHost.DependencyResolver.Register(typeof(IUserIdProvider), () => idProvider);

            // Configure SignalR timeouts for responsive disconnect handling in Multi-Page Applications (MPA)
            GlobalHost.Configuration.DisconnectTimeout = TimeSpan.FromSeconds(6);
            GlobalHost.Configuration.KeepAlive = TimeSpan.FromSeconds(2);
            GlobalHost.Configuration.ConnectionTimeout = TimeSpan.FromSeconds(10);

            var hubConfiguration = new HubConfiguration
            {
                EnableDetailedErrors = true,
                EnableJavaScriptProxies = true
            };

            app.MapSignalR(hubConfiguration);
        }

        private class SignalRUserIdProvider : IUserIdProvider
        {
            public string GetUserId(IRequest request)
            {
                if (request.User != null && request.User.Identity != null)
                {
                    return Microsoft.AspNet.Identity.IdentityExtensions.GetUserId(request.User.Identity);
                }
                return null;
            }
        }
    }
}

