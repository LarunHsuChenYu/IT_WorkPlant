using System;
using System.Collections.Generic;
using System.Data;
using System.Linq;
using System.Web.UI;
using System.Web.UI.WebControls;
using System.Configuration;
using System.Data.SqlClient;
using EIP_BW.Model;
using EIP_BW.UserControl.ProjectTracking2.Project;
using BW_Common;

namespace EIP_BW.EIP.HR
{
    public partial class MeetingRoomInfo : System.Web.UI.Page
    {
        private bool IsAuthorizedUser = false;

        protected void Page_Load(object sender, EventArgs e)
        {
            try
            {
#if DEBUG
                // Skip login check in DEBUG mode
                if (Session["UserId"] == null)
                {
                    Session["UserId"] = "ashton.hsu";
                }
#else
                // 檢查登入狀態
                string userId = (Session["UserId"] == null ? "" : Session["UserId"].ToString());
                if (string.IsNullOrEmpty(userId))
                {
                    Response.Redirect("../Login.aspx");
                    return;
                }
#endif

                // Check if language change is requested via QueryString
                string langFromQuery = Request.QueryString["lang"];
                if (!string.IsNullOrEmpty(langFromQuery))
                {
                    // Use Model class to change language
                    Model_ChangeLang.ChangeLanguage(langFromQuery, Session);
                    // Redirect to remove lang parameter from URL
                    Response.Redirect(Request.Path, false);
                    return;
                }

                string lang = Session["lang"] != null ? Session["lang"].ToString() : "en";
                Session["lang"] = lang;

                // 檢查權限（只有資訊或人資部門可以修改）
                CheckUserPermission();

                // 設定多語標籤（每次都要設定，因為語言可能改變）
                SetLabels();

                if (!IsPostBack)
                {
                    string sUserId = (Session["UserId"] == null ? "" : Session["UserId"].ToString());
                    string dept = GetDepartmentByUserId(sUserId);

                    if (lblUser != null)
                        lblUser.Text = sUserId;
                    if (lblDept != null)
                        lblDept.Text = string.IsNullOrEmpty(dept) ? "-" : dept;

                    LoadSiteCodes();
                }
                
                // 每次都要重新綁定 GridView，以便更新多語標題
                // 但如果是 PostBack 且是編輯相關的操作，不要重新綁定（避免覆蓋編輯狀態）
                if (!IsPostBack || ViewState["IsEditing"] == null || !(bool)ViewState["IsEditing"])
                {
                    BindGridView();
                }
            }
            catch (Exception ex)
            {
                // 記錄錯誤並顯示友善的錯誤訊息
                System.Diagnostics.Debug.WriteLine($"MeetingRoomInfo Page_Load Error: {ex.Message}");
                if (lblMessage != null)
                {
                    lblMessage.Text = GetLabel("error_loading");
                    lblMessage.CssClass = "alert alert-danger";
                    lblMessage.Visible = true;
                }
            }
        }

        /// <summary>
        /// 檢查用戶權限（只有資訊或人資部門可以修改）
        /// </summary>
        private void CheckUserPermission()
        {
            try
            {
                string userId = (Session["UserId"] == null ? "" : Session["UserId"].ToString());
                if (string.IsNullOrEmpty(userId))
                {
                    IsAuthorizedUser = false;
                    return;
                }

                string dept = GetDepartmentByUserId(userId);
                if (string.IsNullOrEmpty(dept))
                {
                    IsAuthorizedUser = false;
                    // 不在 Page_Load 時顯示訊息，避免控制項未初始化
                    return;
                }

                // 檢查是否為資訊或人資部門（不區分大小寫）
                string deptUpper = dept.ToUpper();
                IsAuthorizedUser = dept.Contains("資訊") || dept.Contains("人資") ||
                                  deptUpper.Contains("IT") || deptUpper.Contains("HR") ||
                                  deptUpper.Contains("INFORMATION") || deptUpper.Contains("HUMAN RESOURCE");
                
                // 調試用：記錄部門和權限狀態
                System.Diagnostics.Debug.WriteLine($"User: {userId}, Department: {dept}, IsAuthorized: {IsAuthorizedUser}");

                if (!IsAuthorizedUser)
                {
                    // 如果沒有權限，隱藏新增按鈕
                    if (btnAddNew != null)
                    {
                        btnAddNew.Visible = false;
                    }
                }
            }
            catch (Exception ex)
            {
                System.Diagnostics.Debug.WriteLine($"CheckUserPermission Error: {ex.Message}");
                IsAuthorizedUser = false;
                // 發生錯誤時，隱藏新增按鈕以確保安全
                if (btnAddNew != null)
                {
                    btnAddNew.Visible = false;
                }
            }
        }

