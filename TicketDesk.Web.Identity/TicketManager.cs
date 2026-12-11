using Dapper;
using log4net;
using System;
using System.Collections.Generic;
using System.Configuration;
using System.Data;
using System.Data.SqlClient;
using System.Linq;
using System.Threading.Tasks;
using TicketDesk.Domain;
using TicketDesk.Domain.Model;
using TicketDesk.Domain.Model.ViewModel;
using TicketDesk.Web.Identity.Model;

namespace TicketDesk.Web.Identity
{
    public class TicketManager
    {
        private string _connectionString = ConfigurationManager.ConnectionStrings["TicketDesk"].ConnectionString;

        public TicketManager()
        { }

        public async Task<IPagedList<Ticket>> GetTicketsAsync(TicketSearchRequest request, ILog log)
        {
            try
            {
                string strMessage = " TicketManager " +  DateTime.UtcNow.Ticks.ToString() + " || GetTicketsAsync || ";
                using (var connection = new SqlConnection(_connectionString))
                {
                    var parameters = new DynamicParameters();

                    var effectiveListName = request.listName;

                    parameters.Add("@PageNumber", request.PageNumber);
                    parameters.Add("@PageSize", request.PageSize);
                    parameters.Add("@UserId", request.UserId);
                    parameters.Add("@FilterColumns", GetFilterTable(request.FilterColumns, effectiveListName).AsTableValuedParameter("dbo.FilterColumnType"));
                    parameters.Add("@SortColumns", GetSortTable(request.SortColumns).AsTableValuedParameter("dbo.SortColumnType"));
                    parameters.Add("@ListName", effectiveListName);

                    string spName = string.Equals(effectiveListName, "reports", StringComparison.OrdinalIgnoreCase) || string.Equals(effectiveListName, "reportstickets", StringComparison.OrdinalIgnoreCase)
                        ? "usp_GetReportsTickets"
                        : "usp_GetTickets_V1";


                    //Start: for Print Log
                    Common.generateline(log);
                    DataTable dtFilterColumn = GetFilterTable(request.FilterColumns, effectiveListName);
                    DataTable dtSortTable = GetSortTable(request.SortColumns);

                    string msg = strMessage + " storeProcedureName || GetTicketsAsync || FilterColumnType | Parameters : \r\n";
                    Common.GenerateTableVariableSql(dtFilterColumn, "dbo.FilterColumnType", "@FilterColumns", msg, log);

                    msg = strMessage + " storeProcedureName || GetTicketsAsync || SortColumnType | Parameters : \r\n";
                    Common.GenerateTableVariableSql(dtSortTable, "dbo.SortColumnType", "@SortColumns", msg, log);

                    string strDynParameters = Common.FormatSqlDynamicParameter(parameters);
                    log.Info(strMessage + " GetTicketsAsync || storeProcedureName || " + spName + " || Parameters || " + Environment.NewLine + strDynParameters);
                    //End: for Print Log



                    
                    var items = (await connection.QueryAsync<Ticket>(spName, parameters, commandType: CommandType.StoredProcedure)).ToList();

                    return new PagedList<Ticket>(
                            items,
                            items.FirstOrDefault()?.TotalRecords ?? 0,
                            request.PageNumber,
                            request.PageSize);
                }
            }
            catch (Exception ex)
            {
                log.Error(ex);
                throw;
            }
        }

        //TODO: Added By Vishnu 05-08-2026
        public async Task<IPagedList<Ticket>> GetExportTickets(TicketSearchRequest request, ILog log)
        {
            try
            {
                using (var connection = new SqlConnection(_connectionString))
                {
                    var parameters = new DynamicParameters();

                    var effectiveListName = request.listName;

                    parameters.Add("@PageNumber", request.PageNumber);
                    parameters.Add("@PageSize", request.PageSize);
                    parameters.Add("@UserId", request.UserId);
                    parameters.Add("@FilterColumns", GetFilterTable(request.FilterColumns, effectiveListName).AsTableValuedParameter("dbo.FilterColumnType"));
                    parameters.Add("@SortColumns", GetSortTable(request.SortColumns).AsTableValuedParameter("dbo.SortColumnType"));
                    parameters.Add("@ListName", effectiveListName);

                    var items = (await connection.QueryAsync<Ticket>("usp_GetExportTickets", parameters, commandType: CommandType.StoredProcedure)).ToList();
                    return new PagedList<Ticket>(
                            items,
                            items.FirstOrDefault()?.TotalRecords ?? 0,
                            request.PageNumber,
                            request.PageSize);
                }
            }
            catch (Exception ex)
            {
                log.Error(ex);
                throw;
            }
        }

