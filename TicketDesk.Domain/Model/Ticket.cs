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

using System.Linq;

namespace TicketDesk.Domain.Model
{
    using System;
    using System.Collections.Generic;
    using System.ComponentModel;
    using System.ComponentModel.DataAnnotations;
    using System.ComponentModel.DataAnnotations.Schema;
    using TicketDesk.Localization;
    using TicketDesk.Localization.Domain;

    public class Ticket
    {
        public Ticket()
        {
            // ReSharper disable DoNotCallOverridableMethodsInConstructor
            TicketEvents = new HashSet<TicketEvent>();
            TicketSubscribers = new HashSet<TicketSubscriber>();
            TicketTags = new HashSet<TicketTag>();
            DueDate = null;
            EstimatedDuration = null;
            ActualDuration = null;
            TargetDate = null;
            ResolutionDate = null;
            // ReSharper restore DoNotCallOverridableMethodsInConstructor
            ChildTickets = new HashSet<Ticket>();
            ReworkCount = 0;
            ApprovedTask = false;
        }

        [Key]
        [Display(ResourceType = typeof(Strings), Name = "TicketTicketId", ShortName = "TicketTicketIdShort")]
        public int TicketId { get; set; }

        [Required(ErrorMessage = "*")]
        //  [Required(ErrorMessageResourceName = "FieldRequired", ErrorMessageResourceType = typeof(Validation))]
        [DatabaseGenerated(DatabaseGeneratedOption.None)]
        [Display(ResourceType = typeof(Strings), Name = "TicketProject", ShortName = "TicketProjectShort")]
        public int ProjectId { get; set; }

        [Required(ErrorMessage = "*")]
        // [Required(ErrorMessageResourceName = "FieldRequired", ErrorMessageResourceType = typeof(Validation))]
        [StringLength(50, ErrorMessageResourceName = "FieldMaximumLength", ErrorMessageResourceType = typeof(Validation))]
        [Display(ResourceType = typeof(Strings), Name = "TicketTicketType", ShortName = "TicketTicketTypeShort")]
        public string TicketType { get; set; }

        [Required(ErrorMessage = "*")]
        //[Required(ErrorMessageResourceName = "FieldRequired", ErrorMessageResourceType = typeof(Validation))]
        [StringLength(50, ErrorMessageResourceName = "FieldMaximumLength", ErrorMessageResourceType = typeof(Validation))]
        [Display(ResourceType = typeof(Strings), Name = "TicketCategory", ShortName = "TicketCategoryShort")]
        public string Category { get; set; }

        [Required(ErrorMessage = "*")]
        //[Required(ErrorMessageResourceName = "FieldRequired", ErrorMessageResourceType = typeof(Validation))]
        [StringLength(500, ErrorMessageResourceName = "FieldMaximumLength", ErrorMessageResourceType = typeof(Validation))]
        [Display(ResourceType = typeof(Strings), Name = "TicketTitle", ShortName = "TicketTitleShort")]
        public string Title { get; set; }

        [Required(ErrorMessage = "*")]
        // [Required(ErrorMessageResourceName = "FieldRequired", ErrorMessageResourceType = typeof(Validation))]
        [Display(ResourceType = typeof(Strings), Name = "TicketDetails", ShortName = "TicketDetailsShort")]
        public string Details { get; set; }

        [Display(ResourceType = typeof(Strings), Name = "TicketIsHtml", ShortName = "TicketIsHtmlShort")]
        public bool IsHtml { get; set; }

        [StringLength(100, ErrorMessageResourceName = "FieldMaximumLength", ErrorMessageResourceType = typeof(Validation))]
        [Display(ResourceType = typeof(Strings), Name = "TicketTagList", ShortName = "TicketTagListShort")]
        public string TagList { get; set; }

