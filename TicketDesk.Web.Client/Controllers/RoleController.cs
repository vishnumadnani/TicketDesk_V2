using Newtonsoft.Json;
using System;
using System.Collections.Generic;
using System.Configuration;
using System.Data;
using System.Data.Entity.Infrastructure;
using System.Data.SqlClient;
using System.Linq;
using System.Web;
using System.Web.Mvc;
using TicketDesk.Domain;
using TicketDesk.Domain.Model;
using TicketDesk.Web.Client.Infrastructure.Filters;
using TicketDesk.Web.Client.Models;

namespace TicketDesk.Web.Client.Controllers
{
    
    public class RoleController : Controller
    {
        [VgAuthorization]
        public ActionResult Index()
        {
            var model = new List<RoleViewModel>();
            string connectionString = ConfigurationManager.ConnectionStrings["TicketDesk"].ConnectionString;
            using (SqlConnection con = new SqlConnection(connectionString))
            {
                SqlCommand cmd = new SqlCommand("usp_IdentityRoles_List", con);
                cmd.CommandType = CommandType.StoredProcedure;

                con.Open();

                SqlDataReader dr = cmd.ExecuteReader();

                while (dr.Read())
                {
                    model.Add(new RoleViewModel
                    {
                        Id = dr["Id"].ToString(),
                        Name = dr["Name"].ToString(),
                        DisplayName = dr["DisplayName"].ToString(),
                        Description = dr["Description"].ToString(),
                        Discriminator = dr["Discriminator"].ToString(),
                        IsDefault = Convert.ToBoolean(dr["IsDefault"])
                    });
                }
            }

            return View(model);
        }

        //[VgAuthorization]
        [HttpPost]
        public ActionResult Create(RoleViewModel model)
        {
            try
            {
                string connectionString = ConfigurationManager.ConnectionStrings["TicketDesk"].ConnectionString;

                using (SqlConnection con = new SqlConnection(connectionString))
                {
                    SqlCommand cmd = new SqlCommand("usp_IdentityRoles_Insert", con);
                    cmd.CommandType = CommandType.StoredProcedure;

                    cmd.Parameters.AddWithValue("@Name", model.Name ?? "");
                    cmd.Parameters.AddWithValue("@DisplayName", model.DisplayName ?? "");
                    cmd.Parameters.AddWithValue("@Description", model.Description ?? "");
                    cmd.Parameters.AddWithValue("@Discriminator", model.Discriminator ?? "");

                    con.Open();
                    cmd.ExecuteNonQuery();
                }

                return Json(new { success = true, message = "Role saved successfully." });
            }
            catch (Exception ex)
            {
                return Json(new { success = false, message = "Error: " + ex.Message });
            }
        }

        [HttpPost]
        public ActionResult GetRole(string id)
        {
            try
            {
                string connectionString = ConfigurationManager.ConnectionStrings["TicketDesk"].ConnectionString;
                RoleViewModel role = null;

                using (SqlConnection con = new SqlConnection(connectionString))
                {
                    SqlCommand cmd = new SqlCommand("usp_IdentityRoles_List", con);
                    cmd.CommandType = CommandType.StoredProcedure;

                    con.Open();

                    SqlDataReader dr = cmd.ExecuteReader();

                    while (dr.Read())
                    {
                        if (dr["Id"].ToString() == id)
                        {
                            role = new RoleViewModel
                            {
                                Id = dr["Id"].ToString(),
                                Name = dr["Name"].ToString(),
                                DisplayName = dr["DisplayName"].ToString(),
                                Description = dr["Description"].ToString(),
                                Discriminator = dr["Discriminator"].ToString(),
                                IsDefault = Convert.ToBoolean(dr["IsDefault"])
                            };
                            break;
                        }
                    }
                }

                if (role != null)
                {
                    return Json(new { success = true, data = role });
                }
                else
                {
                    return Json(new { success = false, message = "Role not found." });
                }
            }
            catch (Exception ex)
            {
                return Json(new { success = false, message = "Error: " + ex.Message });
            }
        }