        public async Task<int> GetIsAllowAsync(int ticketId, string assignedTo, string currentUserId)
        {
            using (var connection = new SqlConnection(_connectionString))
            {
                var parameters = new DynamicParameters();

                parameters.Add("@ticketId", ticketId);
                parameters.Add("@assignedTo", assignedTo);
                parameters.Add("@currentUserId", currentUserId);

                return await connection.ExecuteScalarAsync<int>("usp_GetIsAllow", parameters, commandType: CommandType.StoredProcedure);

            }
        }



        //public async Task<PagedList<Ticket>> GetTicketsAsync(TicketSearchRequest request)
        //{
        //    using var connection = new SqlConnection(_connectionString);

        //    var parameters = new DynamicParameters();
        //    parameters.Add("@PageNumber", request.PageNumber);
        //    parameters.Add("@PageSize", request.PageSize);

        //    parameters.Add("@FilterColumns",
        //        GetFilterTable(request.FilterColumns)
        //            .AsTableValuedParameter("dbo.FilterColumnType"));

        //    parameters.Add("@SortColumns",
        //        GetSortTable(request.SortColumns)
        //            .AsTableValuedParameter("dbo.SortColumnType"));

        //    var items = (await connection.QueryAsync<Ticket>(
        //        "usp_GetTickets",
        //        parameters,
        //        commandType: CommandType.StoredProcedure)).ToList();

        //    return new PagedResult<Ticket>
        //    {
        //        Items = items,
        //        TotalRecords = items.FirstOrDefault()?.TotalRecords ?? 0
        //    };
        //}

        #region Private method