        /// <summary>
        /// 從 BPM 系統獲取用戶的部門資訊（使用專案標準方法，與圖片中的 drBPMUserInfo 方法一致）
        /// </summary>
        private string GetDepartmentByUserId(string userId)
        {
            if (string.IsNullOrEmpty(userId))
            {
                return "";
            }

            string department = "";

            try
            {
                // 使用與圖片中 drBPMUserInfo 相同的方法
                string strConn = ConfigurationManager.ConnectionStrings["BPMDB"].ToString();
                string strSQL = BW_Common.Sys.SQLdrBPMUserInfo; //只取完全一致進行更新

                SqlParameter[] parameter = new SqlParameter[]{
                    new SqlParameter("@Account", userId.Trim())
                };
                DataTable dt = Common.SqlDb.ExecuteSql(strSQL, strConn, parameter);
                
                if (dt != null && dt.Rows.Count > 0)
                {
                    DataRow dr = dt.Rows[0];
                    department = dr["OUName"].ToString();
                }
            }
            catch
            {
                department = "";
            }

            // 如果從 BPM 找不到，嘗試從 HR_MeetingRoom 資料庫查詢（備用方案）
            if (string.IsNullOrEmpty(department))
            {
                try
                {
                    string hrConnStr = ConfigurationManager.ConnectionStrings["HR_MeetingRoom"] != null
                        ? ConfigurationManager.ConnectionStrings["HR_MeetingRoom"].ConnectionString
                        : "";

                    if (!string.IsNullOrEmpty(hrConnStr))
                    {
                        using (SqlConnection conn = new SqlConnection(hrConnStr))
                        {
                            string query = @"
                                SELECT TOP 1 DeptName
                                FROM Users
                                WHERE UserName = @UserName AND DeptName IS NOT NULL";

                            using (SqlCommand cmd = new SqlCommand(query, conn))
                            {
                                cmd.Parameters.AddWithValue("@UserName", userId);
                                conn.Open();
                                object result = cmd.ExecuteScalar();
                                if (result != null && result != DBNull.Value)
                                {
                                    department = result.ToString();
                                }
                            }
                        }
                    }
                }
                catch
                {
                    department = "";
                }
            }

            return department;
        }

        /// <summary>
        /// 載入廠區別列表
        /// </summary>
        private void LoadSiteCodes()
        {
            try
            {
                if (ddlSiteCode == null) return;

                ddlSiteCode.Items.Clear();
                ddlSiteCode.Items.Add(new ListItem(GetLabel("select"), ""));

                if (ConfigurationManager.ConnectionStrings["HR_MeetingRoom"] == null)
                {
                    System.Diagnostics.Debug.WriteLine("HR_MeetingRoom connection string not found in Web.config");
                    return;
                }

                string connStr = ConfigurationManager.ConnectionStrings["HR_MeetingRoom"].ConnectionString;
                if (string.IsNullOrEmpty(connStr))
                {
                    System.Diagnostics.Debug.WriteLine("HR_MeetingRoom connection string is empty");
                    return;
                }

                using (SqlConnection conn = new SqlConnection(connStr))
                {
                    string query = @"
                        SELECT DISTINCT SiteCode
                        FROM MeetingRoom_Info
                        WHERE SiteCode IS NOT NULL AND SiteCode != ''
                        ORDER BY SiteCode";

                    using (SqlCommand cmd = new SqlCommand(query, conn))
                    {
                        conn.Open();
                        using (SqlDataReader dr = cmd.ExecuteReader())
                        {
                            while (dr.Read())
                            {
                                ddlSiteCode.Items.Add(new ListItem(dr["SiteCode"].ToString(), dr["SiteCode"].ToString()));
                            }
                        }
                    }
                }
            }
            catch (Exception ex)
            {
                System.Diagnostics.Debug.WriteLine($"LoadSiteCodes Error: {ex.Message}");
                // 不拋出異常，讓頁面繼續載入
            }
        }

