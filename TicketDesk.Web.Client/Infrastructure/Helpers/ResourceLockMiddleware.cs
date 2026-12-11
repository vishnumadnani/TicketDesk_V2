using Microsoft.Owin;
using System.Threading.Tasks;

namespace TicketDesk.Web.Client.Infrastructure.Helpers
{
    internal class ResourceLockMiddleware : OwinMiddleware
    {
        public ResourceLockMiddleware(OwinMiddleware next)
            : base(next)
        {
        }

        public override async Task Invoke(IOwinContext context)
        {
            await Next.Invoke(context);
        }
    }
}