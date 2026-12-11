using System;
using System.Collections.Generic;
using System.Configuration;
using System.Data;
using System.Data.SqlClient;
using System.Linq;
using System.Web.Mvc;
using TicketDesk.Domain;
using TicketDesk.Domain.Model;
using TicketDesk.Web.Client.Infrastructure.Filters;
using TicketDesk.Web.Client.Models;

namespace TicketDesk.Web.Client.Controllers
{
    public class ModulesController : Controller
    {
        // ─────────────────────────────────────────────
        // GET: Modules/Index
        // ─────────────────────────────────────────────
        [VgAuthorization]
        public ActionResult Index()
        {
            var context = DependencyResolver.Current.GetService<TdDomainContext>();
            var selectedProjectIds = AsyncHelper.RunSync(() => context.UserSettingsManager.GetUserSelectedProjectIdsAsync(context));
            int? selectedProjectId = null;
            if (selectedProjectIds != null && selectedProjectIds.Count == 1 && selectedProjectIds[0] > 0)
            {
                selectedProjectId = selectedProjectIds[0];
            }
            ViewBag.SelectedProjectId = selectedProjectId;

            var projectSelectList = RoleDropdownHelper.GetProjectList(null);
            if (projectSelectList != null)
            {
                if (selectedProjectId.HasValue)
                {
                    foreach (var item in projectSelectList)
                    {
                        if (item.Value == selectedProjectId.Value.ToString())
                        {
                            item.Selected = true;
                        }
                    }
                }
                else if (projectSelectList.Count() == 1)
                {
                    var single = projectSelectList.First();
                    single.Selected = true;
                    int pId;
                    if (int.TryParse(single.Value, out pId))
                    {
                        ViewBag.SelectedProjectId = pId;
                    }
                }
            }
            ViewBag.ProjectList = projectSelectList;
            ViewBag.IsMultiProject = true;
            ViewBag.HeaderList = RoleDropdownHelper.GetHeaderList();

            var model = new List<Mst_Module>();
            string connectionString = ConfigurationManager.ConnectionStrings["TicketDesk"].ConnectionString;

            using (SqlConnection con = new SqlConnection(connectionString))
            {
                SqlCommand cmd = new SqlCommand("usp_IdentityModule_List", con);
                cmd.CommandType = CommandType.StoredProcedure;
                con.Open();

                using (SqlDataReader dr = cmd.ExecuteReader())
                {
                    while (dr.Read())
                    {
                        string headerName = null;
                        if (dr["Headername"] != DBNull.Value)
                        {
                            string raw = dr["Headername"].ToString().Trim();
                            if (!string.IsNullOrEmpty(raw))
                                headerName = raw;
                        }

                        string projectName = null;
                        if (dr["ProjectName"] != DBNull.Value)
                        {
                            string raw = dr["ProjectName"].ToString().Trim();
                            if (!string.IsNullOrEmpty(raw))
                                projectName = raw;
                        }

                        model.Add(new Mst_Module
                        {
                            ID = Convert.ToInt32(dr["ID"]),
                            HeadGroup = dr["HeadGroup"] != DBNull.Value ? Convert.ToInt32(dr["HeadGroup"]) : (int?)null,
                            ProjectID = dr["ProjectID"] != DBNull.Value ? Convert.ToInt32(dr["ProjectID"]) : (int?)null,
                            DisplayOrder = dr["DisplayOrder"] != DBNull.Value ? Convert.ToInt32(dr["DisplayOrder"]) : (int?)null,
                            Name = dr["name"].ToString(),
                            HeaderName = headerName,
                            ProjectName = projectName
                        });
                    }
                }
            }

            if (selectedProjectId > 0)
            {
                model = model.Where(m => m.ProjectID == selectedProjectId).ToList();
            }

            return View(model);
        }

        [HttpPost]
        public ActionResult Create(Mst_Module module)
        {
            try
            {
                if (module == null || string.IsNullOrWhiteSpace(module.Name))
                {
                    return Json(new { success = false, message = "Module Name is required." });
                }

                string connectionString = ConfigurationManager.ConnectionStrings["TicketDesk"].ConnectionString;
                using (SqlConnection con = new SqlConnection(connectionString))
                {
                    SqlCommand cmd = new SqlCommand("usp_IdentityModule_Insert", con);
                    cmd.CommandType = CommandType.StoredProcedure;

                    cmd.Parameters.AddWithValue("@Name", module.Name.Trim());
                    cmd.Parameters.AddWithValue("@HeadGroup", (object)module.HeadGroup ?? DBNull.Value);
                    cmd.Parameters.AddWithValue("@ProjectID", (object)module.ProjectID ?? DBNull.Value);
                    cmd.Parameters.AddWithValue("@DisplayOrder", (object)module.DisplayOrder ?? DBNull.Value);

                    con.Open();
                    cmd.ExecuteNonQuery();
                }
                return Json(new { success = true, message = "Module created successfully." });
            }
            catch (Exception ex)
            {
                return Json(new { success = false, message = ex.Message });
            }
        }