        /// <summary>
        /// 綁定 GridView
        /// </summary>
        private void BindGridView()
        {
            try
            {
                if (GridView1 == null) return;

                if (ConfigurationManager.ConnectionStrings["HR_MeetingRoom"] == null)
                {
                    System.Diagnostics.Debug.WriteLine("HR_MeetingRoom connection string not found in Web.config");
                    GridView1.DataSource = new DataTable();
                    GridView1.DataBind();
                    return;
                }

                string connStr = ConfigurationManager.ConnectionStrings["HR_MeetingRoom"].ConnectionString;
                if (string.IsNullOrEmpty(connStr))
                {
                    System.Diagnostics.Debug.WriteLine("HR_MeetingRoom connection string is empty");
                    GridView1.DataSource = new DataTable();
                    GridView1.DataBind();
                    return;
                }

                DataTable dt = new DataTable();

                using (SqlConnection conn = new SqlConnection(connStr))
                {
                    string query = @"
                        SELECT SiteCode, Room, RoomName, Capacity, IsActive, CreatedAt
                        FROM MeetingRoom_Info
                        ORDER BY SiteCode, Room";

                    using (SqlDataAdapter da = new SqlDataAdapter(query, conn))
                    {
                        da.Fill(dt);
                    }
                }

                GridView1.DataSource = dt;
                GridView1.DataBind();
            }
            catch (Exception ex)
            {
                System.Diagnostics.Debug.WriteLine($"BindGridView Error: {ex.Message}");
                // 設定空的 DataTable，避免 GridView 錯誤
                if (GridView1 != null)
                {
                    GridView1.DataSource = new DataTable();
                    GridView1.DataBind();
                }
            }
        }

        /// <summary>
        /// GridView RowDataBound 事件
        /// </summary>
        protected void GridView1_RowDataBound(object sender, GridViewRowEventArgs e)
        {
            if (e.Row.RowType == DataControlRowType.Header)
            {
                // 設定多語標題
                if (e.Row.Cells.Count >= 7)
                {
                    e.Row.Cells[0].Text = GetLabel("sitecode");
                    e.Row.Cells[1].Text = GetLabel("room");
                    e.Row.Cells[2].Text = GetLabel("roomname");
                    e.Row.Cells[3].Text = GetLabel("capacity");
                    e.Row.Cells[4].Text = GetLabel("status");
                    e.Row.Cells[5].Text = GetLabel("createdat");
                    e.Row.Cells[6].Text = GetLabel("actions");
                }
            }
            else if (e.Row.RowType == DataControlRowType.DataRow)
            {
                // 取得編輯和刪除按鈕
                Button btnEdit = (Button)e.Row.FindControl("btnEdit");
                Button btnDelete = (Button)e.Row.FindControl("btnDelete");

                // 如果沒有權限，隱藏編輯和刪除按鈕
                if (!IsAuthorizedUser)
                {
                    if (btnEdit != null) btnEdit.Visible = false;
                    if (btnDelete != null) btnDelete.Visible = false;
                }

                // 設定多語按鈕文字
                if (btnEdit != null)
                {
                    btnEdit.Text = GetLabel("edit");
                    btnEdit.UseSubmitBehavior = false; // 確保使用 ASP.NET PostBack
                }
                if (btnDelete != null)
                {
                    btnDelete.Text = GetLabel("delete");
                    btnDelete.UseSubmitBehavior = false; // 確保使用 ASP.NET PostBack
                }

                // 設定啟用狀態文字
                Label lblIsActive = (Label)e.Row.FindControl("lblIsActive");
                if (lblIsActive != null)
                {
                    bool isActive = Convert.ToBoolean(DataBinder.Eval(e.Row.DataItem, "IsActive"));
                    lblIsActive.Text = isActive ? GetLabel("active") : GetLabel("inactive");
                }

                // 設定編輯模式下的按鈕文字
                if (e.Row.RowState == DataControlRowState.Edit)
                {
                    Button btnUpdate = (Button)e.Row.FindControl("btnUpdate");
                    Button btnCancel = (Button)e.Row.FindControl("btnCancel");
                    if (btnUpdate != null)
                    {
                        btnUpdate.Text = GetLabel("update");
                        btnUpdate.UseSubmitBehavior = false; // 確保使用 ASP.NET PostBack
                    }
                    if (btnCancel != null)
                    {
                        btnCancel.Text = GetLabel("cancel");
                        btnCancel.UseSubmitBehavior = false; // 確保使用 ASP.NET PostBack
                    }
                }
            }
        }