        [Required(ErrorMessageResourceName = "FieldRequired", ErrorMessageResourceType = typeof(Validation))]
        [StringLength(256, ErrorMessageResourceName = "FieldMaximumLength", ErrorMessageResourceType = typeof(Validation))]
        [Display(ResourceType = typeof(Strings), Name = "TicketCreatedBy", ShortName = "TicketCreatedByShort")]
        public string CreatedBy { get; set; }

        [DatabaseGenerated(DatabaseGeneratedOption.Computed)]
        [Display(ResourceType = typeof(Strings), Name = "TicketCreatedDate", ShortName = "TicketCreatedDateShort")]
        public DateTimeOffset CreatedDate { get; set; }

        //TODO: Added By Vishnu 28-07-2026
        [Display(ResourceType = typeof(Strings), Name = "TicketApprovedDateTime", ShortName = "TicketApprovedDateTimeShort")]
        public DateTimeOffset? ApprovedDateTime { get; set; }

        [NotMapped]
        [Display(Name = "Dev|QA|Live")]
        public string DevQaLive { get; set; }

        [Display(Name = "TicketActivity_Live", ResourceType = typeof(Strings))]
        public bool IsLive { get; set; } = false;

        [Display(ResourceType = typeof(Strings), Name = "RequiredBy", ShortName = "RequiredByShort")]
        public string RequiredBy { get; set; }

        [NotMapped]
        public string ApprovedDateTimeAsString
        {
            get
            {
                return ApprovedDateTime.HasValue ? ApprovedDateTime.Value.ToString("dd/MM/yyyy hh:mm tt") : string.Empty;
                //return ApprovedDateTime.HasValue ? ApprovedDateTime.Value.Date.ToShortDateString() : string.Empty;
            }
            set
            {
                if (string.IsNullOrEmpty((value ?? string.Empty).Trim()))
                {
                    this.ApprovedDateTime = null;
                }
                else
                {
                    DateTime dt;
                    if (DateTime.TryParse(value?.ToString(), out dt))
                    {
                        this.ApprovedDateTime = dt;
                    }
                }
            }
        }

        [NotMapped]
        public string LastUpdateAsString
        {
            get { return LastUpdateDate != null ? LastUpdateDate.ToString("dd/MM/yyyy hh:mm tt") : string.Empty; }
            set
            {
                if (string.IsNullOrEmpty((value ?? string.Empty).Trim()))
                {
                    this.LastUpdateDate = new DateTimeOffset();
                }
                else
                {
                    DateTime dt;
                    if (DateTime.TryParse(value?.ToString(), out dt))
                    {
                        this.LastUpdateDate = dt;
                    }
                }
            }
        }

        [NotMapped]
        public string CreatedDateAsString
        {
            get { return CreatedDate != null ? CreatedDate.ToString("dd/MM/yyyy hh:mm tt") : string.Empty; }
            set
            {
                if (string.IsNullOrEmpty((value ?? string.Empty).Trim()))
                {
                    this.CreatedDate = new DateTimeOffset();
                }
                else
                {
                    DateTime dt;
                    if (DateTime.TryParse(value?.ToString(), out dt))
                    {
                        this.CreatedDate = dt;
                    }
                }
            }
        }

        [Display(ResourceType = typeof(Strings), Name = "TicketTargetDate", ShortName = "TicketTargetDateShort")]
        public DateTimeOffset? TargetDate { get; set; }

        [Display(ResourceType = typeof(Strings), Name = "TicketReceivedDate", ShortName = "TicketReceivedDateShort")]
        public DateTimeOffset? ReceivedDate { get; set; }

        [Display(ResourceType = typeof(Strings), Name = "TicketResolutionDate", ShortName = "TickeResolutionDateShort")]
        public DateTimeOffset? ResolutionDate { get; set; }

        [Display(ResourceType = typeof(Strings), Name = "TicketDueDate", ShortName = "TicketDueDateShort")]
        //[Required(ErrorMessage = "*")]
        public DateTimeOffset? DueDate { get; set; }