        //[VgAuthorization]
        [HttpPost]
        public ActionResult Edit(RoleViewModel model)
        {
            try
            {
                string connectionString = ConfigurationManager.ConnectionStrings["TicketDesk"].ConnectionString;

                using (SqlConnection con = new SqlConnection(connectionString))
                {
                    SqlCommand cmd = new SqlCommand("usp_IdentityRoles_Update", con);
                    cmd.CommandType = CommandType.StoredProcedure;

                    cmd.Parameters.AddWithValue("@Id", model.Id ?? "");
                    cmd.Parameters.AddWithValue("@Name", model.Name ?? "");
                    cmd.Parameters.AddWithValue("@DisplayName", model.DisplayName ?? "");
                    cmd.Parameters.AddWithValue("@Description", model.Description ?? "");
                    cmd.Parameters.AddWithValue("@Discriminator", model.Discriminator ?? "");

                    con.Open();
                    cmd.ExecuteNonQuery();
                }

                return Json(new { success = true, message = "Role updated successfully." });
            }
            catch (Exception ex)
            {
                return Json(new { success = false, message = "Error: " + ex.Message });
            }
        }

        [VgAuthorization]
        [HttpPost]
        public ActionResult Delete(string id)
        {
            try
            {
                string connectionString = ConfigurationManager.ConnectionStrings["TicketDesk"].ConnectionString;
                var role = GetRoleById(id);

                if (role != null && role.IsDefault)
                {
                    return Json(new { success = false, message = "Default Administrator role cannot be deleted." });
                }


                using (SqlConnection con = new SqlConnection(connectionString))
                {
                    SqlCommand cmd = new SqlCommand("usp_IdentityRoles_Delete", con);
                    cmd.CommandType = CommandType.StoredProcedure;

                    cmd.Parameters.AddWithValue("@Id", id ?? "");

                    con.Open();
                    cmd.ExecuteNonQuery();
                }

                return Json(new { success = true, message = "Role deleted successfully." });
            }
            catch (Exception ex)
            {
                return Json(new { success = false, message = "Error: " + ex.Message });
            }
        }