        /// <summary>
        /// GridView RowCommand 事件
        /// </summary>
        protected void GridView1_RowCommand(object sender, GridViewCommandEventArgs e)
        {
            // 重新檢查權限（確保權限是最新的）
            CheckUserPermission();
            
            if (!IsAuthorizedUser)
            {
                ShowMessage(GetLabel("no_permission"), "danger");
                // UpdateMode 為 Always 時不需要手動調用 Update()
                return;
            }
            
            // 記錄命令名稱以便調試
            System.Diagnostics.Debug.WriteLine($"RowCommand: CommandName={e.CommandName}, CommandArgument={e.CommandArgument}");
        }

        /// <summary>
        /// GridView RowEditing 事件
        /// </summary>
        protected void GridView1_RowEditing(object sender, GridViewEditEventArgs e)
        {
            // 記錄編輯事件以便調試
            System.Diagnostics.Debug.WriteLine($"RowEditing: NewEditIndex={e.NewEditIndex}");
            
            // 重新檢查權限（確保權限是最新的）
            CheckUserPermission();
            
            if (!IsAuthorizedUser)
            {
                ShowMessage(GetLabel("no_permission"), "danger");
                GridView1.EditIndex = -1;
                BindGridView();
                // UpdateMode 為 Always 時不需要手動調用 Update()
                return;
            }

            try
            {
                GridView1.EditIndex = e.NewEditIndex;
                ViewState["IsEditing"] = true;
                BindGridView();
                
                // UpdateMode 為 Always 時，UpdatePanel 會自動更新，不需要手動調用 Update()
                System.Diagnostics.Debug.WriteLine($"RowEditing: Successfully set EditIndex to {e.NewEditIndex}");
            }
            catch (Exception ex)
            {
                System.Diagnostics.Debug.WriteLine($"RowEditing Error: {ex.Message}");
                System.Diagnostics.Debug.WriteLine($"RowEditing Error StackTrace: {ex.StackTrace}");
                ShowMessage(GetLabel("error_loading"), "danger");
            }
        }

        /// <summary>
        /// GridView RowCancelingEdit 事件
        /// </summary>
        protected void GridView1_RowCancelingEdit(object sender, GridViewCancelEditEventArgs e)
        {
            GridView1.EditIndex = -1;
            ViewState["IsEditing"] = false;
            BindGridView();
            // UpdateMode 為 Always 時不需要手動調用 Update()
        }

        /// <summary>
        /// GridView RowUpdating 事件
        /// </summary>
        protected void GridView1_RowUpdating(object sender, GridViewUpdateEventArgs e)
        {
            // 重新檢查權限（確保權限是最新的）
            CheckUserPermission();
            
            if (!IsAuthorizedUser)
            {
                ShowMessage(GetLabel("no_permission"), "danger");
                GridView1.EditIndex = -1;
                BindGridView();
                // UpdateMode 為 Always 時不需要手動調用 Update()
                return;
            }

            string siteCode = GridView1.DataKeys[e.RowIndex].Values["SiteCode"].ToString();
            string room = GridView1.DataKeys[e.RowIndex].Values["Room"].ToString();

            GridViewRow row = GridView1.Rows[e.RowIndex];
            TextBox txtRoomName = (TextBox)row.FindControl("txtRoomName");
            TextBox txtCapacity = (TextBox)row.FindControl("txtCapacity");
            CheckBox chkIsActive = (CheckBox)row.FindControl("chkIsActive");

            if (txtRoomName == null || txtCapacity == null || chkIsActive == null)
            {
                ShowMessage(GetLabel("cannot_get_form"), "danger");
                return;
            }

            string roomName = txtRoomName.Text.Trim();
            string capacityStr = txtCapacity.Text.Trim();

            if (string.IsNullOrEmpty(roomName))
            {
                ShowMessage(GetLabel("roomname_empty"), "danger");
                return;
            }

            if (!int.TryParse(capacityStr, out int capacity) || capacity <= 0)
            {
                ShowMessage(GetLabel("capacity_invalid"), "danger");
                return;
            }

            string connStr = ConfigurationManager.ConnectionStrings["HR_MeetingRoom"].ConnectionString;
            using (SqlConnection conn = new SqlConnection(connStr))
            {
                string query = @"
                    UPDATE MeetingRoom_Info
                    SET RoomName = @RoomName,
                        Capacity = @Capacity,
                        IsActive = @IsActive
                    WHERE SiteCode = @SiteCode AND Room = @Room";

                using (SqlCommand cmd = new SqlCommand(query, conn))
                {
                    cmd.Parameters.AddWithValue("@RoomName", roomName);
                    cmd.Parameters.AddWithValue("@Capacity", capacity);
                    cmd.Parameters.AddWithValue("@IsActive", chkIsActive.Checked ? 1 : 0);
                    cmd.Parameters.AddWithValue("@SiteCode", siteCode);
                    cmd.Parameters.AddWithValue("@Room", room);

                    conn.Open();
                    int result = cmd.ExecuteNonQuery();
                    if (result > 0)
                    {
                        ShowMessage(GetLabel("update_success"), "success");
                    }
                    else
                    {
                        ShowMessage(GetLabel("update_failed"), "danger");
                    }
                }
            }

            GridView1.EditIndex = -1;
            ViewState["IsEditing"] = false;
            BindGridView();
            // UpdateMode 為 Always 時不需要手動調用 Update()
        }