        [Display(ResourceType = typeof(Strings), Name = "TicketEstimatedDuration", ShortName = "TicketEstimatedDurationShort")]
        public decimal? EstimatedDuration { get; set; }

        [Display(ResourceType = typeof(Strings), Name = "TicketReworkCount", ShortName = "TicketReworkCountShort")]
        public int? ReworkCount { get; set; }

        [Display(ResourceType = typeof(Strings), Name = "TicketActualDuration", ShortName = "TicketActualDurationShort")]
        public decimal? ActualDuration { get; set; }

        [Display(ResourceType = typeof(Strings), Name = "TicketApprovedTask", ShortName = "TicketApprovedTaskShort")]
        public bool ApprovedTask { get; set; } = false;

        [Display(Name = "Module")]
        public int? ModuleID { get; set; }

        private int? _remaningDays;

        [NotMapped]
       // [Column("RemaningDays")]
        [Column("+/-Days")]
        public int? RemaningDays
        {
            get
            {
                if (DueDate.HasValue)
                {
                    var baseDate = TargetDate.HasValue ? TargetDate.Value.Date : DateTime.Today.Date;
                    return (DueDate.Value.Date - baseDate).Days;
                }
                return _remaningDays;
            }
            set
            {
                _remaningDays = value;
            }
        }

        [NotMapped]
        public string ProjectColor { get; set; }

        [NotMapped]
        public string DueDateAsString
        {
            get
            {
                return DueDate.HasValue ? (DueDate.Value.TimeOfDay != TimeSpan.Zero ? DueDate.Value.ToString("dd/MM/yyyy hh:mm tt") : DueDate.Value.ToString("dd/MM/yyyy")) : string.Empty;
                //return DueDate.HasValue ? DueDate.Value.Date.ToShortDateString() : string.Empty;
            }
            set
            {
                if (string.IsNullOrEmpty((value ?? string.Empty).Trim()))
                {
                    this.DueDate = null;
                }
                else
                {
                    DateTime dt;
                    if (DateTime.TryParseExact(value, new[] { "dd/MM/yyyy", "d/M/yyyy", "MM/dd/yyyy", "M/d/yyyy", "yyyy-MM-dd" }, System.Globalization.CultureInfo.InvariantCulture, System.Globalization.DateTimeStyles.None, out dt))
                    {
                        this.DueDate = dt;
                    }
                    else if (DateTime.TryParse(value, out dt))
                    {
                        this.DueDate = dt;
                    }
                }
            }
        }

        [NotMapped]
        public bool IsDue
        {
            get
            {
                if (this.IsOpen && this.DueDate.HasValue)
                {
                    return this.DueDate.Value.DateTime.Date == DateTime.Today.Date;
                }

                return false;
            }
        }

        [NotMapped]
        public bool IsOverDue
        {
            get
            {
                if (this.IsOpen && this.DueDate.HasValue)
                {
                    return this.DueDate.Value.DateTime.Date < DateTime.Today.Date;
                }

                return false;
            }
        }

        [NotMapped]
        public string TargetDateAsString
        {
            get
            {
                return TargetDate.HasValue ? (TargetDate.Value.TimeOfDay != TimeSpan.Zero ? TargetDate.Value.ToString("dd/MM/yyyy hh:mm tt") : TargetDate.Value.ToString("dd/MM/yyyy")) : string.Empty;
                //return TargetDate.HasValue ? TargetDate.Value.Date.ToShortDateString() : string.Empty;
            }
            set
            {
                if (string.IsNullOrEmpty((value ?? string.Empty).Trim()))
                {
                    this.TargetDate = null;
                }
                else
                {
                    DateTime dt;
                    if (DateTime.TryParseExact(value, new[] { "dd/MM/yyyy", "d/M/yyyy", "MM/dd/yyyy", "M/d/yyyy", "yyyy-MM-dd" }, System.Globalization.CultureInfo.InvariantCulture, System.Globalization.DateTimeStyles.None, out dt))
                    {
                        this.TargetDate = dt;
                    }
                    else if (DateTime.TryParse(value, out dt))
                    {
                        this.TargetDate = dt;
                    }
                }
            }
        }

