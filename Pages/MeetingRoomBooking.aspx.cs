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
    enum ErrorCode
    {
        CancelFailed,
        UserNotFound,
        InvalidTimeFormat,
        RoomNotSelected,
        EndBeforeStart,
        BookingNotFound,
        InvalidDate,
        SiteCodeNotSelected,
        SiteCodeRequired,
        NoValidTimeSlots,
        ConflictingTimeSlots,
        SiteCodeNotFound
    }

    public partial class MeetingRoomBooking : Page
    {


        protected void Page_Load(object sender, EventArgs e)
        {
#if DEBUG
            // Skip login check in DEBUG mode
            if (Session["UserId"] == null)
            {
                Session["UserId"] = "ashton.hsu";
            }
#else
            // 與其他頁面一致的 UserId 檢查方式
            string userId = (Session["UserId"] == null ? "" : Session["UserId"].ToString());
            if (userId == "")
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
            Session["lang"] = lang; // ถ้ายังไม่มี ให้เซ็ตเลย

            GridView1.RowCommand += GridView1_RowCommand;
            GridView2.RowDataBound += GridView2_RowDataBound;

            // 恢復 Tab 狀態
            if (!IsPostBack && hfActiveTab.Value != "")
            {
                string script = $@"
                    setTimeout(function() {{
                        var tabButton = document.querySelector('[data-bs-target=""#{hfActiveTab.Value}""]');
                        if (tabButton) {{
                            var tab = new bootstrap.Tab(tabButton);
                            tab.show();
                        }}
                    }}, 100);
                ";
                ScriptManager.RegisterStartupScript(this, this.GetType(), "RestoreTab", script, true);
            }

            if (!IsPostBack)
            {
                lblTitle.Text = GetLabel("title");
                lblDateLabel.Text = GetLabel("date");
                lblSiteCodeLabel.Text = GetLabel("sitecode");
                lblRoomLabel.Text = GetLabel("room");
                submitButton.Text = GetLabel("bookroom");
                btnEditMode.Text = GetLabel("edit");
                btnExitEditMode.Text = GetLabel("exit");
                lblSummary.Text = GetLabel("summary");
                btnExport.Text = GetLabel("export");
                lblStartLabel.Text = GetLabel("start");
                lblEndLabel.Text = GetLabel("end");
                lblActionsLabel.Text = GetLabel("actions");
                lblSummaryDate.Text = GetLabel("date");
                lblSummaryDept.Text = GetLabel("department");
                lblSummaryRoom.Text = GetLabel("room");
                lblSummaryStart.Text = GetLabel("start");
                lblSummaryEnd.Text = GetLabel("end");
                
                // 月報表標籤
                lblTabCalendar.Text = GetLabel("calendarview");
                lblTabReport.Text = GetLabel("monthlyreport");
                lblReportMonth.Text = GetLabel("month");
                lblReportRoom.Text = GetLabel("room");


                UpdateStartTimeList();
                UpdateEndTimeList();
                UpdateSiteCodeList();
                UpdateRoomList();
                
                // 初始化年月下拉選單
                InitializeYearMonthDropdowns();
                
                // 初始化月報表的下拉選單
                InitializeReportControls();
                BindMonthlyReport();

                Calendar1.SelectedDate = DateTime.Today;
                Calendar1.VisibleDate = DateTime.Today;

                string sUserId = (Session["UserId"] == null ? "" : Session["UserId"].ToString());
                string dept = GetDepartmentByUserId(sUserId);
                
                // 在 DEBUG 模式下，如果找不到部門，嘗試使用 DEBUG_USER 查詢
#if DEBUG
                if (string.IsNullOrEmpty(dept) && sUserId == "DEBUG_USER")
                {
                    // 嘗試查詢一個真實用戶的部門作為範例
                    DataTable dtDebug = Project.Get_BPM_User_All("DEBUG_USER");
                    if (dtDebug != null && dtDebug.Rows.Count > 0)
                    {
                        dept = Project.Get_Department(dtDebug, "DEBUG_USER");
                    }
                    // 如果還是找不到，顯示提示
                    if (string.IsNullOrEmpty(dept))
                    {
                        dept = "DEBUG MODE - Department Not Found";
                    }
                }
                else if (string.IsNullOrEmpty(dept))
                {
                    dept = "Department Not Found";
                }
#else
                // 在正式環境中，如果找不到部門，保持為空字串或顯示錯誤
                if (string.IsNullOrEmpty(dept))
                {
                    dept = ""; // 正式環境中不設定預設值
                }
#endif
                
                // 檢查是否為資訊或人資部門，顯示會議室管理按鈕
                bool isAuthorizedForRoomManagement = false;
                if (!string.IsNullOrEmpty(dept))
                {
                    string deptUpper = dept.ToUpper();
                    isAuthorizedForRoomManagement = dept.Contains("資訊") || dept.Contains("人資") ||
                                                   deptUpper.Contains("IT") || deptUpper.Contains("HR") ||
                                                   deptUpper.Contains("INFORMATION") || deptUpper.Contains("HUMAN RESOURCE");
                }
                
                if (btnRoomManagement != null)
                {
                    btnRoomManagement.Visible = isAuthorizedForRoomManagement;
                    if (isAuthorizedForRoomManagement)
                    {
                        btnRoomManagement.CssClass = "btn btn-outline-primary";
                        // 設定多語標籤
                        btnRoomManagement.Text = GetLabel("roommanagement");
                    }
                }
                txtBookingDate.Text = DateTime.Today.ToString("yyyy/MM/dd");
                ViewState["userDept"] = dept;

                lblUser.Text = sUserId;
                lblDept.Text = string.IsNullOrEmpty(dept) ? "-" : dept;

                BindRoomSchedule(Calendar1.SelectedDate);
            }

            if (Session["SuccessMessage"] != null)
            {
                string message = Session["SuccessMessage"].ToString();
                string script = $@"
Swal.fire({{
  icon: 'success',
  title: '{message}',
  confirmButtonText: 'OK'
}});";
                ScriptManager.RegisterStartupScript(this, this.GetType(), Guid.NewGuid().ToString(), script, true);
                Session["SuccessMessage"] = null;
            }
            Calendar1.VisibleMonthChanged += Calendar1_VisibleMonthChanged;

            // 處理 Tab 切換：如果從月視圖切換到日曆視圖，重新綁定資料
            if (IsPostBack && hfActiveTab.Value == "calendar-view")
            {
                // 檢查是否需要重新綁定（例如從月視圖切換回來）
                DateTime selectedDate;
                if (DateTime.TryParseExact(txtBookingDate.Text.Trim(), "yyyy/MM/dd", null, System.Globalization.DateTimeStyles.None, out selectedDate))
                {
                    Calendar1.SelectedDate = selectedDate;
                    Calendar1.VisibleDate = selectedDate;
                    BindRoomSchedule(selectedDate);
                }
            }
        }
        protected void Calendar1_VisibleMonthChanged(object sender, MonthChangedEventArgs e)
        {
            // 同步更新年月下拉選單
            if (ddlYear != null && ddlMonth != null)
            {
                ddlYear.SelectedValue = e.NewDate.Year.ToString();
                ddlMonth.SelectedValue = e.NewDate.Month.ToString();
            }
            
            txtBookingDate.Text = e.NewDate.ToString("yyyy/MM/dd");
            Calendar1.SelectedDate = e.NewDate;
            Calendar1.VisibleDate = e.NewDate;
            BindRoomSchedule(e.NewDate);
        }
        protected void Calendar1_SelectionChanged(object sender, EventArgs e)
        {
            DateTime selectedDate = Calendar1.SelectedDate;
            txtBookingDate.Text = selectedDate.ToString("yyyy/MM/dd");
            Calendar1.VisibleDate = selectedDate;

            BindRoomSchedule(selectedDate);
        }

        private void BindRoomSchedule(DateTime dtCheckDate)
        {
            // 取得選中的 SiteCode
            string selectedSiteCode = siteCodeList.SelectedValue;
            if (string.IsNullOrEmpty(selectedSiteCode))
            {
                // 如果沒有選中 SiteCode，清空 GridView
                GridView1.DataSource = null;
                GridView1.DataBind();
                return;
            }

            // 根據 SiteCode 取得會議室列表
            List<Tuple<string, string>> rooms = GetRoomsFromDatabase(selectedSiteCode);
            if (rooms.Count == 0)
            {
                GridView1.DataSource = null;
                GridView1.DataBind();
                return;
            }

            // 動態產生 GridView 欄位
            GenerateGridViewColumns(rooms);

            DataTable excelData = GetBookingDataFromExcel(dtCheckDate, selectedSiteCode);

            DataTable dt = new DataTable();
            dt.Columns.Add("TimeSlot");
            
            // 根據取得的會議室列表動態建立欄位
            List<string> roomCodes = new List<string>();
            foreach (var room in rooms)
            {
                string roomCode = room.Item1;
                roomCodes.Add(roomCode);
                dt.Columns.Add(roomCode);
                dt.Columns.Add($"{roomCode}_ReservedBy");
                dt.Columns.Add($"{roomCode}_Department");
            }

            List<string> timeSlots = GetTimeSlotsFromDatabase();
            foreach (string timeSlot in timeSlots)
            {
                DataRow dr = dt.NewRow();
                dr["TimeSlot"] = timeSlot;
                foreach (var roomCode in roomCodes)
                {
                    dr[roomCode] = "Free";
                    dr[$"{roomCode}_ReservedBy"] = "";
                    dr[$"{roomCode}_Department"] = "";
                }
                dt.Rows.Add(dr);
            }

            if (excelData != null && excelData.Rows.Count > 0)
            {
                foreach (DataRow excelRow in excelData.Rows)
                {
                    string timeSlot = excelRow["TimeSlot"].ToString();
                    string room = excelRow["Room"].ToString();
                    string department = excelRow["Department"].ToString();
                    string reservedBy = excelRow["ReservedBy"].ToString();

                    DataRow[] foundRows = dt.Select($"TimeSlot = '{timeSlot}'");
                    if (foundRows.Length > 0 && roomCodes.Contains(room))
                    {
                        DataRow dr = foundRows[0];

                        dr[room] = "Booked";
                        dr[$"{room}_ReservedBy"] = reservedBy;
                        dr[$"{room}_Department"] = department;
                    }
                }
            }

            GridView1.DataSource = dt;
            GridView1.DataBind();
        }

        // 動態產生 GridView 欄位
        private void GenerateGridViewColumns(List<Tuple<string, string>> rooms)
        {
            GridView1.Columns.Clear();

            // 新增 TimeSlot 欄位（如果還沒有）
            bool hasTimeSlot = false;
            foreach (DataControlField field in GridView1.Columns)
            {
                if (field is BoundField && ((BoundField)field).DataField == "TimeSlot")
                {
                    hasTimeSlot = true;
                    break;
                }
            }

            if (!hasTimeSlot)
            {
                BoundField timeSlotField = new BoundField
                {
                    DataField = "TimeSlot",
                    HeaderText = "TimeSlot",
                    ItemStyle = { Width = new Unit("15%") }
                };
                GridView1.Columns.Add(timeSlotField);
            }

            // 為每個會議室動態產生 TemplateField
            foreach (var room in rooms)
            {
                string roomCode = room.Item1;
                string roomName = room.Item2;

                TemplateField roomField = new TemplateField
                {
                    HeaderText = roomName
                };
                GridView1.Columns.Add(roomField);
            }
        }
        private DataTable GetBookingDataFromExcel(DateTime date, string siteCode = "")
        {
            // Pull data from SQL instead of Excel
            DataTable dt = new DataTable();
            string connStr = ConfigurationManager.ConnectionStrings["HR_MeetingRoom"].ConnectionString;
            using (SqlConnection conn = new SqlConnection(connStr))
            {
                string query = @"SELECT Room, BK_Date AS BookingDate, TS_Code AS TimeSlot, 
                        Dept AS Department, CreatedBy AS ReservedBy, BK_Status
                        FROM MeetingRoom_Booking 
                        WHERE BK_Date = @Date AND BK_Status = 'BOOKED'";
                
                if (!string.IsNullOrEmpty(siteCode))
                {
                    query += " AND SiteCode = @SiteCode";
                }

                using (SqlCommand cmd = new SqlCommand(query, conn))
                {
                    cmd.Parameters.AddWithValue("@Date", date);
                    if (!string.IsNullOrEmpty(siteCode))
                    {
                        cmd.Parameters.AddWithValue("@SiteCode", siteCode);
                    }
                    using (SqlDataAdapter da = new SqlDataAdapter(cmd))
                    {
                        da.Fill(dt);
                    }
                }
            }
            return dt;
        }
        private List<string> GetTimeSlotsFromDatabase()
        {
            List<string> timeSlots = new List<string>();
            string connStr = ConfigurationManager.ConnectionStrings["HR_MeetingRoom"].ConnectionString;
            using (SqlConnection conn = new SqlConnection(connStr))
            {
                string query = "SELECT TimeSlot FROM MeetingRoom_TimeSlotList ORDER BY OrderSeq";
                using (SqlCommand cmd = new SqlCommand(query, conn))
                {
                    conn.Open();
                    using (SqlDataReader reader = cmd.ExecuteReader())
                    {
                        while (reader.Read())
                        {
                            timeSlots.Add(reader["TimeSlot"].ToString());
                        }
                    }
                }
            }
            return timeSlots;
        }


        // 填充開始時間選單 (從早上 8:00 AM 開始，每 30 分鐘)
        private void UpdateStartTimeList()
        {
            startTimeList.Items.Clear();

            DateTime startTime = DateTime.Today.AddHours(8); // 08:00
            DateTime endTime = DateTime.Today.AddHours(16).AddMinutes(30); // 16:30

            while (startTime <= endTime)
            {
                string timeDisplay = startTime.ToString("HH:mm");

                // ⛔  12:00 และ 12:30
                if (timeDisplay == "12:00" || timeDisplay == "12:30")
                {
                    ListItem lunchBreakItem = new ListItem($"⛔ {timeDisplay} (พักกลางวัน)", timeDisplay);
                    lunchBreakItem.Attributes.Add("style", "color: red;");
                    lunchBreakItem.Enabled = false;
                    startTimeList.Items.Add(lunchBreakItem);
                }
                else
                {
                    startTimeList.Items.Add(new ListItem(timeDisplay, timeDisplay));
                }

                startTime = startTime.AddMinutes(30);
            }

            startTimeList.SelectedIndex = 0;
        }


        // 填充結束時間選單 (從 8:30 開始到 18:00)
        private void UpdateEndTimeList()
        {
            endTimeList.Items.Clear();

            DateTime startTime = DateTime.Today.AddHours(8).AddMinutes(30); // 08:30 (最早開始時間 8:00 + 30分鐘)
            DateTime endTime = DateTime.Today.AddHours(18);  // 18:00

            while (startTime <= endTime)
            {
                string timeDisplay = startTime.ToString("HH:mm");

                if (timeDisplay == "12:30")
                {
                    ListItem lunchBreakItem = new ListItem($"⛔ {timeDisplay} (พักกลางวัน)", timeDisplay);
                    lunchBreakItem.Attributes.Add("style", "color: red;");
                    lunchBreakItem.Enabled = false;
                    endTimeList.Items.Add(lunchBreakItem);
                }
                else
                {
                    endTimeList.Items.Add(new ListItem(timeDisplay, timeDisplay));
                }

                startTime = startTime.AddMinutes(30);
            }

            endTimeList.SelectedIndex = 0;
        }




        private void UpdateSiteCodeList()
        {
            siteCodeList.Items.Clear();
            siteCodeList.Items.Add(new ListItem("---Select---", ""));

            List<Tuple<string, string>> siteCodes = GetSiteCodesFromDatabase();

            foreach (var siteCode in siteCodes)
            {
                siteCodeList.Items.Add(new ListItem(siteCode.Item2, siteCode.Item1));
            }
        }


        private void UpdateRoomList(string siteCode = "")
        {
            roomList.Items.Clear();
            roomList.Items.Add(new ListItem("---Select---", ""));

            List<Tuple<string, string>> rooms = GetRoomsFromDatabase(siteCode);

            foreach (var room in rooms)
            {
                roomList.Items.Add(new ListItem(room.Item2, room.Item1));
            }
        }

        // 當 SiteCode 改變時，更新會議室列表（兩個 Tab 共用）
        protected void siteCodeList_SelectedIndexChanged(object sender, EventArgs e)
        {
            string selectedSiteCode = siteCodeList.SelectedValue;
            UpdateRoomList(selectedSiteCode);
            UpdateReportRoomList(); // 同時更新月報表的會議室列表
            
            // 如果當前在 Report Tab，刷新月報表
            if (hfActiveTab.Value == "report-view")
            {
                BindMonthlyReport();
                if (UpdatePanel2 != null)
                {
                    UpdatePanel2.Update();
                }
                // 確保 Tab 保持在 Report View
                string script = @"
                    setTimeout(function() {
                        var tabButton = document.querySelector('[data-bs-target=""#report-view""]');
                        if (tabButton) {
                            var tab = new bootstrap.Tab(tabButton);
                            tab.show();
                        }
                    }, 100);
                ";
                ScriptManager.RegisterStartupScript(this, this.GetType(), "KeepReportTab", script, true);
            }
            else
            {
                // 重新綁定 GridView 以顯示新選中的 SiteCode 的會議室
                if (!string.IsNullOrEmpty(selectedSiteCode))
                {
                    BindRoomSchedule(Calendar1.SelectedDate);
                }
                
                if (UpdatePanel1 != null)
                {
                    UpdatePanel1.Update();
                }
            }
        }


        // New Button Click Event: Handle form submission
        protected void submitButton_Click(object sender, EventArgs e)
        {
            DateTime selectedDate;
            try
            {
                selectedDate = DateTime.ParseExact(txtBookingDate.Text.Trim(), "yyyy/MM/dd", null);
                Calendar1.SelectedDate = selectedDate;
            }
            catch
            {
                ShowError(ErrorCode.InvalidDate);
                return;
            }

            string selectedSiteCode = siteCodeList.SelectedValue;
            string selectedRoom = roomList.SelectedValue;
            string selectedStartTime = startTimeList.SelectedValue;
            string selectedEndTime = endTimeList.SelectedValue;
            // 從 Session 取得 UserID，確保資料正確
            string reservedBy = (Session["UserId"] == null ? "" : Session["UserId"].ToString());
            if (string.IsNullOrEmpty(reservedBy))
            {
                ShowError(ErrorCode.UserNotFound);
                return;
            }

            string selectedDepartment = ViewState["userDept"]?.ToString();
            if (string.IsNullOrEmpty(selectedDepartment))
            {
                // 重新取得部門資訊（使用專案標準方法）
                selectedDepartment = GetDepartmentByUserId(reservedBy);
                if (string.IsNullOrEmpty(selectedDepartment))
                {
#if DEBUG
                    // DEBUG 模式下，如果找不到部門，顯示提示但不阻止預約
                    selectedDepartment = "DEBUG MODE - Department Not Found";
#else
                    // 在正式環境中，如果找不到部門，顯示錯誤
                    ShowError(ErrorCode.UserNotFound);
                    return;
#endif
                }
            }

            if (string.IsNullOrEmpty(selectedSiteCode))
            {
                ShowError(ErrorCode.SiteCodeNotSelected);
                return;
            }

            if (string.IsNullOrEmpty(selectedRoom))
            {
                ShowError(ErrorCode.RoomNotSelected);
                return;
            }

            if (string.IsNullOrEmpty(selectedStartTime) || selectedStartTime.Length != 5 ||
                string.IsNullOrEmpty(selectedEndTime) || selectedEndTime.Length != 5)
            {
                ShowError(ErrorCode.InvalidTimeFormat);
                return;
            }

            DateTime dtStart = DateTime.ParseExact(selectedStartTime, "HH:mm", null);
            DateTime dtEnd = DateTime.ParseExact(selectedEndTime, "HH:mm", null);

            if (dtEnd <= dtStart)
            {
                ShowError(ErrorCode.EndBeforeStart);
                return;
            }

            // 新增預約
            InsertBooking(selectedDate, selectedSiteCode, selectedRoom, selectedStartTime, selectedEndTime,
                selectedDepartment, reservedBy);
        }

        private bool IsRoomBooked(DateTime date, string room, string timeSlot)
        {
            // ใช้ฐานข้อมูล SQL ในการดึงข้อมูลจอง
            DataTable dt = GetBookingDataFromDatabase(date);

            // ใช้ LINQ เพื่อกรองข้อมูลการจองในห้องและช่วงเวลาที่กำหนด
            var isBooked = dt.AsEnumerable()
                .Any(row => row.Field<string>("Room") == room && row.Field<string>("TimeSlot") == timeSlot);

            return isBooked;
        }

        // Function to retrieve data from an SQL database
        private DataTable GetBookingDataFromDatabase(DateTime date)
        {
            DataTable dt = new DataTable();
            string connStr = ConfigurationManager.ConnectionStrings["HR_MeetingRoom"].ConnectionString;

            using (SqlConnection conn = new SqlConnection(connStr))
            {
                string query = @"SELECT Room, BK_Date AS BookingDate, TS_Code AS TimeSlot, 
                        Dept AS Department, CreatedBy AS ReservedBy, BK_Status
                        FROM MeetingRoom_Booking 
                        WHERE BK_Date = @Date AND BK_Status = 'BOOKED'";

                using (SqlCommand cmd = new SqlCommand(query, conn))
                {
                    cmd.Parameters.AddWithValue("@Date", date);
                    using (SqlDataAdapter da = new SqlDataAdapter(cmd))
                    {
                        da.Fill(dt);
                    }
                }
            }
            return dt;
        }


        // 取得所有 SiteCode 列表（國家別）
        private List<Tuple<string, string>> GetSiteCodesFromDatabase()
        {
            List<Tuple<string, string>> siteCodes = new List<Tuple<string, string>>();
            string connStr = ConfigurationManager.ConnectionStrings["HR_MeetingRoom"].ConnectionString;
            using (SqlConnection conn = new SqlConnection(connStr))
            {
                string query = "SELECT DISTINCT SiteCode FROM MeetingRoom_Info WHERE IsActive = 1 ORDER BY SiteCode";
                using (SqlCommand cmd = new SqlCommand(query, conn))
                {
                    conn.Open();
                    using (SqlDataReader reader = cmd.ExecuteReader())
                    {
                        while (reader.Read())
                        {
                            string siteCode = reader["SiteCode"].ToString();
                            siteCodes.Add(new Tuple<string, string>(siteCode, siteCode));
                        }
                    }
                }
            }
            return siteCodes;
        }

        // 取得會議室列表（根據 SiteCode）
        private List<Tuple<string, string>> GetRoomsFromDatabase(string siteCode = "")
        {
            List<Tuple<string, string>> rooms = new List<Tuple<string, string>>();
            string connStr = ConfigurationManager.ConnectionStrings["HR_MeetingRoom"].ConnectionString;
            using (SqlConnection conn = new SqlConnection(connStr))
            {
                string query = @"SELECT Room, ISNULL(RoomName, Room) AS RoomName 
                        FROM MeetingRoom_Info 
                        WHERE IsActive = 1";
                
                if (!string.IsNullOrEmpty(siteCode))
                {
                    query += " AND SiteCode = @SiteCode";
                }
                
                query += " ORDER BY Room";

                using (SqlCommand cmd = new SqlCommand(query, conn))
                {
                    if (!string.IsNullOrEmpty(siteCode))
                    {
                        cmd.Parameters.AddWithValue("@SiteCode", siteCode);
                    }
                    conn.Open();
                    using (SqlDataReader reader = cmd.ExecuteReader())
                    {
                        while (reader.Read())
                        {
                            string room = reader["Room"].ToString();
                            string roomName = reader["RoomName"].ToString();
                            rooms.Add(new Tuple<string, string>(room, roomName));
                        }
                    }
                }
            }
            return rooms;
        }

        // 取得會議室的 SiteCode
        private string GetSiteCodeByRoom(string room)
        {
            string siteCode = "";
            string connStr = ConfigurationManager.ConnectionStrings["HR_MeetingRoom"].ConnectionString;
            using (SqlConnection conn = new SqlConnection(connStr))
            {
                string query = "SELECT TOP 1 SiteCode FROM MeetingRoom_Info WHERE Room = @Room AND IsActive = 1";
                using (SqlCommand cmd = new SqlCommand(query, conn))
                {
                    cmd.Parameters.AddWithValue("@Room", room);
                    conn.Open();
                    object result = cmd.ExecuteScalar();
                    if (result != null)
                    {
                        siteCode = result.ToString();
                    }
                }
            }
            return siteCode;
        }

        // New Method: Insert booking data into the Excel file
        protected void InsertBooking(DateTime date, string siteCode, string room, string startTime, string endTime, string department, string reservedByFromUI)
        {
            string reservedBy = (Session["UserId"] == null ? "" : Session["UserId"].ToString());
            if (string.IsNullOrEmpty(reservedBy))
            {
                ShowError(ErrorCode.UserNotFound);
                return;
            }

            // 使用傳入的 SiteCode
            if (string.IsNullOrEmpty(siteCode))
            {
                ShowError(ErrorCode.SiteCodeRequired);
                return;
            }

            DateTime dtStart = DateTime.ParseExact(startTime, "HH:mm", null);
            DateTime dtEnd = DateTime.ParseExact(endTime, "HH:mm", null);

            if (dtEnd <= dtStart)
            {
                ShowError(ErrorCode.EndBeforeStart);
                return;
            }

            // 從資料庫取得可用的時間段
            List<string> availableTimeSlots = GetTimeSlotsFromDatabase();
            List<string> splitSlots = new List<string>();
            DateTime currentStartTime = dtStart;

            while (currentStartTime.AddMinutes(30) <= dtEnd)
            {
                string slot = $"{currentStartTime:HH:mm}-{currentStartTime.AddMinutes(30):HH:mm}";
                // 檢查時間段是否存在於資料庫中
                if (availableTimeSlots.Contains(slot))
                {
                    splitSlots.Add(slot);
                }
                currentStartTime = currentStartTime.AddMinutes(30);
            }

            if (splitSlots.Count == 0)
            {
                ShowError(ErrorCode.NoValidTimeSlots);
                return;
            }

            string connStr = ConfigurationManager.ConnectionStrings["HR_MeetingRoom"].ConnectionString;
            using (SqlConnection conn = new SqlConnection(connStr))
            {
                conn.Open();

                // Double-check all fields first
                List<string> conflictedSlots = new List<string>();

                foreach (var slot in splitSlots)
                {
                    string checkQuery = @"SELECT COUNT(*) FROM MeetingRoom_Booking
                WHERE BK_Date = @Date AND Room = @Room AND TS_Code = @TimeSlot AND SiteCode = @SiteCode AND BK_Status = 'BOOKED'";

                    using (SqlCommand checkCmd = new SqlCommand(checkQuery, conn))
                    {
                        checkCmd.Parameters.AddWithValue("@Date", date);
                        checkCmd.Parameters.AddWithValue("@Room", room);
                        checkCmd.Parameters.AddWithValue("@TimeSlot", slot);
                        checkCmd.Parameters.AddWithValue("@SiteCode", siteCode);

                        int count = (int)checkCmd.ExecuteScalar();
                        if (count > 0)
                        {
                            conflictedSlots.Add(slot);
                        }
                    }
                }

                // If there is a duplicate, do not insert.
                if (conflictedSlots.Any())
                {
                    string slotsText = string.Join(", ", conflictedSlots);
                    string lang = Session["lang"] as string ?? "en";
                    string message = lang == "vn"
                        ? $"❌ Không thể đặt phòng. Các khung giờ bị trùng: {slotsText} trong Phòng {room}."
                        : lang == "th"
                            ? $"❌ ไม่สามารถจองได้ ช่วงเวลาที่ขัดแย้ง: {slotsText} ในห้อง {room}"
                            : lang == "zh"
                                ? $"❌ 無法預訂。衝突的時間段：{slotsText} 在房間 {room}。"
                                : $"❌ Cannot book. Conflicting time slots: {slotsText} in Room {room}.";
                    ShowErrorMessage(message);
                    return;
                }

                // Insert only after passing the validation.
                foreach (var slot in splitSlots)
                {
                    string insertQuery = @"
            INSERT INTO MeetingRoom_Booking
            (SiteCode, Room, BK_Date, TS_Code, Dept, CreatedBy, BK_Status, CreatedAt, UpdatedAt)
            VALUES (@SiteCode, @Room, @BK_Date, @TS_Code, @Dept, @CreatedBy, @BK_Status, GETDATE(), GETDATE())";

                    using (SqlCommand insertCmd = new SqlCommand(insertQuery, conn))
                    {
                        insertCmd.Parameters.AddWithValue("@SiteCode", siteCode);
                        insertCmd.Parameters.AddWithValue("@Room", room);
                        insertCmd.Parameters.AddWithValue("@BK_Date", date);
                        insertCmd.Parameters.AddWithValue("@TS_Code", slot);
                        insertCmd.Parameters.AddWithValue("@Dept", department);
                        insertCmd.Parameters.AddWithValue("@CreatedBy", reservedBy);
                        insertCmd.Parameters.AddWithValue("@BK_Status", "BOOKED"); // 預設狀態：BOOKED=已預訂

                        insertCmd.ExecuteNonQuery();
                    }
                }

                ShowBookingSuccess();
                BindRoomSchedule(Calendar1.SelectedDate);

                // ✅ แสดงข้อมูลการจองล่าสุดด้านล่าง GridView
                lblDate.Text = date.ToString("dd MMM yyyy");
                lblDeptBooked.Text = department;
                lblRoom.Text = room;
                lblStart.Text = startTime;
                lblEnd.Text = endTime;
                pnlBookingResult.Visible = true;

                if (UpdatePanel1 != null)
                {
                    UpdatePanel1.Update();
                }
            }
        }

        private void ShowErrorMessage(string message)
        {
            string script = $@"
Swal.fire({{
  icon: 'error',
  title: '{message}',
  confirmButtonText: 'OK'
}});";
            ScriptManager.RegisterStartupScript(this, this.GetType(),
                Guid.NewGuid().ToString(), script, true);
        }


        /// <summary>
        /// 從 BPM 系統獲取用戶的部門資訊（使用專案標準方法，與圖片中的 drBPMUserInfo 方法一致）
        /// </summary>
        /// <param name="userId">用戶 ID (UserAccount)</param>
        /// <returns>部門名稱 (OUName)</returns>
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
                // 如果查詢失敗，返回空字串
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
                    // 如果查詢失敗，返回空字串
                    department = "";
                }
            }

            return department;
        }
        protected void Page_PreRender(object sender, EventArgs e)
        {
            // 檢查 GridView 是否有資料和 HeaderRow
            if (GridView1.HeaderRow != null)
            {
                GridView1.HeaderRow.TableSection = TableRowSection.TableHeader;
            }
        }
        protected void GridView1_RowDataBound(object sender, GridViewRowEventArgs e)
        {
            if (e.Row.RowType == DataControlRowType.Header)
            {
                return;
            }

            if (e.Row.RowType == DataControlRowType.DataRow)
            {
                e.Row.Attributes["style"] = "background-color: #e0ffe0 !important;";

                // 從 DataRow 取得所有欄位名稱（排除 TimeSlot 和後綴欄位）
                DataRowView rowView = e.Row.DataItem as DataRowView;
                if (rowView == null) return;

                DataRow dataRow = rowView.Row;
                List<string> roomCodes = new List<string>();
                
                // 取得所有會議室代碼（排除 TimeSlot 和 _ReservedBy, _Department 後綴的欄位）
                foreach (DataColumn column in dataRow.Table.Columns)
                {
                    string columnName = column.ColumnName;
                    if (columnName != "TimeSlot" && 
                        !columnName.EndsWith("_ReservedBy") && 
                        !columnName.EndsWith("_Department"))
                    {
                        roomCodes.Add(columnName);
                    }
                }

                string currentUser = (Session["UserId"] == null ? "" : Session["UserId"].ToString());
                string timeSlot = DataBinder.Eval(e.Row.DataItem, "TimeSlot")?.ToString();
                string lang = Session["lang"]?.ToString() ?? "en";
                string freeText = lang == "vn" ? "Trống" : lang == "th" ? "ว่าง" : lang == "zh" ? "閒置" : "Free";
                string bookedFormat = lang == "vn" ? "Đã đặt bởi {0}" : lang == "th" ? "จองโดย {0}" : lang == "zh" ? "已被 {0} 預約" : "Booked by {0}";
                string cancelText = lang == "vn" ? "Hủy" : lang == "th" ? "ยกเลิก" : lang == "zh" ? "取消" : "cancel";

                string swalTitle = lang == "vn" ? "Bạn có chắc chắn?" : lang == "th" ? "คุณแน่ใจหรือไม่?" : lang == "zh" ? "您確定要取消嗎？" : "Are you sure?";
                string swalText = lang == "vn" ? "Hành động này sẽ hủy đặt phòng của bạn." : lang == "th" ? "การกระทำนี้จะยกเลิกการจอง" : lang == "zh" ? "此操作將取消預約。" : "This will cancel your booking.";
                string swalConfirm = lang == "vn" ? "Có, hủy ngay!" : lang == "th" ? "ใช่, ยกเลิกเลย!" : lang == "zh" ? "是的，取消！" : "Yes, cancel it!";
                string swalCancel = lang == "vn" ? "Không, giữ lại" : lang == "th" ? "ไม่, เก็บไว้" : lang == "zh" ? "不，保留" : "No, keep it";

                // 第一個欄位是 TimeSlot，從第二個開始是會議室欄位
                for (int i = 0; i < roomCodes.Count && (i + 1) < e.Row.Cells.Count; i++)
                {
                    TableCell cell = e.Row.Cells[i + 1]; // +1 因為第一個是 TimeSlot
                    string room = roomCodes[i];
                    string reservedBy = DataBinder.Eval(e.Row.DataItem, room + "_ReservedBy")?.ToString();
                    string department = DataBinder.Eval(e.Row.DataItem, room + "_Department")?.ToString();
                    string status = DataBinder.Eval(e.Row.DataItem, room)?.ToString();

                    if (status == "Booked" && !string.IsNullOrEmpty(reservedBy))
                    {
                        cell.Attributes["style"] = "background-color: #ffcccc !important;";
                        cell.Controls.Clear();

                        Literal lit = new Literal();
                        // 顯示格式：Booked by<br/>部門-用戶ID
                        if (!string.IsNullOrEmpty(department) && !string.IsNullOrEmpty(reservedBy))
                        {
                            // 取得 "Booked by" 文字（移除 {0} 佔位符）
                            string bookedByText = bookedFormat.Replace("{0}", "").Trim();
                            // 組合顯示文字：Booked by<br/>部門-用戶ID
                            string displayText = $"{bookedByText}<br/>{department}-{reservedBy}";
                            lit.Text = $"<span>{displayText}</span>";
                        }
                        else if (!string.IsNullOrEmpty(department))
                        {
                            lit.Text = $"<span>{string.Format(bookedFormat, department)}</span>";
                        }
                        else if (!string.IsNullOrEmpty(reservedBy))
                        {
                            lit.Text = $"<span>{string.Format(bookedFormat, reservedBy)}</span>";
                        }
                        else
                        {
                            lit.Text = freeText;
                        }

                        cell.Controls.Add(lit);

                        // 檢查是否為當前用戶的預約，且在 Edit Mode 時顯示取消按鈕
                        // 比對 UserID 更準確，因為同部門可能有多人
                        // 特例：資訊或人資部門可以刪除別人的預約
                        string currentUserId = (Session["UserId"] == null ? "" : Session["UserId"].ToString());
                        string currentUserDept = ViewState["userDept"]?.ToString() ?? "";
                        bool isCurrentUserBooking = !string.IsNullOrEmpty(currentUserId) && 
                            !string.IsNullOrEmpty(reservedBy) && 
                            currentUserId.Equals(reservedBy, StringComparison.OrdinalIgnoreCase);
                        bool isSpecialDept = !string.IsNullOrEmpty(currentUserDept) && 
                            (currentUserDept.Contains("資訊") || currentUserDept.Contains("人資") || 
                             currentUserDept.Contains("MIS") || currentUserDept.Contains("HR"));
                        
                        if (IsEditMode && (isCurrentUserBooking || isSpecialDept))
                        {
                            // 添加取消按鈕
                            LinkButton cancelBtn = new LinkButton
                            {
                                Text = cancelText,
                                CommandName = "CancelBooking",
                                CommandArgument = timeSlot + "|" + room,
                                CssClass = "btn btn-sm btn-danger mt-1"
                            };

                            cancelBtn.OnClientClick = $@"Swal.fire({{title: '{swalTitle}',text: '{swalText}',icon: 'warning',showCancelButton: 
true,confirmButtonText: '{swalConfirm}',cancelButtonText: '{swalCancel}'}}).then((result) => {{if (result.isConfirmed) {{__doPostBack('{GridView1.UniqueID}','CancelBooking${timeSlot}|{room}');}}
}});
return false;
";
                            cell.Controls.Add(cancelBtn);
                        }
                    }
                    else
                    {
                        cell.Controls.Clear();
                        Literal lit = new Literal { Text = freeText };
                        cell.Controls.Add(lit);
                    }
                }
            }
        }


        protected void GridView1_RowCommand(object sender, GridViewCommandEventArgs e)
        {
            if (e.CommandName == "CancelBooking")
            {
                string[] parts = e.CommandArgument.ToString().Split('|');
                if (parts.Length == 2)
                {
                    string slot = parts[0];
                    string room = parts[1];

                    // 取得 SiteCode
                    string siteCode = GetSiteCodeByRoom(room);
                    if (string.IsNullOrEmpty(siteCode))
                    {
                        ShowError(ErrorCode.SiteCodeNotFound);
                        if (UpdatePanel1 != null)
                        {
                            UpdatePanel1.Update();
                        }
                        return;
                    }

                    // 取得當前用戶 ID（在方法開始處宣告，避免重複宣告）
                    string currentUser = (Session["UserId"] == null ? "" : Session["UserId"].ToString());

                    string connStr = ConfigurationManager.ConnectionStrings["HR_MeetingRoom"].ConnectionString;
                    using (SqlConnection conn = new SqlConnection(connStr))
                    {
                        conn.Open();

                        // ✅ 檢查預約是否存在且用戶有權限取消
                        string checkSql = @"SELECT CreatedBy AS ReservedBy, Dept AS Department, BK_Status
                    FROM MeetingRoom_Booking
                    WHERE BK_Date = @Date
                    AND TS_Code = @TimeSlot
                    AND Room = @Room
                    AND SiteCode = @SiteCode
                    AND BK_Status = 'BOOKED'";

                        string reservedByFromDb = "";
                        bool hasPermission = false;

                        using (SqlCommand checkCmd = new SqlCommand(checkSql, conn))
                        {
                            checkCmd.Parameters.Add("@Date", SqlDbType.Date).Value = Calendar1.SelectedDate.Date;
                            checkCmd.Parameters.Add("@TimeSlot", SqlDbType.VarChar, 20).Value = slot.Trim();
                            checkCmd.Parameters.Add("@Room", SqlDbType.VarChar, 10).Value = room.Trim();
                            checkCmd.Parameters.Add("@SiteCode", SqlDbType.VarChar, 10).Value = siteCode;

                            using (SqlDataReader reader = checkCmd.ExecuteReader())
                            {
                                if (reader.Read())
                                {
                                    reservedByFromDb = reader["ReservedBy"].ToString();
                                    
                                    // 檢查 UserID 是否匹配（只有預約者本人才能取消）
                                    // 特例：資訊或人資部門可以刪除別人的預約
                                    bool isOwner = !string.IsNullOrEmpty(currentUser) && 
                                        currentUser.Equals(reservedByFromDb, StringComparison.OrdinalIgnoreCase);
                                    
                                    if (isOwner)
                                    {
                                        hasPermission = true;
                                    }
                                    else
                                    {
                                        // 檢查是否為資訊或人資部門
                                        string currentUserDept = ViewState["userDept"]?.ToString() ?? "";
                                        bool isSpecialDept = !string.IsNullOrEmpty(currentUserDept) && 
                                            (currentUserDept.Contains("資訊") || currentUserDept.Contains("人資") || 
                                             currentUserDept.Contains("IT") || currentUserDept.Contains("HR"));
                                        
                                        if (isSpecialDept)
                                        {
                                            hasPermission = true;
                                        }
                                    }
                                }
                            }
                        }

                        // 如果沒有找到記錄，直接刷新（可能是已經被刪除）
                        if (string.IsNullOrEmpty(reservedByFromDb))
                        {
                            // 記錄不存在，直接退出 Edit Mode 並刷新
                            IsEditMode = false;
                            if (btnEditMode != null)
                                btnEditMode.CssClass = "btn btn-outline-primary px-4 py-2 fw-bold equal-width-btn";
                            if (btnExitEditMode != null)
                                btnExitEditMode.CssClass = "d-none";
                            if (submitButton != null)
                                submitButton.CssClass = "btn btn-primary px-4 py-2 fw-bold equal-width-btn";
                            
                            BindRoomSchedule(Calendar1.SelectedDate);
                            if (UpdatePanel1 != null)
                            {
                                UpdatePanel1.Update();
                            }
                            return;
                        }
                        
                        // 如果沒有權限，顯示錯誤
                        if (!hasPermission)
                        {
                            ShowError(ErrorCode.CancelFailed);
                            if (UpdatePanel1 != null)
                            {
                                UpdatePanel1.Update();
                            }
                            return;
                        }

                        // 更新狀態為 CANCELLED 而不是刪除記錄
                        string updateSql = @"UPDATE MeetingRoom_Booking
                     SET BK_Status = @Status, UpdatedBy = @UpdatedBy, UpdatedAt = GETDATE()
                     WHERE BK_Date = @Date
                     AND TS_Code = @TimeSlot
                     AND Room = @Room
                     AND SiteCode = @SiteCode
                     AND BK_Status = 'BOOKED'";

                        using (SqlCommand updateCmd = new SqlCommand(updateSql, conn))
                        {
                            updateCmd.Parameters.Add("@Status", SqlDbType.VarChar, 20).Value = "CANCELLED";
                            updateCmd.Parameters.Add("@UpdatedBy", SqlDbType.VarChar, 50).Value = currentUser;
                            updateCmd.Parameters.Add("@Date", SqlDbType.Date).Value = Calendar1.SelectedDate.Date;
                            updateCmd.Parameters.Add("@TimeSlot", SqlDbType.VarChar, 20).Value = slot.Trim();
                            updateCmd.Parameters.Add("@Room", SqlDbType.VarChar, 10).Value = room.Trim();
                            updateCmd.Parameters.Add("@SiteCode", SqlDbType.VarChar, 10).Value = siteCode;

                            int rows = updateCmd.ExecuteNonQuery();
                            // 無論更新是否成功（可能是記錄已被刪除），都直接刷新畫面並退出 Edit Mode
                            IsEditMode = false;
                            if (btnEditMode != null)
                                btnEditMode.CssClass = "btn btn-outline-primary px-4 py-2 fw-bold equal-width-btn";
                            if (btnExitEditMode != null)
                                btnExitEditMode.CssClass = "d-none";
                            // 顯示 Book Room 按鈕
                            if (submitButton != null)
                                submitButton.CssClass = "btn btn-primary px-4 py-2 fw-bold equal-width-btn";
                            
                            BindRoomSchedule(Calendar1.SelectedDate);

                            if (UpdatePanel1 != null)
                            {
                                UpdatePanel1.Update();
                            }
                        }
                    }
                }
            }
        }
        private void ShowError(ErrorCode code)
        {
            string lang = Session["lang"] as string ?? "en";
            string message;
            switch (code)
            {
                case ErrorCode.CancelFailed:
                    message = lang == "vn"
                        ? "❌ Hủy không thành công. Bạn không phải là chủ sở hữu của đặt phòng này."
                        : lang == "th"
                            ? "❌ ยกเลิกไม่สำเร็จ คุณไม่ใช่เจ้าของการจอง"
                            : lang == "zh"
                                ? "❌ 取消失敗。您不是此預訂的所有者。"
                                : "❌ Cancel failed. You are not the owner of this booking.";
                    break;

                case ErrorCode.UserNotFound:
                    message = lang == "vn"
                        ? "❌ Không tìm thấy người dùng trong hệ thống."
                        : lang == "th"
                            ? "❌ ไม่พบผู้ใช้ในระบบ"
                            : lang == "zh"
                                ? "❌ 系統中未找到用戶。"
                                : "❌ User not found in the system.";
                    break;

                case ErrorCode.InvalidTimeFormat:
                    message = lang == "vn"
                        ? "❌ Định dạng thời gian không hợp lệ."
                        : lang == "th"
                            ? "❌ รูปแบบเวลาไม่ถูกต้อง"
                            : lang == "zh"
                                ? "❌ 時間格式無效。"
                                : "❌ Invalid start or end time format.";
                    break;

                case ErrorCode.RoomNotSelected:
                    message = lang == "vn"
                        ? "❌ Vui lòng chọn phòng họp."
                        : lang == "th"
                            ? "❌ โปรดเลือกห้องประชุม"
                            : lang == "zh"
                                ? "❌ 請選擇會議室。"
                                : "❌ Please select a room.";
                    break;

                case ErrorCode.EndBeforeStart:
                    message = lang == "vn"
                        ? "❌ Thời gian kết thúc phải sau thời gian bắt đầu."
                        : lang == "th"
                            ? "❌ เวลาสิ้นสุดต้องหลังเวลาเริ่มต้น"
                            : lang == "zh"
                                ? "❌ 結束時間必須在開始時間之後。"
                                : "❌ End time must be after start time.";
                    break;

                default:
                    message = "❌ Unknown error";
                    break;
                case ErrorCode.BookingNotFound:
                    message = lang == "vn"
                        ? "❌ Không tìm thấy đặt phòng này hoặc đã bị hủy."
                        : lang == "th"
                            ? "❌ ไม่พบข้อมูลการจองนี้ หรืออาจถูกยกเลิกไปแล้ว"
                            : lang == "zh"
                                ? "❌ 找不到此預訂或已被取消。"
                                : "❌ This booking does not exist or has already been cancelled.";
                    break;

                case ErrorCode.InvalidDate:
                    message = lang == "vn"
                        ? "❌ Vui lòng chọn ngày hợp lệ."
                        : lang == "th"
                            ? "❌ โปรดเลือกวันที่ถูกต้อง"
                            : lang == "zh"
                                ? "❌ 請選擇有效日期。"
                                : "❌ Please select a valid date.";
                    break;

                case ErrorCode.SiteCodeNotSelected:
                    message = lang == "vn"
                        ? "❌ Vui lòng chọn Mã Khu vực."
                        : lang == "th"
                            ? "❌ โปรดเลือก Site Code"
                            : lang == "zh"
                                ? "❌ 請選擇廠區別。"
                                : "❌ Please select a Site Code.";
                    break;

                case ErrorCode.SiteCodeRequired:
                    message = lang == "vn"
                        ? "❌ Mã Khu vực là bắt buộc."
                        : lang == "th"
                            ? "❌ SiteCode จำเป็นต้องมี"
                            : lang == "zh"
                                ? "❌ 廠區別是必需的。"
                                : "❌ SiteCode is required.";
                    break;

                case ErrorCode.NoValidTimeSlots:
                    message = lang == "vn"
                        ? "❌ Không tìm thấy khung giờ hợp lệ cho khoảng thời gian đã chọn."
                        : lang == "th"
                            ? "❌ ไม่พบช่วงเวลาที่ถูกต้องสำหรับช่วงเวลาที่เลือก"
                            : lang == "zh"
                                ? "❌ 未找到所選時間範圍的有效時間段。"
                                : "❌ No valid time slots found for the selected time range.";
                    break;

                case ErrorCode.SiteCodeNotFound:
                    message = lang == "vn"
                        ? "❌ Không tìm thấy Mã Khu vực cho phòng đã chọn."
                        : lang == "th"
                            ? "❌ ไม่พบ SiteCode สำหรับห้องที่เลือก"
                            : lang == "zh"
                                ? "❌ 找不到所選房間的廠區別。"
                                : "❌ Cannot find SiteCode for the selected room.";
                    break;

            }

            string script = $@"
Swal.fire({{
  icon: 'error',
  title: '{message}',
  confirmButtonText: 'OK'
}});";
            ScriptManager.RegisterStartupScript(this, this.GetType(),
                Guid.NewGuid().ToString(), script, true);
        }
        protected bool IsEditMode
        {
            get
            {
                return ViewState["IsEditMode"] != null && (bool)ViewState["IsEditMode"];
            }
            set
            {
                ViewState["IsEditMode"] = value;
            }
        }

        private void ShowBookingSuccess()
        {
            string script = @"
Swal.fire({
  icon: 'success',
  title: '✅ Booking successfully added!',
  confirmButtonText: 'OK'
});";
            ScriptManager.RegisterStartupScript(this, this.GetType(),
                Guid.NewGuid().ToString(), script, true);
        }

        private void ShowCancelSuccess()
        {
            string lang = Session["lang"] != null ? Session["lang"].ToString() : "en";
            string message = lang == "vn" ? "✅ Hủy thành công!" 
                : lang == "th" ? "✅ ยกเลิกสำเร็จ!" 
                : lang == "zh" ? "✅ 取消成功！" 
                : "✅ Cancel successfully!";
            
            string script = $@"
Swal.fire({{
  icon: 'success',
  title: '{message}',
  confirmButtonText: 'OK'
}});";
            ScriptManager.RegisterStartupScript(this, this.GetType(),
                Guid.NewGuid().ToString(), script, true);
        }

        private void ShowUpdateSuccess()
        {
            string lang = Session["lang"] != null ? Session["lang"].ToString() : "en";
            string message = lang == "vn" ? "✅ Cập nhật thành công!" 
                : lang == "th" ? "✅ อัพเดตสำเร็จ!" 
                : lang == "zh" ? "✅ 更新成功！" 
                : "✅ Update successfully!";
            
            string script = $@"
Swal.fire({{
  icon: 'success',
  title: '{message}',
  confirmButtonText: 'OK'
}});";
            ScriptManager.RegisterStartupScript(this, this.GetType(),
                Guid.NewGuid().ToString(), script, true);
        }

        protected void btnEditMode_Click(object sender, EventArgs e)
        {
            IsEditMode = true;
            if (btnEditMode != null)
                btnEditMode.CssClass = "d-none";
            if (btnExitEditMode != null)
                btnExitEditMode.CssClass = "btn btn-outline-primary px-4 py-2 fw-bold equal-width-btn";
            // 隱藏 Book Room 按鈕
            if (submitButton != null)
                submitButton.CssClass = "d-none";

            BindRoomSchedule(Calendar1.SelectedDate);
        }

        protected void btnExitEditMode_Click(object sender, EventArgs e)
        {
            IsEditMode = false;
            if (btnEditMode != null)
                btnEditMode.CssClass = "btn btn-outline-primary px-4 py-2 fw-bold equal-width-btn";
            if (btnExitEditMode != null)
                btnExitEditMode.CssClass = "d-none";
            // 顯示 Book Room 按鈕
            if (submitButton != null)
                submitButton.CssClass = "btn btn-primary px-4 py-2 fw-bold equal-width-btn";

            BindRoomSchedule(Calendar1.SelectedDate);
        }

        // 當從月視圖切換回日曆視圖時，重新綁定資料
        protected void btnRefreshCalendar_Click(object sender, EventArgs e)
        {
            // 確保 Tab 狀態正確
            hfActiveTab.Value = "calendar-view";
            
            // 重新綁定日曆視圖的資料
            DateTime selectedDate;
            if (DateTime.TryParseExact(txtBookingDate.Text.Trim(), "yyyy/MM/dd", null, System.Globalization.DateTimeStyles.None, out selectedDate))
            {
                Calendar1.SelectedDate = selectedDate;
                Calendar1.VisibleDate = selectedDate;
            }
            else
            {
                selectedDate = DateTime.Today;
                Calendar1.SelectedDate = selectedDate;
                Calendar1.VisibleDate = selectedDate;
                txtBookingDate.Text = selectedDate.ToString("yyyy/MM/dd");
            }
            
            BindRoomSchedule(selectedDate);
            
            if (UpdatePanel1 != null)
            {
                UpdatePanel1.Update();
            }
        }

        protected void Calendar1_DayRender(object sender, DayRenderEventArgs e)
        {
            if (e.Day.Date == DateTime.Today)
            {
                e.Cell.BackColor = System.Drawing.ColorTranslator.FromHtml("#0d6efd");
                e.Cell.ForeColor = System.Drawing.Color.White;
                e.Cell.Font.Bold = true;
            }
        }
        private string GetLabel(string key)
        {
            string lang = Session["lang"]?.ToString() ?? "en";

            Dictionary<string, string> en = new Dictionary<string, string>
            {
                ["title"] = "Meeting Room Booking",
                ["bookroom"] = "Book Room",
                ["edit"] = "Edit",
                ["exit"] = "Exit Edit Mode",
                ["export"] = "📤 Export as Image",
                ["summary"] = "✨ Booking Summary ✨",
                ["department"] = "Department",
                ["room"] = "Room",
                ["date"] = "Date",
                ["start"] = "Start Time",
                ["end"] = "End Time",
                ["actions"] = "Actions",
                ["sitecode"] = "Site",
                ["calendarview"] = "Calendar View",
                ["monthlyreport"] = "Monthly View",
                ["month"] = "Month",
                ["roommanagement"] = "Room Management"
            };

            Dictionary<string, string> th = new Dictionary<string, string>
            {
                ["title"] = "การจองห้องประชุม",
                ["bookroom"] = "จองห้อง",
                ["edit"] = "แก้ไข",
                ["exit"] = "ออกจากโหมดแก้ไข",
                ["export"] = "📤 บันทึกเป็นภาพ",
                ["summary"] = "✨ สรุปการจอง ✨",
                ["department"] = "แผนก",
                ["room"] = "ห้อง",
                ["date"] = "วันที่",
                ["start"] = "เวลาเริ่ม",
                ["end"] = "เวลาสิ้นสุด",
                ["actions"] = "การดำเนินการ",
                ["sitecode"] = "ไซต์",
                ["calendarview"] = "มุมมองปฏิทิน",
                ["monthlyreport"] = "มุมมองรายเดือน",
                ["month"] = "เดือน",
                ["roommanagement"] = "จัดการห้อง"
            };

            Dictionary<string, string> zh = new Dictionary<string, string>
            {
                ["title"] = "會議室預約",
                ["bookroom"] = "預約會議室",
                ["edit"] = "編輯",
                ["exit"] = "離開編輯模式",
                ["export"] = "匯出圖片",
                ["summary"] = "✨ 預約摘要 ✨",
                ["department"] = "部門",
                ["room"] = "會議室",
                ["date"] = "日期",
                ["start"] = "開始時間",
                ["end"] = "結束時間",
                ["actions"] = "操作",
                ["sitecode"] = "廠區別",
                ["roommanagement"] = "會議室管理",
                ["calendarview"] = "日曆視圖",
                ["monthlyreport"] = "月視圖",
                ["month"] = "月份"
            };

            Dictionary<string, string> vn = new Dictionary<string, string>
            {
                ["title"] = "Đặt phòng họp",
                ["bookroom"] = "Đặt phòng",
                ["edit"] = "Chỉnh sửa",
                ["exit"] = "Thoát chế độ chỉnh sửa",
                ["export"] = "📤 Xuất hình ảnh",
                ["summary"] = "✨ Tóm tắt đặt phòng ✨",
                ["department"] = "Phòng ban",
                ["room"] = "Phòng",
                ["date"] = "Ngày",
                ["start"] = "Thời gian bắt đầu",
                ["end"] = "Thời gian kết thúc",
                ["actions"] = "Hành động",
                ["sitecode"] = "Khu vực",
                ["calendarview"] = "Lịch",
                ["monthlyreport"] = "Xem tháng",
                ["month"] = "Tháng",
                ["roommanagement"] = "Quản lý phòng"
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

        // 初始化年月下拉選單
        private void InitializeYearMonthDropdowns()
        {
            // 初始化年份下拉選單（當前年份前後5年）
            ddlYear.Items.Clear();
            int currentYear = DateTime.Today.Year;
            for (int i = currentYear - 5; i <= currentYear + 5; i++)
            {
                ddlYear.Items.Add(new ListItem(i.ToString(), i.ToString()));
            }
            ddlYear.SelectedValue = currentYear.ToString();

            // 初始化月份下拉選單
            ddlMonth.Items.Clear();
            for (int i = 1; i <= 12; i++)
            {
                string monthText = i.ToString() + "月";
                ddlMonth.Items.Add(new ListItem(monthText, i.ToString()));
            }
            ddlMonth.SelectedValue = DateTime.Today.Month.ToString();

            // 根據選中的年月更新日期
            UpdateDateFromYearMonth();
        }

        // 根據年月下拉選單更新日期
        private void UpdateDateFromYearMonth()
        {
            if (ddlYear != null && ddlMonth != null && 
                !string.IsNullOrEmpty(ddlYear.SelectedValue) && !string.IsNullOrEmpty(ddlMonth.SelectedValue))
            {
                int year = int.Parse(ddlYear.SelectedValue);
                int month = int.Parse(ddlMonth.SelectedValue);
                DateTime newDate;
                
                // 如果選中的日期超過當前月份的最大天數，則使用最大天數
                int maxDay = DateTime.DaysInMonth(year, month);
                if (Calendar1.SelectedDate != DateTime.MinValue)
                {
                    int currentDay = Calendar1.SelectedDate.Day;
                    if (currentDay > maxDay)
                    {
                        currentDay = maxDay;
                    }
                    newDate = new DateTime(year, month, currentDay);
                }
                else
                {
                    int currentDay = DateTime.Today.Day;
                    if (currentDay > maxDay)
                    {
                        currentDay = maxDay;
                    }
                    newDate = new DateTime(year, month, currentDay);
                }

                Calendar1.VisibleDate = newDate;
                Calendar1.SelectedDate = newDate;
                txtBookingDate.Text = newDate.ToString("yyyy/MM/dd");
            }
        }

        // 年份下拉選單變更事件
        protected void ddlYear_SelectedIndexChanged(object sender, EventArgs e)
        {
            UpdateDateFromYearMonth();
            if (Calendar1.SelectedDate != DateTime.MinValue)
            {
                BindRoomSchedule(Calendar1.SelectedDate);
                if (UpdatePanel1 != null)
                {
                    UpdatePanel1.Update();
                }
            }
        }

        // 月份下拉選單變更事件
        protected void ddlMonth_SelectedIndexChanged(object sender, EventArgs e)
        {
            UpdateDateFromYearMonth();
            if (Calendar1.SelectedDate != DateTime.MinValue)
            {
                BindRoomSchedule(Calendar1.SelectedDate);
                if (UpdatePanel1 != null)
                {
                    UpdatePanel1.Update();
                }
            }
        }

        // 初始化月報表控制項
        private void InitializeReportControls()
        {
            // 初始化月份下拉選單（顯示最近6個月）
            reportMonthList.Items.Clear();
            DateTime currentDate = DateTime.Today;
            for (int i = -2; i <= 3; i++)
            {
                DateTime monthDate = currentDate.AddMonths(i);
                string monthText = monthDate.ToString("yyyy/MM");
                string monthValue = monthDate.ToString("yyyy-MM");
                reportMonthList.Items.Add(new ListItem(monthText, monthValue));
                if (i == 0)
                {
                    reportMonthList.SelectedValue = monthValue;
                }
            }

            // 初始化會議室下拉選單（使用共用的 SiteCode）
            UpdateReportRoomList();
        }

        // 更新月報表的會議室列表（使用共用的 SiteCode）
        private void UpdateReportRoomList()
        {
            reportRoomList.Items.Clear();
            
            string selectedSiteCode = siteCodeList.SelectedValue;
            if (!string.IsNullOrEmpty(selectedSiteCode))
            {
                List<Tuple<string, string>> rooms = GetRoomsFromDatabase(selectedSiteCode);
                if (rooms.Count > 0)
                {
                    foreach (var room in rooms)
                    {
                        reportRoomList.Items.Add(new ListItem(room.Item2, room.Item1));
                    }
                    // 預設選擇第一間會議室
                    reportRoomList.SelectedIndex = 0;
                }
            }
        }

        // 月報表月份變更事件
        protected void reportMonthList_SelectedIndexChanged(object sender, EventArgs e)
        {
            hfActiveTab.Value = "report-view";
            BindMonthlyReport();
            if (UpdatePanel2 != null)
            {
                UpdatePanel2.Update();
            }
            // 確保 Tab 保持在 Report View
            string script = @"
                setTimeout(function() {
                    var tabButton = document.querySelector('[data-bs-target=""#report-view""]');
                    if (tabButton) {
                        var tab = new bootstrap.Tab(tabButton);
                        tab.show();
                    }
                }, 100);
            ";
            ScriptManager.RegisterStartupScript(this, this.GetType(), "KeepReportTab", script, true);
        }

        // 月報表會議室變更事件
        protected void reportRoomList_SelectedIndexChanged(object sender, EventArgs e)
        {
            hfActiveTab.Value = "report-view";
            BindMonthlyReport();
            if (UpdatePanel2 != null)
            {
                UpdatePanel2.Update();
            }
            // 確保 Tab 保持在 Report View
            string script = @"
                setTimeout(function() {
                    var tabButton = document.querySelector('[data-bs-target=""#report-view""]');
                    if (tabButton) {
                        var tab = new bootstrap.Tab(tabButton);
                        tab.show();
                    }
                }, 100);
            ";
            ScriptManager.RegisterStartupScript(this, this.GetType(), "KeepReportTab", script, true);
        }

        // 綁定月報表資料
        private void BindMonthlyReport()
        {
            // 使用共用的 SiteCode
            string selectedSiteCode = siteCodeList.SelectedValue;
            string selectedMonth = reportMonthList.SelectedValue;
            string selectedRoom = reportRoomList.SelectedValue;

            if (string.IsNullOrEmpty(selectedSiteCode) || string.IsNullOrEmpty(selectedMonth))
            {
                GridView2.DataSource = null;
                GridView2.DataBind();
                return;
            }

            // 解析月份
            DateTime reportMonth;
            if (!DateTime.TryParse(selectedMonth + "-01", out reportMonth))
            {
                reportMonth = DateTime.Today;
            }

            // 取得該月的所有日期
            int daysInMonth = DateTime.DaysInMonth(reportMonth.Year, reportMonth.Month);
            
            // 取得所有時段
            List<string> timeSlots = GetTimeSlotsFromDatabase();
            
            // 取得所有會議室（如果沒有選特定會議室）
            List<Tuple<string, string>> allRooms = GetRoomsFromDatabase(selectedSiteCode);
            List<string> roomsToShow = new List<string>();
            
            // 如果沒有選擇會議室，預設選擇第一間
            if (string.IsNullOrEmpty(selectedRoom) && allRooms.Count > 0)
            {
                selectedRoom = allRooms[0].Item1;
                reportRoomList.SelectedValue = selectedRoom;
            }
            
            if (!string.IsNullOrEmpty(selectedRoom))
            {
                roomsToShow.Add(selectedRoom);
            }
            else
            {
                foreach (var room in allRooms)
                {
                    roomsToShow.Add(room.Item1);
                }
            }

            if (roomsToShow.Count == 0)
            {
                GridView2.DataSource = null;
                GridView2.DataBind();
                return;
            }

            // 建立 DataTable
            DataTable dt = new DataTable();
            dt.Columns.Add("TimeSlot", typeof(string));
            
            // 為每個會議室建立日期欄位
            foreach (var room in roomsToShow)
            {
                for (int day = 1; day <= daysInMonth; day++)
                {
                    DateTime currentDate = new DateTime(reportMonth.Year, reportMonth.Month, day);
                    string columnName = $"{room}_{day}";
                    dt.Columns.Add(columnName, typeof(string));
                }
            }

            // 取得該月的所有預約資料
            DataTable bookingData = GetMonthlyBookingData(reportMonth, selectedSiteCode, roomsToShow);

            // 填充資料
            foreach (string timeSlot in timeSlots)
            {
                DataRow row = dt.NewRow();
                row["TimeSlot"] = timeSlot;

                foreach (var room in roomsToShow)
                {
                    for (int day = 1; day <= daysInMonth; day++)
                    {
                        DateTime currentDate = new DateTime(reportMonth.Year, reportMonth.Month, day);
                        string columnName = $"{room}_{day}";
                        
                        // 查詢該時段是否有預約
                        DataRow[] bookings = bookingData.Select(
                            $"Room = '{room}' AND BK_Date = '{currentDate:yyyy-MM-dd}' AND TS_Code = '{timeSlot}' AND BK_Status = 'BOOKED'");
                        
                        if (bookings.Length > 0)
                        {
                            string dept = bookings[0]["Dept"].ToString();
                            string user = bookings[0]["CreatedBy"].ToString();
                            row[columnName] = $"{dept}-{user}";
                        }
                        else
                        {
                            row[columnName] = "Free";
                        }
                    }
                }

                dt.Rows.Add(row);
            }

            GridView2.DataSource = dt;
            GridView2.DataBind();

            // 動態設定欄位標題
            if (GridView2.HeaderRow != null)
            {
                // 固定 TimeSlot 欄位
                if (GridView2.HeaderRow.Cells.Count > 0)
                {
                    GridView2.HeaderRow.Cells[0].Text = "TimeSlot";
                    GridView2.HeaderRow.Cells[0].Style.Add("position", "sticky");
                    GridView2.HeaderRow.Cells[0].Style.Add("left", "0");
                    GridView2.HeaderRow.Cells[0].Style.Add("top", "0");
                    GridView2.HeaderRow.Cells[0].Style.Add("background-color", "#607d8b");
                    GridView2.HeaderRow.Cells[0].Style.Add("z-index", "10");
                }

                int colIndex = 1;
                foreach (var room in roomsToShow)
                {
                    var roomInfo = allRooms.FirstOrDefault(r => r.Item1 == room);
                    string roomName = roomInfo != null ? roomInfo.Item2 : room;
                    
                    for (int day = 1; day <= daysInMonth; day++)
                    {
                        if (colIndex < GridView2.HeaderRow.Cells.Count)
                        {
                            // 如果選擇了特定會議室，Header 只顯示日期
                            if (!string.IsNullOrEmpty(selectedRoom))
                            {
                                GridView2.HeaderRow.Cells[colIndex].Text = day.ToString();
                            }
                            else
                            {
                                GridView2.HeaderRow.Cells[colIndex].Text = $"{day}<br/>{roomName}";
                            }
                            GridView2.HeaderRow.Cells[colIndex].Style.Add("font-size", "0.8rem");
                            // 固定日期欄位的 Header（垂直滾動時保持可見）
                            GridView2.HeaderRow.Cells[colIndex].Style.Add("position", "sticky");
                            GridView2.HeaderRow.Cells[colIndex].Style.Add("top", "0");
                            GridView2.HeaderRow.Cells[colIndex].Style.Add("background-color", "#607d8b");
                            GridView2.HeaderRow.Cells[colIndex].Style.Add("z-index", "9");
                        }
                        colIndex++;
                    }
                }
            }

            // 保存月份和會議室列表到 ViewState，供 RowDataBound 使用
            ViewState["ReportMonth"] = reportMonth.ToString("yyyy-MM");
            ViewState["ReportDaysInMonth"] = daysInMonth;
        }

        // GridView2 的 RowDataBound 事件處理
        protected void GridView2_RowDataBound(object sender, GridViewRowEventArgs e)
        {
            if (e.Row.RowType == DataControlRowType.DataRow)
            {
                // 固定 TimeSlot 欄位
                if (e.Row.Cells.Count > 0)
                {
                    e.Row.Cells[0].Style.Add("position", "sticky");
                    e.Row.Cells[0].Style.Add("left", "0");
                    e.Row.Cells[0].Style.Add("background-color", e.Row.RowIndex % 2 == 0 ? "#ffffff" : "#f0f4f8");
                    e.Row.Cells[0].Style.Add("z-index", "5");
                }

                // 從 ViewState 或控件取得月份資訊
                DateTime reportMonth;
                string monthValue = ViewState["ReportMonth"] as string;
                if (string.IsNullOrEmpty(monthValue))
                {
                    monthValue = reportMonthList.SelectedValue;
                }
                
                int daysInMonth = ViewState["ReportDaysInMonth"] as int? ?? 0;
                
                if (string.IsNullOrEmpty(monthValue) || daysInMonth == 0)
                {
                    // 如果沒有 ViewState 資訊，使用原本的邏輯
                    for (int i = 1; i < e.Row.Cells.Count; i++)
                    {
                        string cellText = e.Row.Cells[i].Text.Trim();
                        if (!string.IsNullOrEmpty(cellText) && cellText != "Free" && !cellText.Contains("&nbsp;"))
                        {
                            e.Row.Cells[i].BackColor = System.Drawing.ColorTranslator.FromHtml("#ffcccc");
                            e.Row.Cells[i].ForeColor = System.Drawing.ColorTranslator.FromHtml("#cc0000");
                            e.Row.Cells[i].Font.Bold = true;
                        }
                        else
                        {
                            e.Row.Cells[i].BackColor = System.Drawing.ColorTranslator.FromHtml("#e6f9e6");
                            e.Row.Cells[i].ForeColor = System.Drawing.Color.Black;
                        }
                    }
                    return;
                }

                // 解析月份
                if (!DateTime.TryParse(monthValue + "-01", out reportMonth))
                {
                    reportMonth = DateTime.Today;
                    daysInMonth = DateTime.DaysInMonth(reportMonth.Year, reportMonth.Month);
                }

                // 取得 GridView 的資料來源以解析欄位名稱
                DataRowView rowView = e.Row.DataItem as DataRowView;
                if (rowView == null) return;
                DataTable dataTable = rowView.Row.Table;

                // 檢查每個欄位是否有預約，並設定顏色
                // 欄位結構：索引 0 = TimeSlot，索引 1 開始 = Room1_Day1, Room1_Day2, ..., Room1_DayN, Room2_Day1, ...
                for (int colIndex = 1; colIndex < e.Row.Cells.Count && colIndex < dataTable.Columns.Count; colIndex++)
                {
                    string columnName = dataTable.Columns[colIndex].ColumnName;
                    
                    // 從欄位名稱解析日期：格式為 {room}_{day}
                    int day = 0;
                    if (columnName.Contains("_"))
                    {
                        string[] parts = columnName.Split('_');
                        if (parts.Length >= 2 && int.TryParse(parts[parts.Length - 1], out day))
                        {
                            // 成功解析日期
                        }
                    }
                    
                    // 如果無法從欄位名稱解析，使用索引計算（備用方案）
                    if (day == 0)
                    {
                        day = ((colIndex - 1) % daysInMonth) + 1;
                    }
                    
                    DateTime currentDate = new DateTime(reportMonth.Year, reportMonth.Month, day);
                    DayOfWeek dayOfWeek = currentDate.DayOfWeek;
                    bool isSaturday = (dayOfWeek == DayOfWeek.Saturday);
                    bool isSunday = (dayOfWeek == DayOfWeek.Sunday);
                    bool isWeekend = (isSaturday || isSunday);

                    // 取得儲存格文字
                    string cellText = e.Row.Cells[colIndex].Text.Trim();

                    // 設定顏色
                    if (!string.IsNullOrEmpty(cellText) && cellText != "Free" && !cellText.Contains("&nbsp;"))
                    {
                        // 已預約的欄位
                        if (isWeekend)
                        {
                            // 週末已預約：使用較深的紅色
                            e.Row.Cells[colIndex].BackColor = System.Drawing.ColorTranslator.FromHtml("#ffaaaa");
                            e.Row.Cells[colIndex].ForeColor = System.Drawing.ColorTranslator.FromHtml("#990000");
                        }
                        else
                        {
                            // 平日已預約：使用原本的紅色
                            e.Row.Cells[colIndex].BackColor = System.Drawing.ColorTranslator.FromHtml("#ffcccc");
                            e.Row.Cells[colIndex].ForeColor = System.Drawing.ColorTranslator.FromHtml("#cc0000");
                        }
                        e.Row.Cells[colIndex].Font.Bold = true;
                    }
                    else
                    {
                        // Free 的欄位
                        if (isWeekend)
                        {
                            // 週末：使用淺色背景以區分
                            if (isSaturday)
                            {
                                // 週六：淺藍灰色
                                e.Row.Cells[colIndex].BackColor = System.Drawing.ColorTranslator.FromHtml("#e8f4f8");
                            }
                            else if (isSunday)
                            {
                                // 週日：淺灰紫色
                                e.Row.Cells[colIndex].BackColor = System.Drawing.ColorTranslator.FromHtml("#f0e8f8");
                            }
                        }
                        else
                        {
                            // 平日：使用原本的綠色背景
                            e.Row.Cells[colIndex].BackColor = System.Drawing.ColorTranslator.FromHtml("#e6f9e6");
                        }
                        e.Row.Cells[colIndex].ForeColor = System.Drawing.Color.Black;
                    }
                }
            }
        }

        // 取得月報表的預約資料
        private DataTable GetMonthlyBookingData(DateTime month, string siteCode, List<string> rooms)
        {
            DataTable dt = new DataTable();
            string connStr = ConfigurationManager.ConnectionStrings["HR_MeetingRoom"].ConnectionString;
            
            DateTime startDate = new DateTime(month.Year, month.Month, 1);
            DateTime endDate = startDate.AddMonths(1).AddDays(-1);

            using (SqlConnection conn = new SqlConnection(connStr))
            {
                string roomList = string.Join("','", rooms);
                string query = $@"
                    SELECT Room, BK_Date, TS_Code, Dept, CreatedBy, BK_Status
                    FROM MeetingRoom_Booking
                    WHERE SiteCode = @SiteCode
                    AND BK_Date >= @StartDate
                    AND BK_Date <= @EndDate
                    AND Room IN ('{roomList}')
                    AND BK_Status = 'BOOKED'
                    ORDER BY Room, BK_Date, TS_Code";

                using (SqlCommand cmd = new SqlCommand(query, conn))
                {
                    cmd.Parameters.AddWithValue("@SiteCode", siteCode);
                    cmd.Parameters.AddWithValue("@StartDate", startDate);
                    cmd.Parameters.AddWithValue("@EndDate", endDate);
                    
                    using (SqlDataAdapter da = new SqlDataAdapter(cmd))
                    {
                        da.Fill(dt);
                    }
                }
            }
            return dt;
        }
    }

}