        // ─────────────────────────────────────────────
        // POST: Modules/Edit
        // ─────────────────────────────────────────────
        [HttpPost]
        public ActionResult Edit(Mst_Module module)
        {
            try
            {
                if (module == null || module.ID <= 0)
                {
                    return Json(new { success = false, message = "Invalid module." });
                }

                if (string.IsNullOrWhiteSpace(module.Name))
                {
                    return Json(new { success = false, message = "Module Name is required." });
                }

                string connectionString = ConfigurationManager.ConnectionStrings["TicketDesk"].ConnectionString;
                using (SqlConnection con = new SqlConnection(connectionString))
                {
                    using (SqlCommand cmd = new SqlCommand("usp_IdentityModule_Update", con))
                    {
                        cmd.CommandType = CommandType.StoredProcedure;

                        cmd.Parameters.Add("@ID", SqlDbType.Int).Value = module.ID;
                        cmd.Parameters.Add("@Name", SqlDbType.NVarChar, 100).Value = module.Name.Trim();
                        cmd.Parameters.Add("@HeadGroup", SqlDbType.Int).Value = (object)module.HeadGroup ?? DBNull.Value;
                        cmd.Parameters.Add("@ProjectID", SqlDbType.Int).Value = (object)module.ProjectID ?? DBNull.Value;
                        cmd.Parameters.Add("@DisplayOrder", SqlDbType.Int).Value = (object)module.DisplayOrder ?? DBNull.Value;

                        con.Open();
                        cmd.ExecuteNonQuery();
                    }
                }

                return Json(new { success = true, message = "Module updated successfully." });
            }
            catch (Exception ex)
            {
                return Json(new { success = false, message = ex.Message });
            }
        }

        [HttpPost]
        public JsonResult GetModule(int id)
        {
            try
            {
                Mst_Module module = null;
                string connectionString = ConfigurationManager.ConnectionStrings["TicketDesk"].ConnectionString;
                using (SqlConnection con = new SqlConnection(connectionString))
                {
                    using (SqlCommand cmd = new SqlCommand("usp_IdentityModule_GetById", con))
                    {
                        cmd.CommandType = CommandType.StoredProcedure;
                        cmd.Parameters.Add("@ID", SqlDbType.Int).Value = id;
                        con.Open();
                        using (SqlDataReader dr = cmd.ExecuteReader())
                        {
                            if (dr.Read())
                            {
                                module = new Mst_Module
                                {
                                    ID = Convert.ToInt32(dr["ID"]),
                                    Name = dr["Name"].ToString(),
                                    HeadGroup = dr["HeadGroup"] != DBNull.Value ? Convert.ToInt32(dr["HeadGroup"]) : (int?)null,
                                    ProjectID = dr["ProjectID"] != DBNull.Value ? Convert.ToInt32(dr["ProjectID"]) : (int?)null,
                                    DisplayOrder = dr["DisplayOrder"] != DBNull.Value ? Convert.ToInt32(dr["DisplayOrder"]) : (int?)null
                                };
                            }
                        }
                    }
                }

                if (module == null)
                {
                    return Json(new { success = false, message = "Module not found." });
                }

                return Json(new { success = true, data = module });
            }
            catch (Exception ex)
            {
                return Json(new { success = false, message = "Error: " + ex.Message });
            }
        }

        // ─────────────────────────────────────────────
        // POST: Modules/Delete
        // ─────────────────────────────────────────────
        [HttpPost]
        public ActionResult Delete(int id)
        {
            try
            {
                if (id <= 0)
                {
                    return Json(new { success = false, message = "Invalid module." });
                }

                string connectionString = ConfigurationManager.ConnectionStrings["TicketDesk"].ConnectionString;
                using (SqlConnection con = new SqlConnection(connectionString))
                {
                    using (SqlCommand cmd = new SqlCommand("usp_IdentityModule_Delete", con))
                    {
                        cmd.CommandType = CommandType.StoredProcedure;
                        cmd.Parameters.Add("@ID", SqlDbType.Int).Value = id;
                        con.Open();
                        cmd.ExecuteNonQuery();
                    }
                }

                return Json(new { success = true, message = "Module deleted successfully." });
            }
            catch (Exception ex)
            {
                return Json(new { success = false, message = "Error: " + ex.Message });
            }
        }
    }
}