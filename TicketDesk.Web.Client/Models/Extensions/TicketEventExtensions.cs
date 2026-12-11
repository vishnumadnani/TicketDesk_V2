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

using Ganss.Xss;
using System.Web;
using System.Web.Mvc;

using TicketDesk.Web.Client;
using TicketDesk.Web.Identity;
using TicketDesk.Web.Identity.Model;

namespace TicketDesk.Domain.Model
{
    public static class TicketEventExtensions
    {
        public static UserDisplayInfo GetEventByInfo(this TicketEvent ticketEvent)
        {
            var userManager = DependencyResolver.Current.GetService<TicketDeskUserManager>();
            return userManager.GetUserInfo(ticketEvent.EventBy);
        }

        public static HtmlString HtmlComment(this TicketEvent ticketEvent)
        {
            if (string.IsNullOrWhiteSpace(ticketEvent?.Comment))
            {
                return new HtmlString(string.Empty);
            }

            var content = (ticketEvent.IsHtml || ticketEvent.Comment.Contains("<")) ? ticketEvent.Comment : ticketEvent.Comment.HtmlFromMarkdown();
            var san = new HtmlSanitizer();
            // TODO: Added By Vishnu 07-10-2026
            // Allow image and video tags
            san.AllowedTags.Add("img");
            san.AllowedTags.Add("video");
            san.AllowedTags.Add("source");
            san.AllowedTags.Add("audio");

            san.AllowedAttributes.Add("controls");
            san.AllowedAttributes.Add("preload");
            san.AllowedAttributes.Add("type");
            san.AllowedAttributes.Add("playsinline");
            san.AllowedAttributes.Add("width");
            san.AllowedAttributes.Add("height");
            san.AllowedSchemes.Add("blob");

            // Allow image attributes
            san.AllowedAttributes.Add("src");
            san.AllowedAttributes.Add("style");
            san.AllowedAttributes.Add("class");
            san.AllowedAttributes.Add("alt");
            // Allow data: URLs
            san.AllowedSchemes.Add("data");
            san.AllowedSchemes.Add("http");
            san.AllowedSchemes.Add("https");

            //var content = ticketEvent.IsHtml ? ticketEvent.Comment : ticketEvent.Comment.HtmlFromMarkdown();
            var sanitizedContent = san.Sanitize(content);

            return new HtmlString(sanitizedContent);
        }
    }
}