        /// <summary>
        /// GridView RowDeleting 事件
        /// </summary>
        protected void GridView1_RowDeleting(object sender, GridViewDeleteEventArgs e)
        {
            if (!IsAuthorizedUser)
            {
                ShowMessage(GetLabel("no_permission"), "danger");
                return;
            }

            string siteCode = GridView1.DataKeys[e.RowIndex].Values["SiteCode"].ToString();
            string room = GridView1.DataKeys[e.RowIndex].Values["Room"].ToString();

            string connStr = ConfigurationManager.ConnectionStrings["HR_MeetingRoom"].ConnectionString;
            using (SqlConnection conn = new SqlConnection(connStr))
            {
                string query = @"
                    DELETE FROM MeetingRoom_Info
                    WHERE SiteCode = @SiteCode AND Room = @Room";

                using (SqlCommand cmd = new SqlCommand(query, conn))
                {
                    cmd.Parameters.AddWithValue("@SiteCode", siteCode);
                    cmd.Parameters.AddWithValue("@Room", room);

                    conn.Open();
                    int result = cmd.ExecuteNonQuery();
                    if (result > 0)
                    {
                        ShowMessage(GetLabel("delete_success"), "success");
                    }
                    else
                    {
                        ShowMessage(GetLabel("delete_failed"), "danger");
                    }
                }
            }

            BindGridView();
            // UpdateMode 為 Always 時不需要手動調用 Update()
        }

        /// <summary>
        /// 新增按鈕點擊事件
        /// </summary>
        protected void btnAddNew_Click(object sender, EventArgs e)
        {
            if (!IsAuthorizedUser)
            {
                ShowMessage(GetLabel("no_permission"), "danger");
                return;
            }

            pnlAddEdit.Visible = true;
            lblFormTitle.Text = GetLabel("addnew");
            txtRoom.Text = "";
            txtRoomName.Text = "";
            txtCapacity.Text = "";
            chkIsActive.Checked = true;
            ddlSiteCode.SelectedIndex = 0;
        }