        [NotMapped]
        public string ReceivedDateAsString
        {
            get
            {
                return ReceivedDate.HasValue ? (ReceivedDate.Value.TimeOfDay != TimeSpan.Zero ? ReceivedDate.Value.ToString("dd/MM/yyyy hh:mm tt") : ReceivedDate.Value.ToString("dd/MM/yyyy")) : string.Empty;
            }
            set
            {
                if (string.IsNullOrEmpty((value ?? string.Empty).Trim()))
                {
                    this.ReceivedDate = null;
                }
                else
                {
                    DateTime dt;
                    if (DateTime.TryParseExact(value, new[] { "dd/MM/yyyy", "d/M/yyyy", "MM/dd/yyyy", "M/d/yyyy", "yyyy-MM-dd" }, System.Globalization.CultureInfo.InvariantCulture, System.Globalization.DateTimeStyles.None, out dt))
                    {
                        this.ReceivedDate = dt;
                    }
                    else if (DateTime.TryParse(value, out dt))
                    {
                        this.ReceivedDate = dt;
                    }
                }
            }
        }

        [NotMapped]
        public string ResolutionDateAsString
        {
            get
            {
                return ResolutionDate.HasValue ? (ResolutionDate.Value.TimeOfDay != TimeSpan.Zero ? ResolutionDate.Value.ToString("dd/MM/yyyy hh:mm tt") : ResolutionDate.Value.ToString("dd/MM/yyyy")) : string.Empty;
            }
            set
            {
                if (string.IsNullOrEmpty((value ?? string.Empty).Trim()))
                {
                    this.ResolutionDate = null;
                }
                else
                {
                    DateTime dt;
                    if (DateTime.TryParseExact(value, new[] { "dd/MM/yyyy", "d/M/yyyy", "MM/dd/yyyy", "M/d/yyyy", "yyyy-MM-dd" }, System.Globalization.CultureInfo.InvariantCulture, System.Globalization.DateTimeStyles.None, out dt))
                    {
                        this.ResolutionDate = dt;
                    }
                    else if (DateTime.TryParse(value, out dt))
                    {
                        this.ResolutionDate = dt;
                    }
                }
            }
        }

        private string _owner;

        [Required(ErrorMessageResourceName = "FieldRequired", ErrorMessageResourceType = typeof(Validation))]
        [StringLength(256, ErrorMessageResourceName = "FieldMaximumLength", ErrorMessageResourceType = typeof(Validation))]
        [Display(ResourceType = typeof(Strings), Name = "TicketOwner", ShortName = "TicketOwnerShort")]
        public string Owner
        {
            get
            {
                return _owner;
            }
            set
            {
                PreviousOwner = _owner;
                _owner = value;
            }
        }

        private string _assignedTo;

        [StringLength(256, ErrorMessageResourceName = "FieldMaximumLength", ErrorMessageResourceType = typeof(Validation))]
        [Display(ResourceType = typeof(Strings), Name = "TicketAssignedTo", ShortName = "TicketAssignedToShort")]
        public string AssignedTo
        {
            get
            {
                return _assignedTo;
            }
            set
            {
                PreviousAssignedUser = _assignedTo;
                _assignedTo = value;
            }
        }

        [Required(ErrorMessageResourceName = "FieldRequired", ErrorMessageResourceType = typeof(Validation))]
        [Display(ResourceType = typeof(Strings), Name = "TicketTicketStatus", ShortName = "TicketTicketStatusShort")]
        public TicketStatus TicketStatus { get; set; }

        [Display(ResourceType = typeof(Strings), Name = "TicketCurrentStatusDate", ShortName = "TicketCurrentStatusDateShort")]
        public DateTimeOffset CurrentStatusDate { get; set; }

