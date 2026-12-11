// TicketDesk - Attribution notice
// Contributor(s):
//
//      Stephen Redd (https://github.com/stephenredd)
//
// This file is distributed under the terms of the Microsoft Public 
// License (Ms-PL). See http://opensource.org/licenses/MS-PL
// for the complete terms of use. 
//
// For any distribution that contains code from this file, this notice of 
// attribution must remain intact, and a copy of the license must be 
// provided to the recipient.

using System;
using System.Security;
using TicketDesk.Domain.Model;

namespace TicketDesk.Domain
{
    /// <summary>
    /// Provides the minimal set of security services to support business logic 
    /// </summary>
    public abstract class TdDomainSecurityProviderBase
    {

        protected abstract Func<string, bool> GetIsTdHelpDeskUser { get; }

        protected abstract Func<string, bool> GetIsTdInternalUser { get; }

        protected abstract Func<string, bool> GetIsTdAdministrator { get; }

        protected abstract Func<string, bool> GetIsTdPendingUser { get; }

        protected abstract Func<string, bool> GetIsTdManagerUser { get; }

        public abstract Func<string, string> GetUserDisplayName { get; }

        public abstract string CurrentUserId { get; set; }

        public string CurrentUserDisplayName
        {
            get { return GetUserDisplayName(CurrentUserId); }
        }

        public bool IsTdHelpDeskUser
        {
            get { return GetIsTdHelpDeskUser(CurrentUserId); }
        }

        public bool IsTdInternalUser
        {
            get { return GetIsTdInternalUser(CurrentUserId); }
        }

        public bool IsTdAdministrator
        {
            get { return GetIsTdAdministrator(CurrentUserId); }
        }

        public bool IsTdPendingUser
        {
            get { return GetIsTdPendingUser(CurrentUserId); }
        }

        public bool IsTdManagerUser
        {
            get { return GetIsTdManagerUser(CurrentUserId); }
        }

        internal TicketActivity GetInternalUserPermissions()
        {
            return
                TicketActivity.ModifyAttachments |
                TicketActivity.EditTicketInfo |
                TicketActivity.SupplyMoreInfo |
                TicketActivity.ReOpen |
                TicketActivity.Create |
                TicketActivity.AddComment |
                TicketActivity.Close |
                TicketActivity.ForceClose |
                TicketActivity.SubTicket |
                TicketActivity.ApproveTask |
                TicketActivity.Hold |
                TicketActivity.UnHold |
                TicketActivity.Live;
        }

        internal TicketActivity GetHelpDeskUserPermissions()
        {
            return GetInternalUserPermissions() |
                TicketActivity.RequestMoreInfo |
                TicketActivity.CancelMoreInfo |
                TicketActivity.CreateOnBehalfOf |
                TicketActivity.TakeOver |
                TicketActivity.Assign |
                TicketActivity.ReAssign |
                TicketActivity.Pass |
                TicketActivity.GiveUp |
                TicketActivity.Resolve |
                TicketActivity.SubTicket |
                TicketActivity.ApproveTask |
                TicketActivity.Hold |
                TicketActivity.UnHold |
                TicketActivity.Live;
        }

        internal TicketActivity GetAdministratorUserPermissions()
        {
            return GetInternalUserPermissions() | GetHelpDeskUserPermissions();
        }

        public TicketActivity GetValidTicketActivities(Ticket ticket)
        {
            //if (!(IsTdAdministrator || IsTdHelpDeskUser || IsTdInternalUser))
            //{
            //    throw new SecurityException("User is not authorized to read ticket data.");
            //}
            var validTicketActivities = ticket.GetAvailableActivites(CurrentUserId);
            
            
            var allowedActivities = IsTdAdministrator
                ? GetAdministratorUserPermissions()
                : IsTdHelpDeskUser
                    ? GetHelpDeskUserPermissions()
                    : GetInternalUserPermissions();
            if (ticket.TicketStatus == TicketStatus.MoreInfo && ticket.AssignedTo != CurrentUserId)
            {
                validTicketActivities |= TicketActivity.SupplyMoreInfo;
            }
            

            if (IsTdAdministrator || IsTdHelpDeskUser)
            {
                //// Enables administrators & helpdesk staff to manage ticket activities (including assigned user activities & status transitions)
                validTicketActivities |= ticket.GetAvailableActivites(ticket.Owner);
                if (!string.IsNullOrEmpty(ticket.AssignedTo))
                {
                    validTicketActivities |= ticket.GetAvailableActivites(ticket.AssignedTo);
                }
                // Allow direct status & edit management activities for HelpDesk & Admins
                validTicketActivities |= TicketActivity.EditTicketInfo | TicketActivity.Hold | TicketActivity.UnHold | TicketActivity.RequestMoreInfo | TicketActivity.Resolve | TicketActivity.Close | TicketActivity.ForceClose;
                if (ticket.TicketStatus == TicketStatus.Closed || ticket.TicketStatus == TicketStatus.Resolved || ticket.IsLive)
                {
                    validTicketActivities |= TicketActivity.ReOpen;
                }
            }
            if (IsTdManagerUser)
            {
                validTicketActivities |= TicketActivity.AddComment;
            }
            var result = (validTicketActivities & allowedActivities);
            if (TicketApprovalContext.HasEditPermission.HasValue)
            {
                if (TicketApprovalContext.HasEditPermission.Value)
                {
                    result |= TicketActivity.EditTicketInfo;
                }
                else
                {
                    result &= ~TicketActivity.EditTicketInfo;
                }
            }
            if (TicketApprovalContext.HasHoldPermission.HasValue)
            {
                if (TicketApprovalContext.HasHoldPermission.Value)
                {
                    if (ticket.TicketStatus == TicketStatus.Hold)
                    {
                        result |= TicketActivity.UnHold;
                        result &= ~TicketActivity.Hold;
                    }
                    else
                    {
                        result |= TicketActivity.Hold;
                        result &= ~TicketActivity.UnHold;
                    }
                }
                else
                {
                    result &= ~TicketActivity.Hold;
                    result &= ~TicketActivity.UnHold;
                }
            }
            else
            {
                if (ticket.TicketStatus == TicketStatus.Hold)
                {
                    result &= ~TicketActivity.Hold;
                }
                else
                {
                    result &= ~TicketActivity.UnHold;
                }
            }
            
            
            return result;
        }

        public bool IsTicketActivityValid(Ticket ticket, TicketActivity activity)
        {
            return GetValidTicketActivities(ticket).HasFlag(activity);
        }
    }
}