        /// <summary>
        /// 儲存按鈕點擊事件
        /// </summary>
        protected void btnSave_Click(object sender, EventArgs e)
        {
            if (!IsAuthorizedUser)
            {
                ShowMessage(GetLabel("no_permission"), "danger");
                return;
            }

            string siteCode = ddlSiteCode.SelectedValue;
            string room = txtRoom.Text.Trim();
            string roomName = txtRoomName.Text.Trim();
            string capacityStr = txtCapacity.Text.Trim();

            // 驗證
            if (string.IsNullOrEmpty(siteCode))
            {
                ShowMessage(GetLabel("select_sitecode"), "danger");
                return;
            }

            if (string.IsNullOrEmpty(room))
            {
                ShowMessage(GetLabel("enter_roomcode"), "danger");
                return;
            }

            if (string.IsNullOrEmpty(roomName))
            {
                ShowMessage(GetLabel("enter_roomname"), "danger");
                return;
            }

            if (!int.TryParse(capacityStr, out int capacity) || capacity <= 0)
            {
                ShowMessage(GetLabel("capacity_invalid"), "danger");
                return;
            }

            // 檢查是否已存在
            string connStr = ConfigurationManager.ConnectionStrings["HR_MeetingRoom"].ConnectionString;
            using (SqlConnection conn = new SqlConnection(connStr))
            {
                // 先檢查是否已存在
                string checkQuery = @"
                    SELECT COUNT(*) FROM MeetingRoom_Info
                    WHERE SiteCode = @SiteCode AND Room = @Room";

                using (SqlCommand checkCmd = new SqlCommand(checkQuery, conn))
                {
                    checkCmd.Parameters.AddWithValue("@SiteCode", siteCode);
                    checkCmd.Parameters.AddWithValue("@Room", room);
                    conn.Open();
                    int count = (int)checkCmd.ExecuteScalar();
                    if (count > 0)
                    {
                        ShowMessage(GetLabel("room_exists"), "danger");
                        return;
                    }
                }

                // 新增
                string insertQuery = @"
                    INSERT INTO MeetingRoom_Info (SiteCode, Room, RoomName, Capacity, IsActive, CreatedAt)
                    VALUES (@SiteCode, @Room, @RoomName, @Capacity, @IsActive, GETDATE())";

                using (SqlCommand cmd = new SqlCommand(insertQuery, conn))
                {
                    cmd.Parameters.AddWithValue("@SiteCode", siteCode);
                    cmd.Parameters.AddWithValue("@Room", room);
                    cmd.Parameters.AddWithValue("@RoomName", roomName);
                    cmd.Parameters.AddWithValue("@Capacity", capacity);
                    cmd.Parameters.AddWithValue("@IsActive", chkIsActive.Checked ? 1 : 0);

                    int result = cmd.ExecuteNonQuery();
                    if (result > 0)
                    {
                        ShowMessage(GetLabel("add_success"), "success");
                        pnlAddEdit.Visible = false;
                        BindGridView();
                        // UpdateMode 為 Always 時不需要手動調用 Update()
                    }
                    else
                    {
                        ShowMessage(GetLabel("add_failed"), "danger");
                    }
                }
            }
        }

        /// <summary>
        /// 取消按鈕點擊事件
        /// </summary>
        protected void btnCancel_Click(object sender, EventArgs e)
        {
            pnlAddEdit.Visible = false;
        }

        /// <summary>
        /// 顯示訊息
        /// </summary>
        private void ShowMessage(string message, string alertType)
        {
            lblMessage.Text = message;
            lblMessage.CssClass = $"alert alert-{alertType}";
            lblMessage.Visible = true;

            // 轉換 alertType 為 SweetAlert2 的 icon 類型
            string icon = "info";
            if (alertType == "success") icon = "success";
            else if (alertType == "danger" || alertType == "error") icon = "error";
            else if (alertType == "warning") icon = "warning";
            else icon = "info";

            // 轉義單引號，避免 JavaScript 錯誤
            string escapedMessage = message.Replace("'", "\\'").Replace("\r\n", "\\n").Replace("\n", "\\n");

            string script = $@"
                Swal.fire({{
                    icon: '{icon}',
                    title: '{escapedMessage}',
                    showConfirmButton: true,
                    timer: 3000
                }});
            ";
            ScriptManager.RegisterStartupScript(this, this.GetType(), "ShowMessage", script, true);
        }

        /// <summary>
        /// 設定所有多語標籤
        /// </summary>
        private void SetLabels()
        {
            if (lblTitle != null) lblTitle.Text = GetLabel("title");
            if (lblRoomList != null) lblRoomList.Text = GetLabel("roomlist");
            if (btnAddNew != null) btnAddNew.Text = GetLabel("addnew");
            if (lblFormTitle != null) lblFormTitle.Text = GetLabel("addnew");
            if (lblSiteCodeLabel != null) lblSiteCodeLabel.Text = GetLabel("sitecode");
            if (lblRoomCodeLabel != null) lblRoomCodeLabel.Text = GetLabel("room");
            if (lblRoomNameLabel != null) lblRoomNameLabel.Text = GetLabel("roomname");
            if (lblCapacityLabel != null) lblCapacityLabel.Text = GetLabel("capacity");
            if (lblStatusLabel != null) lblStatusLabel.Text = GetLabel("status");
            if (btnSave != null) btnSave.Text = GetLabel("save");
            if (btnCancel != null) btnCancel.Text = GetLabel("cancel");
        }