        [Required(ErrorMessageResourceName = "FieldRequired", ErrorMessageResourceType = typeof(Validation))]
        [StringLength(256, ErrorMessageResourceName = "FieldMaximumLength", ErrorMessageResourceType = typeof(Validation))]
        [Display(ResourceType = typeof(Strings), Name = "TicketCurrentStatusSetBy", ShortName = "TicketCurrentStatusSetByShort")]
        public string CurrentStatusSetBy { get; set; }

        [Required(ErrorMessageResourceName = "FieldRequired", ErrorMessageResourceType = typeof(Validation))]
        [StringLength(256, ErrorMessageResourceName = "FieldMaximumLength", ErrorMessageResourceType = typeof(Validation))]
        [Display(ResourceType = typeof(Strings), Name = "TicketLastUpdateBy", ShortName = "TicketLastUpdateByShort")]
        public string LastUpdateBy { get; set; }

        [Display(ResourceType = typeof(Strings), Name = "TicketLastUpdateDate", ShortName = "TicketLastUpdateDateShort")]
        public DateTimeOffset LastUpdateDate { get; set; }

        [StringLength(25, ErrorMessageResourceName = "FieldMaximumLength", ErrorMessageResourceType = typeof(Validation))]
        [Display(ResourceType = typeof(Strings), Name = "TicketPriority", ShortName = "TicketPriorityShort")]
        public string Priority { get; set; }

        [Display(ResourceType = typeof(Strings), Name = "TicketAffectsCustomer", ShortName = "TicketAffectsCustomerShort")]
        public bool AffectsCustomer { get; set; }

        [Column(TypeName = "timestamp")]
        [MaxLength(8)]
        [Timestamp]
        public byte[] Version { get; set; }

        #region Parent Child relationship

        /// <summary>
        /// Parent Ticket Id (NULL = Main Ticket)
        /// </summary>
        public int? ParentTicketId { get; set; }

        /// <summary>
        /// Parent Ticket
        /// </summary>
        [ForeignKey(nameof(ParentTicketId))]
        public virtual Ticket ParentTicket { get; set; }

        /// <summary>
        /// Child Tickets
        /// </summary>
        public virtual ICollection<Ticket> ChildTickets { get; set; }

        [NotMapped]
        public bool IsParentTicket => ParentTicketId == null;

        [NotMapped]
        public bool IsSubTicket => ParentTicketId.HasValue;

        [NotMapped]
        public bool HasSubTickets => ChildTickets != null && ChildTickets.Any();

        #endregion Parent Child relationship

        public virtual Project Project { get; set; }

        public virtual ICollection<TicketEvent> TicketEvents { get; set; }

        public virtual ICollection<TicketTag> TicketTags { get; set; }

        public virtual ICollection<TicketSubscriber> TicketSubscribers { get; set; }

        [NotMapped]
        internal string PreviousOwner { get; set; }

        [NotMapped]
        internal string PreviousAssignedUser { get; set; }

        [NotMapped]
        public bool IsAssigned
        {
            get { return !string.IsNullOrEmpty(AssignedTo); }
        }

        [NotMapped]
        public bool IsOpen
        {
            get { return TicketStatus != TicketStatus.Resolved && TicketStatus != TicketStatus.Closed; }
        }

        public void EnsureSubscribers()
        {
            EnsureSubscriber(Owner);
            EnsureSubscriber(AssignedTo);
            EnsureSubscriber(PreviousOwner);
            EnsureSubscriber(PreviousAssignedUser);
        }

        private void EnsureSubscriber(string user)
        {
            if (user != null && TicketSubscribers.All(s => s.SubscriberId != user))
            {
                TicketSubscribers.Add(new TicketSubscriber() { SubscriberId = user });
            }
        }

