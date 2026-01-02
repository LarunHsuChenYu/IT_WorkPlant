<%@ Page Language="C#" AutoEventWireup="true" EnableEventValidation="false" 
    CodeBehind="MeetingRoomBooking.aspx.cs" Inherits="EIP_BW.EIP.HR.MeetingRoomBooking" %>
<%@ Register Assembly="System.Web.Extensions" Namespace="System.Web.UI" TagPrefix="asp" %>
<!DOCTYPE html>
<html lang="zh">
<head runat="server">
    <meta http-equiv="Content-Type" content="text/html; charset=utf-8"/>
    <meta name="viewport" content="width=device-width, initial-scale=1">
    <title>Meeting Room Booking</title>
    <link href="https://cdn.jsdelivr.net/npm/bootstrap@5.3.2/dist/css/bootstrap.min.css" rel="stylesheet" />
    <link href="https://cdn.jsdelivr.net/npm/sweetalert2@11/dist/sweetalert2.min.css" rel="stylesheet" />
    <script src="https://cdn.jsdelivr.net/npm/sweetalert2@11"></script>
    <style>
    body { background: #f6f9fc; font-family: 'Segoe UI', sans-serif; }
    .bg-light-green { background-color: #e0f7ea; border-left: 5px solid #198754; border-radius: 0.75rem; }
    .gradient-header { background-color: #ffffff; padding: 1rem 2rem; border-top-left-radius: 1rem; border-top-right-radius: 1rem; display: flex; align-items: center; justify-content: space-between; }
    .btn-blue-soft { background-color: #cfe2ff; color: #084298; font-weight: bold; border: none; border-radius: 6px; transition: background-color 0.2s ease-in-out; }
    .btn-blue-soft:hover { background-color: #b6d4fe; }
    .avatar { display: flex; align-items: center; gap: 10px; font-weight: bold; }
    .avatar img { width: 40px; height: 40px; border-radius: 50%; object-fit: cover; }
    .equal-width-btn { min-width: 130px; }
    .card { box-shadow: none !important; }
    .custom-calendar { border-radius: 6px; border: 1px solid #dee2e6; padding: 0.3rem; background-color: rgba(0,0,0,0.05); max-width: 100%; margin-bottom: 0.5rem; font-size: 0.75rem; }
    .custom-calendar table { width: 100%; border-collapse: collapse; font-family: 'Segoe UI', sans-serif; font-size: 0.75rem; border-radius: 6px; box-shadow: 0 1px 3px rgba(0,0,0,0.05); }
    .custom-calendar .calendar-month-table { overflow: visible !important; }
    .custom-calendar th { background-color: #f8f9fa; font-weight: bold; padding: 0.3rem; border: 1px solid #dee2e6; }
    .custom-calendar td { padding: 0.3rem; height: 1.6rem; text-align: center; border: 1px solid #dee2e6; transition: background-color 0.2s ease-in-out; }
    .custom-calendar .TodayDay { background-color: #0d6efd !important; color: white !important; font-weight: bold; border-radius: 4px; }
    .custom-calendar .SelectedDay { background-color: #6610f2 !important; color: #fff !important; }
    .custom-calendar .OtherMonthDay { color: #ccc; }
    .table-header-softblue thead th { background-color: #607d8b; color: white !important; font-weight: bold; text-align: center; border: 1px solid #ffffff; }
    .table td, .table th { border: 1px solid #a2d8a2 !important; vertical-align: middle; text-align: center; font-size: 1.15rem !important; color: #256029 !important; font-weight: 600; }
    .free-style { display: flex; align-items: center; justify-content: center; width: 100%; height: 100%; font-weight: 600; font-size: 1.1rem; background-color: #e6f9e6; color: #000 !important; }
    .bg-panel-darkblue { background-color: #d5e2e8 !important; border-radius: 12px; color: white; }
    .my-green-table tbody tr:nth-child(odd) td { background-color: #ffffff !important; }
    .my-green-table tbody tr:nth-child(even) td { background-color: #f0f4f8 !important; }
    .meeting-title { color: #3399ff !important; }
    .btn-primary-soft { background-color: #3399ff; color: white; font-weight: bold; border: none; border-radius: 6px; transition: background-color 0.2s ease-in-out; }
    .btn-primary-soft:hover { background-color: #1f7edb; }
    label.form-label { font-size: 1.1rem !important; font-weight: 600; }
    .form-select, .btn, .form-control { font-size: 1.05rem !important; }
    .custom-calendar th, .custom-calendar td { font-size: 0.95rem !important; }
    .table th, .table td { font-size: 1.05rem !important; }
    .table td, .table th { border: 1px solid #dee2e6 !important; padding: 12px !important; vertical-align: middle; text-align: center; font-size: 1.15rem !important; color: #000 !important; }
    .booked-style { background-color: #ffe5e5 !important; color: #cc0000 !important; font-size: 1.1rem; font-weight: 800; padding: 6px; border-radius: 6px; text-align: center; letter-spacing: 0.5px; text-shadow: 0 0 1px rgba(255, 0, 0, 0.15); }
    /* 固定 TimeSlot 欄位 */
    .sticky-column { position: sticky !important; left: 0 !important; z-index: 5 !important; background-color: inherit !important; }
    .sticky-header { position: sticky !important; left: 0 !important; z-index: 10 !important; background-color: #607d8b !important; }
    </style>
</head>
<body>
    <form id="form1" runat="server">
        <asp:ScriptManager runat="server" ID="ScriptManager1" />
        <asp:HiddenField ID="hfActiveTab" runat="server" Value="calendar-view" />
        <div class="container-fluid p-0 m-0" style="width: 100%;">
            <div class="card shadow rounded-4">
                <div class="gradient-header d-flex justify-content-between align-items-center rounded-top px-4 py-3">
                    <h4 class="fw-bold mb-0 text-dark d-flex align-items-center" style="font-size: 1.8rem;">
                        <img src="/Images/calendar.gif" alt="Calendar" style="height: 48px; width: 48px; margin-right: 10px;" />
                        <span class="meeting-title">
                            <asp:Label ID="lblTitle" runat="server" Text="Meeting Room Booking"></asp:Label>
                        </span>
                    </h4>
                    <div class="d-flex align-items-center gap-2">
                        <asp:Button ID="btnRoomManagement" runat="server" Text="會議室管理" CssClass="btn btn-outline-primary d-none" OnClientClick="openRoomManagementModal(); return false;" />
                        <div class="dropdown">
                            <a class="btn btn-outline-secondary dropdown-toggle" href="#" id="langDropdown" role="button" data-bs-toggle="dropdown" aria-expanded="false" style="min-width: 120px;">
                                <span id="langDisplay">
                                    <% string lang = Session["lang"] != null ? Session["lang"].ToString() : "en"; %>
                                    <img src="/Images/<%= lang == "th" ? "Thai.png" : (lang == "zh" ? "Taiwan.png" : (lang == "vn" ? "Vietnam.png" : "English.png")) %>" alt="flag" style="width: 20px; margin-right: 5px;">
                                    <%= lang == "th" ? "ภาษาไทย" : (lang == "zh" ? "中文" : (lang == "vn" ? "Tiếng Việt" : "English")) %>
                                </span>
                            </a>
                            <ul class="dropdown-menu" aria-labelledby="langDropdown">
                                <%--<li><a class="dropdown-item" href="#" onclick="changeLang('th'); return false;"><img src="/Images/Thai.png" alt="Thai" style="width: 20px; margin-right: 5px;">ภาษาไทย</a></li>--%>
                                <li><a class="dropdown-item" href="#" onclick="changeLang('en'); return false;"><img src="/Images/English.png" alt="English" style="width: 20px; margin-right: 5px;">English</a></li>
                                <li><a class="dropdown-item" href="#" onclick="changeLang('zh'); return false;"><img src="/Images/Taiwan.png" alt="Chinese" style="width: 20px; margin-right: 5px;">中文</a></li>
                                <li><a class="dropdown-item" href="#" onclick="changeLang('vn'); return false;"><img src="/Images/Vietnam.png" alt="Vietnamese" style="width: 20px; margin-right: 5px;">Tiếng Việt</a></li>
                            </ul>
                        </div>
                        <div class="avatar-circle bg-white text-dark p-0" style="width: 48px; height: 48px; overflow: hidden;">
                            <img src="/Images/profile1.gif" alt="avatar" style="width: 100%; height: auto;" />
                        </div>
                        <div class="text-end">
                            <asp:Label ID="lblUser" runat="server" CssClass="fw-bold text-dark d-block" />
                            <asp:Label ID="lblDept" runat="server" CssClass="text-muted" />
                        </div>
                    </div>
                </div>

                <div class="card-body p-4">
                    <!-- 共用的篩選條件（兩個 Tab 共用） -->
                    <div class="row g-4 mb-4">
                        <div class="col-md-12">
                            <div class="row g-4">
                                <div class="col-md-3">
                                    <label class="form-label"><asp:Label ID="lblSiteCodeLabel" runat="server" Text="廠區別"></asp:Label></label>
                                    <asp:DropDownList ID="siteCodeList" runat="server" CssClass="form-select" AutoPostBack="true" OnSelectedIndexChanged="siteCodeList_SelectedIndexChanged" />
                                </div>
                                <div class="col-md-3">
                                    <label class="form-label"><asp:Label ID="lblRoomLabel" runat="server" Text="Room"></asp:Label></label>
                                    <asp:DropDownList ID="roomList" runat="server" CssClass="form-select" />
                                </div>
                            </div>
                            <div class="row g-4">
                                <div class="col-md-2">
                                    <label class="form-label"><asp:Label ID="lblDateLabel" runat="server" Text="Date"></asp:Label></label>
                                    <div class="input-group mb-2">
                                        <asp:DropDownList ID="ddlYear" runat="server" CssClass="form-select" AutoPostBack="true" OnSelectedIndexChanged="ddlYear_SelectedIndexChanged" Style="width: 45%;" />
                                        <asp:DropDownList ID="ddlMonth" runat="server" CssClass="form-select" AutoPostBack="true" OnSelectedIndexChanged="ddlMonth_SelectedIndexChanged" Style="width: 55%;" />
                                    </div>
                                    <div class="input-group">
                                        <asp:TextBox ID="txtBookingDate" runat="server" CssClass="form-control" ReadOnly="true" />
                                        <button type="button" class="btn btn-outline-secondary" onclick="showCalendar()">📅</button>
                                    </div>
                                    <asp:Calendar ID="Calendar1" runat="server" CssClass="custom-calendar" OnSelectionChanged="Calendar1_SelectionChanged" OnVisibleMonthChanged="Calendar1_VisibleMonthChanged" OnDayRender="Calendar1_DayRender" ShowTitle="true" TitleFormat="MonthYear" Style="display:none;" />
                                </div>
                                <div class="col-md-2">
                                    <label class="form-label"><asp:Label ID="lblStartLabel" runat="server" Text="Start Time"></asp:Label></label>
                                    <asp:DropDownList ID="startTimeList" runat="server" CssClass="form-select" />
                                </div>
                                <div class="col-md-2">
                                    <label class="form-label"><asp:Label ID="lblEndLabel" runat="server" Text="End Time"></asp:Label></label>
                                    <asp:DropDownList ID="endTimeList" runat="server" CssClass="form-select" />
                                </div>
                            </div>
                        </div>
                        <div class="col-md-12">
                            <label class="form-label invisible"><asp:Label ID="lblActionsLabel" runat="server" Text="Actions"></asp:Label></label>
                            <div class="d-flex justify-content-center gap-3 flex-wrap">
                                <asp:Button ID="submitButton" runat="server" Text="Book Room" OnClick="submitButton_Click" CssClass="btn btn-primary px-4 py-2 fw-bold equal-width-btn" />
                                <div style="width: 150px;">
                                    <asp:Button ID="btnEditMode" runat="server" Text="Edit" OnClick="btnEditMode_Click" CssClass="btn btn-outline-primary w-100 fw-bold" />
                                    <asp:Button ID="btnExitEditMode" runat="server" Text="Finish Editing" OnClick="btnExitEditMode_Click" CssClass="btn btn-outline-secondary w-100 fw-bold d-none" />
                                </div>
                                <asp:DropDownList ID="departmentList" runat="server" CssClass="form-select w-auto d-none" />
                            </div>
                        </div>
                    </div>

                    <div id="export-zone">
                        <!-- Tab Navigation -->
                        <ul class="nav nav-tabs mb-3" id="viewTabs" role="tablist">
                            <li class="nav-item" role="presentation">
                                <button class="nav-link active" id="calendar-tab" data-bs-toggle="tab" data-bs-target="#calendar-view" type="button" role="tab" aria-controls="calendar-view" aria-selected="true" onclick="setActiveTab('calendar-view')">
                                    <i class="bi bi-calendar-event"></i> <asp:Label ID="lblTabCalendar" runat="server" Text="Calendar View"></asp:Label>
                                </button>
                            </li>
                            <li class="nav-item" role="presentation">
                                <button class="nav-link" id="report-tab" data-bs-toggle="tab" data-bs-target="#report-view" type="button" role="tab" aria-controls="report-view" aria-selected="false" onclick="setActiveTab('report-view')">
                                    <i class="bi bi-table"></i> <asp:Label ID="lblTabReport" runat="server" Text="Monthly Report"></asp:Label>
                                </button>
                            </li>
                        </ul>

                        <!-- Tab Content -->
                        <div class="tab-content" id="viewTabsContent">
                            <!-- Tab 1: Calendar View (現有的日曆視圖) -->
                            <div class="tab-pane fade show active" id="calendar-view" role="tabpanel" aria-labelledby="calendar-tab">
                                <div class="row">
                                    <div class="col-md-9">
                                        <div class="table-responsive">
                                            <asp:UpdatePanel ID="UpdatePanel1" runat="server" UpdateMode="Conditional">
                                                <ContentTemplate>
                                                    <asp:Button ID="btnRefreshCalendar" runat="server" CssClass="d-none" OnClick="btnRefreshCalendar_Click" />
                                                    <asp:GridView ID="GridView1" runat="server"
                                                        AutoGenerateColumns="false"
                                                        CssClass="table table-bordered text-center align-middle table-header-softblue my-green-table"
                                                        UseAccessibleHeader="true"
                                                        HeaderStyle-BackColor="Transparent"
                                                        DataKeyNames="TimeSlot"
                                                        OnRowCommand="GridView1_RowCommand"
                                                        OnRowDataBound="GridView1_RowDataBound">
                                                        <RowStyle CssClass="table-light" />
                                                        <AlternatingRowStyle CssClass="table-white" />
                                                        <SelectedRowStyle CssClass="table-secondary fw-bold" />
                                                        <Columns>
                                                            <asp:BoundField DataField="TimeSlot" HeaderText="TimeSlot">
                                                                <ItemStyle Width="15%" />
                                                            </asp:BoundField>
                                                        </Columns>
                                                    </asp:GridView>
                                                </ContentTemplate>
                                            </asp:UpdatePanel>
                                        </div>
                                    </div>
                                    <div class="col-md-3">
                                        <asp:Panel ID="pnlBookingResult" runat="server" CssClass="card shadow-sm p-3 bg-panel-darkblue h-100" Visible="true">
                                            <div class="fw-bold text-dark mb-2"><asp:Label ID="lblSummary" runat="server" Text="✨ Booking Summary ✨"></asp:Label></div>
                                            <div class="mb-2">
                                                <label class="form-label fw-semibold text-muted"><asp:Label ID="lblSummaryDate" runat="server" Text="Date"></asp:Label></label>
                                                <asp:Label ID="lblDate" runat="server" Text="-" CssClass="form-control text-center bg-white fw-bold" />
                                            </div>
                                            <div class="mb-2">
                                                <div class="fw-semibold text-muted"><asp:Label ID="lblSummaryDept" runat="server" Text="Department"></asp:Label></div>
                                                <asp:Label ID="lblDeptBooked" runat="server" Text="-" CssClass="form-control text-center bg-white fw-bold" />
                                            </div>
                                            <div class="mb-2">
                                                <div class="fw-semibold text-muted"><asp:Label ID="lblSummaryRoom" runat="server" Text="Room"></asp:Label></div>
                                                <asp:Label ID="lblRoom" runat="server" Text="-" CssClass="form-control text-center bg-white fw-bold" />
                                            </div>
                                            <div class="mb-2">
                                                <div class="fw-semibold text-muted"><asp:Label ID="lblSummaryStart" runat="server" Text="Start Time"></asp:Label></div>
                                                <asp:Label ID="lblStart" runat="server" Text="-" CssClass="form-control text-center bg-white fw-bold" />
                                            </div>
                                            <div class="mb-2">
                                                <div class="fw-semibold text-muted"><asp:Label ID="lblSummaryEnd" runat="server" Text="End Time"></asp:Label></div>
                                                <asp:Label ID="lblEnd" runat="server" Text="-" CssClass="form-control text-center bg-white fw-bold" />
                                            </div>
                                            <asp:Button ID="btnExport" runat="server" Text="📥 Export booking as image" CssClass="btn btn-outline-primary mt-3 w-100" OnClientClick="captureResult(); return false;" />
                                            <hr />
                                            <div class="text-center mt-3">
                                                <img src="/Images/room.gif?v=2" alt="room icon" class="img-fluid" style="max-width: 160px;" />
                                            </div>
                                        </asp:Panel>
                                    </div>
                                </div>
                            </div>

                            <!-- Tab 2: Monthly Report View (月報表視圖) -->
                            <div class="tab-pane fade" id="report-view" role="tabpanel" aria-labelledby="report-tab">
                                <div class="row mb-3">
                                    <div class="col-md-4">
                                        <label class="form-label"><asp:Label ID="lblReportMonth" runat="server" Text="Month"></asp:Label></label>
                                        <asp:DropDownList ID="reportMonthList" runat="server" CssClass="form-select" AutoPostBack="true" OnSelectedIndexChanged="reportMonthList_SelectedIndexChanged" />
                                    </div>
                                    <div class="col-md-4">
                                        <label class="form-label"><asp:Label ID="lblReportRoom" runat="server" Text="Room"></asp:Label></label>
                                        <asp:DropDownList ID="reportRoomList" runat="server" CssClass="form-select" AutoPostBack="true" OnSelectedIndexChanged="reportRoomList_SelectedIndexChanged">
                                            <asp:ListItem Text="---All Rooms---" Value="" />
                                        </asp:DropDownList>
                                    </div>
                                </div>
                                <div class="table-responsive" style="max-height: 70vh; overflow-x: auto; overflow-y: auto;">
                                    <asp:UpdatePanel ID="UpdatePanel2" runat="server" UpdateMode="Conditional">
                                        <ContentTemplate>
                                            <asp:GridView ID="GridView2" runat="server"
                                                AutoGenerateColumns="true"
                                                CssClass="table table-bordered table-sm text-center align-middle table-header-softblue"
                                                UseAccessibleHeader="true"
                                                HeaderStyle-BackColor="#607d8b"
                                                HeaderStyle-ForeColor="White"
                                                HeaderStyle-Font-Bold="true"
                                                OnRowDataBound="GridView2_RowDataBound">
                                                <RowStyle CssClass="table-light" />
                                                <AlternatingRowStyle CssClass="table-white" />
                                            </asp:GridView>
                                        </ContentTemplate>
                                    </asp:UpdatePanel>
                                </div>
                            </div>
                        </div>
                    </div>
                </div>
            </div>
        </div>

        <!-- 會議室管理 Modal -->
        <div class="modal fade" id="roomManagementModal" tabindex="-1" aria-labelledby="roomManagementModalLabel" aria-hidden="true">
            <div class="modal-dialog modal-xl modal-dialog-scrollable" style="max-width: 95%; height: 90vh;">
                <div class="modal-content" style="height: 100%;">
                    <div class="modal-header">
                        <h5 class="modal-title" id="roomManagementModalLabel">會議室資訊維護</h5>
                        <button type="button" class="btn-close" data-bs-dismiss="modal" aria-label="Close"></button>
                    </div>
                    <div class="modal-body" style="padding: 0; height: calc(100% - 120px); overflow: hidden;">
                        <iframe id="roomManagementFrame" src="MeetingRoomInfo.aspx" style="width: 100%; height: 100%; border: none;"></iframe>
                    </div>
                    <div class="modal-footer">
                        <button type="button" class="btn btn-secondary" data-bs-dismiss="modal">關閉</button>
                    </div>
                </div>
            </div>
        </div>
    </form>
    <script src="https://cdn.jsdelivr.net/npm/bootstrap@5.3.2/dist/js/bootstrap.bundle.min.js"></script>
    <script src="https://cdnjs.cloudflare.com/ajax/libs/html2canvas/1.4.1/html2canvas.min.js"></script>
    <script type="text/javascript">
        function captureResult() {
            const elementToCapture = document.querySelector("#export-zone");
            html2canvas(elementToCapture, {
                scale: 1,
                useCORS: true,
                backgroundColor: "#ffffff",
                scrollX: 0,
                scrollY: 0
            }).then(function (canvas) {
                var link = document.createElement("a");
                link.download = "booking_summary.png";
                link.href = canvas.toDataURL();
                link.click();
            });
        }
        function showCalendar() {
            var calendar = document.getElementById("<%= Calendar1.ClientID %>");
            calendar.style.display = (calendar.style.display === "none") ? "block" : "none";
        }
        function changeLang(lang) {
            window.location.href = '<%= Request.Path %>?lang=' + lang;
        }
        
        // 保存當前 Tab 狀態
        function setActiveTab(tabId) {
            document.getElementById('<%= hfActiveTab.ClientID %>').value = tabId;
        }
        
        // 恢復 Tab 狀態
        function restoreActiveTab() {
            var activeTab = document.getElementById('<%= hfActiveTab.ClientID %>').value;
            if (activeTab) {
                var tabButton = document.querySelector('[data-bs-target="#' + activeTab + '"]');
                if (tabButton) {
                    var tab = new bootstrap.Tab(tabButton);
                    tab.show();
                }
            }
        }
        
        // 頁面載入時恢復 Tab 狀態
        document.addEventListener('DOMContentLoaded', function() {
            restoreActiveTab();
        });
        
        // 處理 Tab 切換事件
        var tabEl = document.querySelectorAll('button[data-bs-toggle="tab"]');
        tabEl.forEach(function(tab) {
            tab.addEventListener('shown.bs.tab', function (event) {
                var targetId = event.target.getAttribute('data-bs-target').substring(1);
                var previousTab = document.getElementById('<%= hfActiveTab.ClientID %>').value;
                setActiveTab(targetId);
                
                // 當從月視圖切換到日曆視圖時，觸發 PostBack 以重新綁定資料
                if (targetId === 'calendar-view' && previousTab === 'report-view') {
                    // 觸發隱藏的按鈕來刷新日曆視圖
                    var refreshBtn = document.getElementById('<%= btnRefreshCalendar.ClientID %>');
                    if (refreshBtn) {
                        refreshBtn.click();
                    }
                }
            });
        });

        // 開啟會議室管理彈窗
        function openRoomManagementModal() {
            var modal = new bootstrap.Modal(document.getElementById('roomManagementModal'));
            modal.show();
            
            // 當 Modal 關閉時，重新載入 iframe 以刷新資料
            var modalElement = document.getElementById('roomManagementModal');
            modalElement.addEventListener('hidden.bs.modal', function () {
                var iframe = document.getElementById('roomManagementFrame');
                iframe.src = iframe.src; // 重新載入
            }, { once: true });
        }
    </script>
</body>
</html>