        /// <summary>
        /// 取得多語標籤
        /// </summary>
        private string GetLabel(string key)
        {
            string lang = Session["lang"]?.ToString() ?? "en";

            Dictionary<string, string> en = new Dictionary<string, string>
            {
                ["title"] = "Meeting Room Information Management",
                ["roomlist"] = "Room List",
                ["addnew"] = "Add New Room",
                ["sitecode"] = "Site",
                ["room"] = "Room Code",
                ["roomname"] = "Room Name",
                ["capacity"] = "Capacity",
                ["status"] = "Status",
                ["createdat"] = "Created At",
                ["actions"] = "Actions",
                ["edit"] = "Edit",
                ["delete"] = "Delete",
                ["update"] = "Update",
                ["cancel"] = "Cancel",
                ["save"] = "Save",
                ["active"] = "Active",
                ["inactive"] = "Inactive",
                ["required"] = "*",
                ["select"] = "---Please Select---",
                ["error_loading"] = "An error occurred while loading the page. Please contact the system administrator.",
                ["no_permission"] = "You do not have permission to perform this operation.",
                ["cannot_get_form"] = "Unable to get form data.",
                ["roomname_empty"] = "Room name cannot be empty.",
                ["capacity_invalid"] = "Capacity must be a number greater than 0.",
                ["update_success"] = "Update successful!",
                ["update_failed"] = "Update failed. Room not found.",
                ["delete_success"] = "Delete successful!",
                ["delete_failed"] = "Delete failed. Room not found.",
                ["select_sitecode"] = "Please select Site.",
                ["enter_roomcode"] = "Please enter Room Code.",
                ["enter_roomname"] = "Please enter Room Name.",
                ["room_exists"] = "This Site and Room Code already exists. Please use Edit to modify.",
                ["add_success"] = "Add successful!",
                ["add_failed"] = "Add failed."
            };

            Dictionary<string, string> th = new Dictionary<string, string>
            {
                ["title"] = "จัดการข้อมูลห้องประชุม",
                ["roomlist"] = "รายการห้อง",
                ["addnew"] = "เพิ่มห้องใหม่",
                ["sitecode"] = "ไซต์",
                ["room"] = "รหัสห้อง",
                ["roomname"] = "ชื่อห้อง",
                ["capacity"] = "ความจุ",
                ["status"] = "สถานะ",
                ["createdat"] = "สร้างเมื่อ",
                ["actions"] = "การดำเนินการ",
                ["edit"] = "แก้ไข",
                ["delete"] = "ลบ",
                ["update"] = "อัพเดต",
                ["cancel"] = "ยกเลิก",
                ["save"] = "บันทึก",
                ["active"] = "ใช้งาน",
                ["inactive"] = "ไม่ใช้งาน",
                ["required"] = "*",
                ["select"] = "---กรุณาเลือก---",
                ["error_loading"] = "เกิดข้อผิดพลาดขณะโหลดหน้า กรุณาติดต่อผู้ดูแลระบบ",
                ["no_permission"] = "คุณไม่มีสิทธิ์ในการดำเนินการนี้",
                ["cannot_get_form"] = "ไม่สามารถดึงข้อมูลฟอร์มได้",
                ["roomname_empty"] = "ชื่อห้องไม่สามารถว่างได้",
                ["capacity_invalid"] = "ความจุต้องเป็นตัวเลขที่มากกว่า 0",
                ["update_success"] = "อัพเดตสำเร็จ!",
                ["update_failed"] = "อัพเดตไม่สำเร็จ ไม่พบห้อง",
                ["delete_success"] = "ลบสำเร็จ!",
                ["delete_failed"] = "ลบไม่สำเร็จ ไม่พบห้อง",
                ["select_sitecode"] = "กรุณาเลือกไซต์",
                ["enter_roomcode"] = "กรุณากรอกรหัสห้อง",
                ["enter_roomname"] = "กรุณากรอกชื่อห้อง",
                ["room_exists"] = "ไซต์และรหัสห้องนี้มีอยู่แล้ว กรุณาใช้การแก้ไขเพื่อแก้ไข",
                ["add_success"] = "เพิ่มสำเร็จ!",
                ["add_failed"] = "เพิ่มไม่สำเร็จ"
            };

            Dictionary<string, string> zh = new Dictionary<string, string>
            {
                ["title"] = "會議室資訊維護",
                ["roomlist"] = "會議室列表",
                ["addnew"] = "新增會議室",
                ["sitecode"] = "廠區別",
                ["room"] = "會議室代碼",
                ["roomname"] = "會議室名稱",
                ["capacity"] = "容量",
                ["status"] = "啟用狀態",
                ["createdat"] = "建立時間",
                ["actions"] = "操作",
                ["edit"] = "編輯",
                ["delete"] = "刪除",
                ["update"] = "更新",
                ["cancel"] = "取消",
                ["save"] = "儲存",
                ["active"] = "啟用",
                ["inactive"] = "停用",
                ["required"] = "*",
                ["select"] = "---請選擇---",
                ["error_loading"] = "載入頁面時發生錯誤，請聯繫系統管理員。",
                ["no_permission"] = "您沒有權限執行此操作。",
                ["cannot_get_form"] = "無法取得表單資料。",
                ["roomname_empty"] = "會議室名稱不能為空。",
                ["capacity_invalid"] = "容量必須是大於 0 的數字。",
                ["update_success"] = "更新成功！",
                ["update_failed"] = "更新失敗，找不到指定的會議室。",
                ["delete_success"] = "刪除成功！",
                ["delete_failed"] = "刪除失敗，找不到指定的會議室。",
                ["select_sitecode"] = "請選擇廠區別。",
                ["enter_roomcode"] = "請輸入會議室代碼。",
                ["enter_roomname"] = "請輸入會議室名稱。",
                ["room_exists"] = "此廠區別和會議室代碼已存在，請使用編輯功能修改。",
                ["add_success"] = "新增成功！",
                ["add_failed"] = "新增失敗。"
            };

            Dictionary<string, string> vn = new Dictionary<string, string>
            {
                ["title"] = "Quản lý thông tin phòng họp",
                ["roomlist"] = "Danh sách phòng",
                ["addnew"] = "Thêm phòng mới",
                ["sitecode"] = "Khu vực",
                ["room"] = "Mã phòng",
                ["roomname"] = "Tên phòng",
                ["capacity"] = "Sức chứa",
                ["status"] = "Trạng thái",
                ["createdat"] = "Tạo lúc",
                ["actions"] = "Hành động",
                ["edit"] = "Chỉnh sửa",
                ["delete"] = "Xóa",
                ["update"] = "Cập nhật",
                ["cancel"] = "Hủy",
                ["save"] = "Lưu",
                ["active"] = "Kích hoạt",
                ["inactive"] = "Vô hiệu",
                ["required"] = "*",
                ["select"] = "---Vui lòng chọn---",
                ["error_loading"] = "Đã xảy ra lỗi khi tải trang. Vui lòng liên hệ quản trị viên hệ thống.",
                ["no_permission"] = "Bạn không có quyền thực hiện thao tác này.",
                ["cannot_get_form"] = "Không thể lấy dữ liệu biểu mẫu.",
                ["roomname_empty"] = "Tên phòng không thể để trống.",
                ["capacity_invalid"] = "Sức chứa phải là số lớn hơn 0.",
                ["update_success"] = "Cập nhật thành công!",
                ["update_failed"] = "Cập nhật thất bại. Không tìm thấy phòng.",
                ["delete_success"] = "Xóa thành công!",
                ["delete_failed"] = "Xóa thất bại. Không tìm thấy phòng.",
                ["select_sitecode"] = "Vui lòng chọn Khu vực.",
                ["enter_roomcode"] = "Vui lòng nhập Mã phòng.",
                ["enter_roomname"] = "Vui lòng nhập Tên phòng.",
                ["room_exists"] = "Khu vực và Mã phòng này đã tồn tại. Vui lòng sử dụng Chỉnh sửa để sửa đổi.",
                ["add_success"] = "Thêm thành công!",
                ["add_failed"] = "Thêm thất bại."
            };

            Dictionary<string, string> dict;
            if (lang == "zh")
            {
                dict = zh;
            }
            else if (lang == "th")
            {
                dict = th;
            }
            else if (lang == "vn")
            {
                dict = vn;
            }
            else
            {
                dict = en;
            }

            return dict.ContainsKey(key) ? dict[key] : key;
        }
    }
}