        private static DataTable GetFilterTable(List<FilterColumn> filters, string listName)
        {
            var table = new DataTable();

                        table.Columns.Add("ColumnName", typeof(string));
            table.Columns.Add("Operator", typeof(string));
            table.Columns.Add("ColumnValue", typeof(string));

            var localFilters = new List<FilterColumn>(filters);

            // For all active work tabs: if no explicit status filter is present, NEVER show Closed tickets (status 3)
            bool isOpenWorkTab = string.Equals(listName, "opentickets", StringComparison.OrdinalIgnoreCase)
                              || string.Equals(listName, "unassigned", StringComparison.OrdinalIgnoreCase)
                              || string.Equals(listName, "mytickets", StringComparison.OrdinalIgnoreCase)
                              || string.Equals(listName, "assignedtome", StringComparison.OrdinalIgnoreCase);

            if (isOpenWorkTab)
            {
                var hasExplicitStatus = localFilters.Any(f => (f.ColumnName.Equals("TicketStatus", StringComparison.OrdinalIgnoreCase) 
                                                            || f.ColumnName.Equals("Tickets.TicketStatus", StringComparison.OrdinalIgnoreCase))
                                                            && !string.IsNullOrWhiteSpace(f.ColumnValue)
                                                            && !f.ColumnValue.Equals("Any", StringComparison.OrdinalIgnoreCase)
                                                            && !f.ColumnValue.Equals("ALL", StringComparison.OrdinalIgnoreCase));
                if (!hasExplicitStatus)
                {
                    table.Rows.Add("TicketStatus", "!=", "3");
                    table.Rows.Add("TicketStatus", "!=", "4");
                }

                if (string.Equals(listName, "unassigned", StringComparison.OrdinalIgnoreCase))
                {
                    // Strip any existing AssignedTo entries so the loop doesn't override tab logic
                    localFilters.RemoveAll(f => f.ColumnName.Equals("AssignedTo", StringComparison.OrdinalIgnoreCase)
                                             || f.ColumnName.Equals("Tickets.AssignedTo", StringComparison.OrdinalIgnoreCase));
                }
            }


            foreach (var item in localFilters)
            {
                if (item.ColumnName == "LiveDateRange")
                {
                    var dateRangeValue = item.ColumnValue;
                    if (!string.IsNullOrEmpty(dateRangeValue))
                    {
                        var parts = dateRangeValue.Split(new[] { " — ", " – ", " - ", "—", "–", " to " }, StringSplitOptions.RemoveEmptyEntries);
                        if (parts.Length == 1 && (dateRangeValue.Contains("—") || dateRangeValue.Contains("–")))
                        {
                            var dashIdx = dateRangeValue.IndexOfAny(new[] { '—', '–' });
                            if (dashIdx > 0)
                            {
                                parts = new[] { dateRangeValue.Substring(0, dashIdx).Trim(), dateRangeValue.Substring(dashIdx + 1).Trim() };
                            }
                        }

                        if (parts.Length == 2)
                        {
                            var startDateStr = parts[0].Replace("Date Range:", "").Trim();
                            var endDateStr = parts[1].Trim();

                            DateTime sDate, eDate;
                            if (DateTime.TryParse(startDateStr, System.Globalization.CultureInfo.InvariantCulture, System.Globalization.DateTimeStyles.None, out sDate) ||
                                DateTime.TryParse(startDateStr, out sDate))
                            {
                                startDateStr = sDate.ToString("yyyy-MM-dd");
                            }

                            if (DateTime.TryParse(endDateStr, System.Globalization.CultureInfo.InvariantCulture, System.Globalization.DateTimeStyles.None, out eDate) ||
                                DateTime.TryParse(endDateStr, out eDate))
                            {
                                endDateStr = eDate.ToString("yyyy-MM-dd");
                            }

                            table.Rows.Add("Tickets.TargetDate", ">=", startDateStr + " 00:00:00");
                            table.Rows.Add("Tickets.TargetDate", "<=", endDateStr + " 23:59:59");
                        }
                    }
                }
                else if (item.ColumnName == "ReportDateRange")
                {
                    var dateRangeValue = item.ColumnValue;
                    if (!string.IsNullOrEmpty(dateRangeValue))
                    {
                        var parts = dateRangeValue.Split(new[] { " — ", " – ", " - ", "—", "–", " to " }, StringSplitOptions.RemoveEmptyEntries);
                        if (parts.Length == 1 && (dateRangeValue.Contains("—") || dateRangeValue.Contains("–")))
                        {
                            var dashIdx = dateRangeValue.IndexOfAny(new[] { '—', '–' });
                            if (dashIdx > 0)
                            {
                                parts = new[] { dateRangeValue.Substring(0, dashIdx).Trim(), dateRangeValue.Substring(dashIdx + 1).Trim() };
                            }
                        }

                        if (parts.Length == 2)
                        {
                            var startDateStr = parts[0].Replace("Date Range:", "").Trim();
                            var endDateStr = parts[1].Trim();

                            DateTime sDate, eDate;
                            if (DateTime.TryParse(startDateStr, System.Globalization.CultureInfo.InvariantCulture, System.Globalization.DateTimeStyles.None, out sDate) ||
                                DateTime.TryParse(startDateStr, out sDate))
                            {
                                startDateStr = sDate.ToString("yyyy-MM-dd");
                            }

                            if (DateTime.TryParse(endDateStr, System.Globalization.CultureInfo.InvariantCulture, System.Globalization.DateTimeStyles.None, out eDate) ||
                                DateTime.TryParse(endDateStr, out eDate))
                            {
                                endDateStr = eDate.ToString("yyyy-MM-dd");
                            }

                            var dateTypeCol = localFilters.FirstOrDefault(f => f.ColumnName.Equals("DateType", StringComparison.OrdinalIgnoreCase));
                            var dateTypeVal = dateTypeCol != null ? Convert.ToString(dateTypeCol.ColumnValue) : "CreatedDate";

                            string targetSqlCol = "Tickets.CreatedDate";
                            if (string.Equals(dateTypeVal, "ApprovedDate", StringComparison.OrdinalIgnoreCase) || string.Equals(dateTypeVal, "ApprovedDateTime", StringComparison.OrdinalIgnoreCase))
                            {
                                targetSqlCol = "Tickets.ApprovedDateTime";
                            }
                            else if (string.Equals(dateTypeVal, "LiveDate", StringComparison.OrdinalIgnoreCase) || string.Equals(dateTypeVal, "TargetDate", StringComparison.OrdinalIgnoreCase))
                            {
                                targetSqlCol = "Tickets.TargetDate";
                            }

                            table.Rows.Add(targetSqlCol, ">=", startDateStr + " 00:00:00");
                            table.Rows.Add(targetSqlCol, "<=", endDateStr + " 23:59:59");
                        }
                    }
                }
                else if (item.ColumnName.Equals("DateType", StringComparison.OrdinalIgnoreCase) || item.ColumnName.Equals("IsReportFiltered", StringComparison.OrdinalIgnoreCase))
                {
                    continue;
                }
                else
                {
                    var colName = item.ColumnName;
                    var op = string.IsNullOrWhiteSpace(item.Operator) ? "=" : item.Operator;
                    var val = item.ColumnValue;

                    if ((colName.Equals("TicketStatus", StringComparison.OrdinalIgnoreCase) || colName.Equals("Tickets.TicketStatus", StringComparison.OrdinalIgnoreCase)) && !string.IsNullOrEmpty(val))
                    {
                        if (string.Equals(val, "Any", StringComparison.OrdinalIgnoreCase) || string.Equals(val, "ALL", StringComparison.OrdinalIgnoreCase))
                        {
                            bool isOpenTab = string.Equals(listName, "opentickets", StringComparison.OrdinalIgnoreCase)
                                          || string.Equals(listName, "unassigned", StringComparison.OrdinalIgnoreCase)
                                          || string.Equals(listName, "mytickets", StringComparison.OrdinalIgnoreCase)
                                          || string.Equals(listName, "assignedtome", StringComparison.OrdinalIgnoreCase);
                            if (isOpenTab && !table.AsEnumerable().Any(r => r.Field<string>("ColumnName").EndsWith("TicketStatus", StringComparison.OrdinalIgnoreCase)))
                            {
                                table.Rows.Add("TicketStatus", "!=", "3");
                                table.Rows.Add("TicketStatus", "!=", "4");
                            }
                            continue;
                        }


                        if (string.Equals(val, "none", StringComparison.OrdinalIgnoreCase))
                        {
                            table.Rows.Add(colName, "=", "-999");
                            continue;
                        }

                        if (val == "Closed" && op == "!=")
                        {
                            table.Rows.Add(colName, "!=", "3");
                            continue;
                        }


                        var statusParts = val.Split(new[] { ',' }, StringSplitOptions.RemoveEmptyEntries);
                        var mappedList = new List<string>();
                        foreach (var part in statusParts)
                        {
                            var trimmed = part.Trim();
                            if (string.Equals(trimmed, "Active", StringComparison.OrdinalIgnoreCase))
                                mappedList.Add(((int)TicketStatus.Active).ToString());
                            else if (string.Equals(trimmed, "MoreInfo", StringComparison.OrdinalIgnoreCase) || string.Equals(trimmed, "More Info", StringComparison.OrdinalIgnoreCase) || string.Equals(trimmed, "More Info.", StringComparison.OrdinalIgnoreCase) || string.Equals(trimmed, "MoreInfo.", StringComparison.OrdinalIgnoreCase))
                                mappedList.Add(((int)TicketStatus.MoreInfo).ToString());
                            else if (string.Equals(trimmed, "Resolved", StringComparison.OrdinalIgnoreCase))
                                mappedList.Add(((int)TicketStatus.Resolved).ToString());
                            else if (string.Equals(trimmed, "Closed", StringComparison.OrdinalIgnoreCase))
                                mappedList.Add(((int)TicketStatus.Closed).ToString());
                            else if (string.Equals(trimmed, "Hold", StringComparison.OrdinalIgnoreCase))   
                                mappedList.Add(((int)TicketStatus.Hold).ToString());
                            else if (int.TryParse(trimmed, out int numericStatus))
                                mappedList.Add(numericStatus.ToString());
                        }
                        if (mappedList.Any())
                        {
                            val = string.Join(",", mappedList);
                            op = mappedList.Count > 1 ? "IN" : "=";
                        }
                        else
                        {
                            continue;
                        }
                    }
                    else if (colName.Equals("Category", StringComparison.OrdinalIgnoreCase) || colName.Equals("Tickets.Category", StringComparison.OrdinalIgnoreCase))
                    {
                        if (string.Equals(val, "ALL", StringComparison.OrdinalIgnoreCase) || string.IsNullOrEmpty(val))
                        {
                            continue;
                        }

                        if (string.Equals(val, "none", StringComparison.OrdinalIgnoreCase))
                        {
                            table.Rows.Add(colName, "=", "__NONE__");
                            continue;
                        }

                        var catParts = val.Split(new[] { ',' }, StringSplitOptions.RemoveEmptyEntries)
                                          .Select(s => s.Trim())
                                          .Where(s => !s.Equals("ALL", StringComparison.OrdinalIgnoreCase))
                                          .ToList();

                        if (catParts.Count > 1)
                        {
                            val = string.Join(",", catParts);
                            op = "IN";
                        }
                        else if (catParts.Count == 1)
                        {
                            val = catParts[0];
                            op = "=";
                        }
                        else
                        {
                            continue;
                        }
                    }
                    else if (colName.Equals("Priority", StringComparison.OrdinalIgnoreCase) || colName.Equals("Tickets.Priority", StringComparison.OrdinalIgnoreCase))
                    {
                        if (string.Equals(val, "Any", StringComparison.OrdinalIgnoreCase) || string.Equals(val, "ALL", StringComparison.OrdinalIgnoreCase) || string.IsNullOrEmpty(val))
                        {
                            continue;
                        }

                        if (string.Equals(val, "none", StringComparison.OrdinalIgnoreCase))
                        {
                            table.Rows.Add(colName, "=", "__NONE__");
                            continue;
                        }

                        var priParts = val.Split(new[] { ',' }, StringSplitOptions.RemoveEmptyEntries)
                                          .Select(s => s.Trim())
                                          .Where(s => !s.Equals("Any", StringComparison.OrdinalIgnoreCase) && !s.Equals("ALL", StringComparison.OrdinalIgnoreCase))
                                          .ToList();

                        if (priParts.Count > 1)
                        {
                            val = string.Join(",", priParts);
                            op = "IN";
                        }
                        else if (priParts.Count == 1)
                        {
                            val = priParts[0];
                            op = "=";
                        }
                        else
                        {
                            continue;
                        }
                    }
                    else if (colName.Equals("Owner", StringComparison.OrdinalIgnoreCase) || colName.Equals("Tickets.Owner", StringComparison.OrdinalIgnoreCase))
                    {
                        if (string.Equals(val, "anyone", StringComparison.OrdinalIgnoreCase) || string.Equals(val, "ALL", StringComparison.OrdinalIgnoreCase) || string.IsNullOrEmpty(val))
                        {
                            continue;
                        }

                        if (string.Equals(val, "none", StringComparison.OrdinalIgnoreCase))
                        {
                            table.Rows.Add(colName, "=", "__NONE__");
                            continue;
                        }

                        var ownParts = val.Split(new[] { ',' }, StringSplitOptions.RemoveEmptyEntries)
                                          .Select(s => s.Trim())
                                          .Where(s => !s.Equals("anyone", StringComparison.OrdinalIgnoreCase) && !s.Equals("ALL", StringComparison.OrdinalIgnoreCase))
                                          .ToList();

                        if (ownParts.Count > 1)
                        {
                            val = string.Join(",", ownParts);
                            op = "IN";
                        }
                        else if (ownParts.Count == 1)
                        {
                            val = ownParts[0];
                            op = "=";
                        }
                        else
                        {
                            continue;
                        }
                    }
                    else if (colName.Equals("AssignedTo", StringComparison.OrdinalIgnoreCase) || colName.Equals("Tickets.AssignedTo", StringComparison.OrdinalIgnoreCase))
                    {
                        if (string.Equals(val, "anyone", StringComparison.OrdinalIgnoreCase) || string.Equals(val, "ALL", StringComparison.OrdinalIgnoreCase) || string.IsNullOrEmpty(val))
                        {
                            continue;
                        }

                        if (string.Equals(val, "none", StringComparison.OrdinalIgnoreCase))
                        {
                            table.Rows.Add(colName, "=", "__NONE__");
                            continue;
                        }

                        var asgnParts = val.Split(new[] { ',' }, StringSplitOptions.RemoveEmptyEntries)
                                           .Select(s => s.Trim())
                                           .Where(s => !s.Equals("anyone", StringComparison.OrdinalIgnoreCase) && !s.Equals("ALL", StringComparison.OrdinalIgnoreCase))
                                           .ToList();

                        if (asgnParts.Count > 1)
                        {
                            val = string.Join(",", asgnParts);
                            op = "IN";
                        }
                        else if (asgnParts.Count == 1)
                        {
                            val = asgnParts[0];
                            op = "=";
                        }
                        else
                        {
                            continue;
                        }
                    }

                    table.Rows.Add(colName, op, val ?? "");
                }
            }

            return table;
        }

        private static DataTable GetSortTable(List<SortColumn> sorts)
        {
            var table = new DataTable();

            table.Columns.Add("ColumnName", typeof(string));
            table.Columns.Add("SortDirection", typeof(string));

            foreach (var item in sorts)
            {
                table.Rows.Add(item.ColumnName, item.SortDirection);
            }

            return table;
        }


       
        #endregion Private method
    }
}