        public TicketActivity GetAvailableActivites(string userId)
        {
            var isOwnedByMe = (Owner == userId);
            var isMoreInfo = (TicketStatus == TicketStatus.MoreInfo);
            var isAssignedToMe = (!string.IsNullOrEmpty(AssignedTo) && AssignedTo == userId);
            var isResolved = TicketStatus == TicketStatus.Resolved;
            var IsApprovedTask = ApprovedTask;
            var validActivities = TicketActivity.None;
            //var tdAccountManager = DependencyResolver.Current.GetService<TicketDeskAccountManager>();
            bool hasApprovePermission = TicketApprovalContext.HasApprovePermission ?? false;

            if (IsApprovedTask == false)
            {
                if (hasApprovePermission == true)
                {
                    validActivities |= TicketActivity.ApproveTask;
                }
                validActivities |= TicketActivity.Create;
            }
            else
            {
                if (TicketId == default(int))
                {
                    validActivities |= TicketActivity.Create | TicketActivity.CreateOnBehalfOf;
                }

                if (IsOpen)
                {
                    validActivities |= TicketActivity.SubTicket;
                }
                if (IsOpen || isResolved)
                {
                    validActivities |= TicketActivity.ModifyAttachments;
                }

                if (IsOpen || isResolved)
                {
                    if (isOwnedByMe || isAssignedToMe)
                    {
                        validActivities |= TicketActivity.EditTicketInfo;
                    }
                    if (isMoreInfo)
                    {
                        if (!isAssignedToMe)
                        {
                            validActivities |= TicketActivity.SupplyMoreInfo;
                        }
                        else
                        {
                            validActivities |= TicketActivity.CancelMoreInfo;
                        }
                    }
                    else //!moreInfo
                    {
                        validActivities |= TicketActivity.AddComment;
                        if (isAssignedToMe)
                        {
                            validActivities |= TicketActivity.Resolve | TicketActivity.RequestMoreInfo;
                        }
                    }
                }
                else //not open (resolved or closed)
                {
                    if (TicketStatus == TicketStatus.Closed || TicketStatus == TicketStatus.Resolved || IsLive)
                    {
                        validActivities |= TicketActivity.ReOpen;
                    }
                    if (IsLive == false)
                    {
                        validActivities |= TicketActivity.Live;
                    }
                }
                if (isResolved)
                {
                    if (isOwnedByMe)
                    {
                        validActivities |= TicketActivity.Close;
                    }
                }
                if (IsOpen || isResolved)
                {
                    if (IsAssigned)
                    {
                        if (!isAssignedToMe)
                        {
                            validActivities |= TicketActivity.ReAssign;
                        }
                    }
                    else//!assigned
                    {
                        validActivities |= TicketActivity.Assign;
                    }

                    if ((isAssignedToMe || isOwnedByMe) && !(isResolved && isOwnedByMe))
                    {
                        validActivities |= TicketActivity.ForceClose;
                    }

                    if (isAssignedToMe)
                    {
                        validActivities |= TicketActivity.Pass | TicketActivity.GiveUp;
                    }
                    else//!isAssignedToMe
                    {
                        validActivities |= TicketActivity.TakeOver;
                    }
                }
            }
            if (TicketApprovalContext.HasEditPermission ?? false)
            {
                validActivities |= TicketActivity.EditTicketInfo;
            }
            if (TicketApprovalContext.HasHoldPermission ?? false)
            {
                if (TicketStatus == TicketStatus.Hold)
                {
                    validActivities |= TicketActivity.UnHold;
                }
                else
                {
                    validActivities |= TicketActivity.Hold;
                }
            }
            return validActivities;
        }

        /// <summary>
        /// Performs an activity function on the ticket.
        /// </summary>
        /// <param name="ticketAction">The ticket action to perform.</param>
        public void PerformAction(Action<Ticket> ticketAction)
        {
            ticketAction(this);
        }

        [NotMapped]
        public int? TotalRecords { get; set; }

        [NotMapped]
        public string ProjectName { get; set; }
    }
}