        [VgAuthorization]
        //TODO: Make changes in logic by Vishnu 13-07-2026 to 21-07-2026
        public ActionResult RoleFeatures(string id)
        {
            try
            {
                if (string.IsNullOrEmpty(id))
                {
                    return HttpNotFound();
                }

                var role = GetRoleById(id);
                if (role == null)
                {
                    return HttpNotFound();
                }

                var roleFeatures = new List<RoleFeatureViewModel>();
                string connectionString = ConfigurationManager.ConnectionStrings["TicketDesk"].ConnectionString;

                using (SqlConnection con = new SqlConnection(connectionString))
                {
                    con.Open();

                    using (SqlCommand cmd = new SqlCommand("usp_IdentityRoleFeatures_List", con))
                    {
                        cmd.CommandType = CommandType.StoredProcedure;
                        cmd.Parameters.AddWithValue("@RoleId", id);
                        using (SqlDataReader dr = cmd.ExecuteReader())
                        {
                            while (dr.Read())
                            {
                                roleFeatures.Add(new RoleFeatureViewModel
                                {
                                    IdentityFeatureId = dr["IdentityFeatureId"].ToString(),
                                    FeatureName = dr["FeatureName"].ToString(),
                                    ParentFeatureId = dr.IsDBNull(dr.GetOrdinal("ParentFeatureId")) ? "" : dr["ParentFeatureId"].ToString(),
                                    Area = dr["Area"].ToString(),
                                    ControllerName = dr["ControllerName"].ToString(),
                                    ActionName = dr["ActionName"].ToString(),
                                    DisplayOrder = Convert.ToInt32(dr["DisplayOrder"]),
                                    RoleId = dr.IsDBNull(dr.GetOrdinal("RoleId")) ? "" : dr["RoleId"].ToString(),
                                    Visible = Convert.ToBoolean(dr["Visible"]),
                                    CanAdd = Convert.ToBoolean(dr["Add"]),
                                    CanEdit = Convert.ToBoolean(dr["Edit"]),
                                    CanDelete = Convert.ToBoolean(dr["Delete"])
                                });
                            }
                        }
                    }

                  //Get a particular roleId base details of Category, Projects, TicketType and Priority.
                    using (SqlCommand cmd = new SqlCommand("usp_GetRoleCategoryProject", con))
                    {
                        cmd.CommandType = CommandType.StoredProcedure;
                        cmd.Parameters.AddWithValue("@RoleId", id);
                        using (SqlDataReader dr = cmd.ExecuteReader())
                        {
                            if (dr.Read())
                            {
                                string categoriesCsv = dr["CategoryName"] as string ?? "";
                                string projectsCsv = dr["ProjectId"] as string ?? "";

                                ViewBag.SelectedCategoryIds = categoriesCsv
                                    .Split(new[] { ',' }, StringSplitOptions.RemoveEmptyEntries);
                                ViewBag.SelectedProjectIds = projectsCsv
                                    .Split(new[] { ',' }, StringSplitOptions.RemoveEmptyEntries);
                            }
                            else
                            {
                                ViewBag.SelectedCategoryIds = new string[0];
                                ViewBag.SelectedProjectIds = new string[0];
                            }
                        }
                    }

                    // Read TicketType and Priority directly from RoleCategoryProjectMappings via EF
                    // (SP may not return these columns, so EF is more reliable)
                    var domainContext = DependencyResolver.Current.GetService<TdDomainContext>();
                    var mapping = domainContext.RoleCategoryProjectMappings
                                    .FirstOrDefault(x => x.RoleId == id);

                    if (mapping != null)
                    {
                        ViewBag.SelectedTicketTypeIds = string.IsNullOrWhiteSpace(mapping.TicketType)
                            ? new string[0]
                            : mapping.TicketType.Split(new[] { ',' }, StringSplitOptions.RemoveEmptyEntries)
                                                 .Select(x => x.Trim()).ToArray();

                        ViewBag.SelectedPriorityIds = string.IsNullOrWhiteSpace(mapping.Priority)
                            ? new string[0]
                            : mapping.Priority.Split(new[] { ',' }, StringSplitOptions.RemoveEmptyEntries)
                                               .Select(x => x.Trim()).ToArray();
                    }
                    else
                    {
                        ViewBag.SelectedTicketTypeIds = new string[0];
                        ViewBag.SelectedPriorityIds = new string[0];
                    }
                }

                ViewBag.RoleName = role.Name;
                ViewBag.RoleDisplayName = role.DisplayName;
                ViewBag.RoleId = id;
                ViewBag.CategoryList = RoleDropdownHelper.GetCategoryList();
                ViewBag.ProjectList = RoleDropdownHelper.GetProjectList();
                ViewBag.TicketTypeList = RoleDropdownHelper.GetTicketTypeList();
                ViewBag.PriorityList = RoleDropdownHelper.GetPriorityList();

                return View(roleFeatures);
            }
            catch (Exception ex)
            {
                ViewBag.Error = "Error loading features: " + ex.Message;
                ViewBag.SelectedCategoryIds = new string[0];
                ViewBag.SelectedProjectIds = new string[0];
                ViewBag.SelectedTicketTypeIds = new string[0];
                ViewBag.SelectedPriorityIds = new string[0];
                return View(new List<RoleFeatureViewModel>());
            }
        }

