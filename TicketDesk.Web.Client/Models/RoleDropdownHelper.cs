using System.Collections.Generic;
using System.Linq;
using System.Web.Mvc;
using TicketDesk.Domain;
using TicketDesk.Domain.Model;

namespace TicketDesk.Web.Client.Models
{
    public static class RoleDropdownHelper
    {
        public static MultiSelectList GetCategoryList(IEnumerable<string> selectedCategories = null)
        {
            var context = DependencyResolver.Current.GetService<TdDomainContext>();

            var categories = context.TicketDeskSettings
                                    .GetCategoryList(false, null)
                                    .Cast<SelectListItem>()
                                    .ToList();

            return new MultiSelectList(
                categories,
                "Value",
                "Text",
                selectedCategories);
        }

        public static MultiSelectList GetProjectList(IEnumerable<int> selectedProjects = null)
        {
            var context = DependencyResolver.Current.GetService<TdDomainContext>();

            return new MultiSelectList(
                context.Projects.OrderBy(x => x.ProjectName).ToList(),
                "ProjectId",
                "ProjectName",
                selectedProjects);
        }

        public static MultiSelectList GetTicketTypeList(IEnumerable<string> selectedTicketTypes = null)
        {
            var context = DependencyResolver.Current.GetService<TdDomainContext>();

            var ticketTypes = context.TicketDeskSettings
                                    .GetTicketTypeList(false, null)
                                    .Cast<SelectListItem>()
                                    .ToList();

            return new MultiSelectList(
                ticketTypes,
                "Value",
                "Text",
                selectedTicketTypes);
        }

        public static MultiSelectList GetPriorityList(IEnumerable<string> selectedPriorities = null)
        {
            var context = DependencyResolver.Current.GetService<TdDomainContext>();

            var priorities = context.TicketDeskSettings
                                    .GetPriorityList(false, null)
                                    .Cast<SelectListItem>()
                                    .ToList();

            return new MultiSelectList(
                priorities,
                "Value",
                "Text",
                selectedPriorities);
        }

        //TODO: Added By Vishnu 13-08-2026
        public static MultiSelectList GetHeaderList(IEnumerable<int> selectedHeaders = null)
        {
            var context = DependencyResolver.Current.GetService<TdDomainContext>();
            return new MultiSelectList(
                context.Set<Mst_Header>().OrderBy(x => x.HeaderName).ToList(),
                "Id",
                "HeaderName",
                selectedHeaders);
        }
    }
}