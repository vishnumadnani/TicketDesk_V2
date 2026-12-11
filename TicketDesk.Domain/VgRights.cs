using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using System.Threading;

namespace TicketDesk.Domain
{
    public static class TicketApprovalContext
    {
        private static readonly AsyncLocal<bool?> _hasApprovePermission = new AsyncLocal<bool?>();
        private static readonly AsyncLocal<bool?> _HasSubTicket = new AsyncLocal<bool?>();
        private static readonly AsyncLocal<bool?> _hasHoldPermission = new AsyncLocal<bool?>();
        public static bool? HasApprovePermission
        {
            get { return _hasApprovePermission.Value; }
            set { _hasApprovePermission.Value = value; }
        }

        public static bool? HasSubTicket
        {
            get { return _HasSubTicket.Value;  }
            set { _HasSubTicket.Value = value; }
          
        }

        private static readonly AsyncLocal<bool?> _hasEditPermission = new AsyncLocal<bool?>();
        public static bool? HasEditPermission
        {
            get { return _hasEditPermission.Value; }
            set { _hasEditPermission.Value = value; }
        }

        public static bool? HasHoldPermission
        {
            get { return _hasHoldPermission.Value; }
            set { _hasHoldPermission.Value = value; }
        }

    }
}