        private RoleViewModel GetRoleById(string id)
        {
            string connectionString = ConfigurationManager.ConnectionStrings["TicketDesk"].ConnectionString;

            using (SqlConnection con = new SqlConnection(connectionString))
            {
                SqlCommand cmd = new SqlCommand("usp_IdentityRoles_GetById", con);
                cmd.CommandType = CommandType.StoredProcedure;

                cmd.Parameters.AddWithValue("@Id", id);

                con.Open();

                SqlDataReader dr = cmd.ExecuteReader();

                if (dr.Read())
                {
                    return new RoleViewModel
                    {
                        Id = dr["Id"].ToString(),
                        Name = dr["Name"].ToString(),
                        DisplayName = dr["DisplayName"].ToString(),
                        Description = dr["Description"].ToString(),
                        Discriminator = dr["Discriminator"].ToString(),
                        IsDefault = Convert.ToBoolean(dr["IsDefault"])
                    };
                }
            }

            return null;
        }
        [VgAuthorization]
        [HttpPost]
        public ActionResult SaveRoleFeatures(string roleId, string featuresJson, string[] selectedCategoryIds, string[] selectedProjectIds, string[] selectedTicketTypeIds = null, string[] selectedPriorityIds = null)
        {
            try
            {
                if (string.IsNullOrEmpty(roleId))
                    return Json(new { success = false, message = "RoleId is required." });

                var features = string.IsNullOrEmpty(featuresJson)
                    ? new List<RoleFeatureViewModel>()
                    : JsonConvert.DeserializeObject<List<RoleFeatureViewModel>>(featuresJson);

                List<string> cleanProjectIds = new List<string>();
                if (selectedProjectIds != null && selectedProjectIds.Length > 0)
                {
                    var domainContext = DependencyResolver.Current.GetService<TdDomainContext>();
                    var allProjects = domainContext.Projects.ToList();
                    var nameToIdMap = allProjects.ToDictionary(p => p.ProjectName.Trim(), p => p.ProjectId.ToString(), StringComparer.OrdinalIgnoreCase);
                    var validIdSet = new HashSet<string>(allProjects.Select(p => p.ProjectId.ToString()));

                    foreach (var rawProj in selectedProjectIds)
                    {
                        if (string.IsNullOrWhiteSpace(rawProj)) continue;
                        var trimmed = rawProj.Trim();
                        if (validIdSet.Contains(trimmed))
                        {
                            if (!cleanProjectIds.Contains(trimmed))
                            {
                                cleanProjectIds.Add(trimmed);
                            }
                        }
                        else if (nameToIdMap.ContainsKey(trimmed))
                        {
                            var idStr = nameToIdMap[trimmed];
                            if (!cleanProjectIds.Contains(idStr))
                            {
                                cleanProjectIds.Add(idStr);
                            }
                        }
                    }
                }

                string projectsCsv = string.Join(",", cleanProjectIds);
                string categoriesCsv = (selectedCategoryIds != null && selectedCategoryIds.Length > 0) ? string.Join(",", selectedCategoryIds) : "";
                string ticketTypesCsv = (selectedTicketTypeIds != null && selectedTicketTypeIds.Length > 0) ? string.Join(",", selectedTicketTypeIds) : "";
                string prioritiesCsv = (selectedPriorityIds != null && selectedPriorityIds.Length > 0) ? string.Join(",", selectedPriorityIds) : "";

                string connectionString = ConfigurationManager.ConnectionStrings["TicketDesk"].ConnectionString;

                using (SqlConnection con = new SqlConnection(connectionString))
                {
                    con.Open();
                    using (SqlTransaction tran = con.BeginTransaction())
                    {
                        using (SqlCommand cmd = new SqlCommand("usp_IdentityRoleFeatures_Save", con, tran))
                        {
                            cmd.CommandType = CommandType.StoredProcedure;
                            var pRoleId = cmd.Parameters.Add("@RoleId", SqlDbType.NVarChar, 128);
                            var pFeatureId = cmd.Parameters.Add("@IdentityFeatureId", SqlDbType.NVarChar, 128);
                            var pVisible = cmd.Parameters.Add("@Visible", SqlDbType.Bit);
                            var pAdd = cmd.Parameters.Add("@Add", SqlDbType.Bit);
                            var pEdit = cmd.Parameters.Add("@Edit", SqlDbType.Bit);
                            var pDelete = cmd.Parameters.Add("@Delete", SqlDbType.Bit);

                            pRoleId.Value = roleId;

                            foreach (var item in features)
                            {
                                pFeatureId.Value = item.IdentityFeatureId;
                                pVisible.Value = item.Visible;
                                pAdd.Value = item.CanAdd;
                                pEdit.Value = item.CanEdit;
                                pDelete.Value = item.CanDelete;
                                cmd.ExecuteNonQuery();
                            }
                        }

                        using (SqlCommand cmdMapping = new SqlCommand("usp_SaveRoleCategoryProject", con, tran))
                        {
                            cmdMapping.CommandType = CommandType.StoredProcedure;
                            cmdMapping.Parameters.AddWithValue("@RoleId", roleId);
                            cmdMapping.Parameters.AddWithValue("@Categories", categoriesCsv);
                            cmdMapping.Parameters.AddWithValue("@Projects", projectsCsv);
                            cmdMapping.Parameters.AddWithValue("@TicketType", ticketTypesCsv);
                            cmdMapping.Parameters.AddWithValue("@Priority", prioritiesCsv);

                            cmdMapping.ExecuteNonQuery();
                        }

                        tran.Commit();
                    }
                }

                return Json(new { success = true, message = "Saved successfully." });
            }
            catch (Exception ex)
            {
                return Json(new { success = false, message = ex.Message });
            }
        }

    }
}