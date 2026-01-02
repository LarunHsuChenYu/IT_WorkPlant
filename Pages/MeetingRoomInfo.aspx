<%@ Page Language="C#" AutoEventWireup="true" EnableEventValidation="false" 
    CodeBehind="MeetingRoomInfo.aspx.cs" Inherits="EIP_BW.EIP.HR.MeetingRoomInfo" %>
<%@ Register Assembly="System.Web.Extensions" Namespace="System.Web.UI" TagPrefix="asp" %>
<!DOCTYPE html>
<html lang="zh">
<head runat="server">
    <meta http-equiv="Content-Type" content="text/html; charset=utf-8"/>
    <meta name="viewport" content="width=device-width, initial-scale=1">
    <title>Meeting Room Information Management</title>
    <link href="https://cdn.jsdelivr.net/npm/bootstrap@5.3.2/dist/css/bootstrap.min.css" rel="stylesheet" />
    <link href="https://cdn.jsdelivr.net/npm/sweetalert2@11/dist/sweetalert2.min.css" rel="stylesheet" />
    <script src="https://cdn.jsdelivr.net/npm/sweetalert2@11"></script>
    <style>
    body { background: #f6f9fc; font-family: 'Segoe UI', sans-serif; margin: 0; padding: 0; }
    .gradient-header { background-color: #ffffff; padding: 1rem 2rem; border-top-left-radius: 1rem; border-top-right-radius: 1rem; display: flex; align-items: center; justify-content: space-between; }
    .table-header-softblue thead th { background-color: #607d8b; color: white !important; font-weight: bold; text-align: center; border: 1px solid #ffffff; }
    .table td, .table th { border: 1px solid #dee2e6 !important; padding: 12px !important; vertical-align: middle; text-align: center; font-size: 1rem !important; }
    .btn-primary-soft { background-color: #3399ff; color: white; font-weight: bold; border: none; border-radius: 6px; transition: background-color 0.2s ease-in-out; }
    .btn-primary-soft:hover { background-color: #1f7edb; }
    .card { box-shadow: none !important; }
    label.form-label { font-size: 1.1rem !important; font-weight: 600; }
    .form-select, .btn, .form-control { font-size: 1.05rem !important; }
    .container-fluid { padding: 0; margin: 0; width: 100%; }
    /* 彈窗模式樣式 */
    .modal-mode .container-fluid { padding: 1rem; }
    .modal-mode .gradient-header { border-radius: 0; padding: 0.75rem 1rem; }
    </style>
</head>
<body>
    <form id="form1" runat="server">
        <asp:ScriptManager runat="server" ID="ScriptManager1" />
        <div class="container-fluid p-3">
            <div class="card shadow rounded-4">
                <div class="gradient-header d-flex justify-content-between align-items-center rounded-top px-4 py-3">
                    <h4 class="fw-bold mb-0 text-dark d-flex align-items-center" style="font-size: 1.8rem;">
                        <img src="/Images/calendar.gif" alt="Calendar" style="height: 48px; width: 48px; margin-right: 10px;" />
                        <asp:Label ID="lblTitle" runat="server" Text="會議室資訊維護"></asp:Label>
                    </h4>
                    <div class="d-flex align-items-center gap-2">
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
                    <asp:Label ID="lblMessage" runat="server" CssClass="alert alert-warning d-none" />
                    
                    <div class="row mb-3">
                        <div class="col-md-12">
                            <div class="d-flex justify-content-between align-items-center mb-3">
                                <h5 class="mb-0"><asp:Label ID="lblRoomList" runat="server" Text="會議室列表"></asp:Label></h5>
                                <asp:Button ID="btnAddNew" runat="server" Text="新增會議室" CssClass="btn btn-primary-soft" OnClick="btnAddNew_Click" />
                            </div>
                        </div>
                    </div>

                    <div class="table-responsive">
                        <asp:UpdatePanel ID="UpdatePanel1" runat="server" UpdateMode="Always" ChildrenAsTriggers="true">
                            <ContentTemplate>
                                <asp:GridView ID="GridView1" runat="server"
                                    AutoGenerateColumns="false"
                                    CssClass="table table-bordered table-hover text-center align-middle table-header-softblue"
                                    UseAccessibleHeader="true"
                                    HeaderStyle-BackColor="#607d8b"
                                    HeaderStyle-ForeColor="White"
                                    HeaderStyle-Font-Bold="true"
                                    OnRowCommand="GridView1_RowCommand"
                                    OnRowEditing="GridView1_RowEditing"
                                    OnRowCancelingEdit="GridView1_RowCancelingEdit"
                                    OnRowUpdating="GridView1_RowUpdating"
                                    OnRowDeleting="GridView1_RowDeleting"
                                    OnRowDataBound="GridView1_RowDataBound"
                                    DataKeyNames="SiteCode,Room"
                                    EnableViewState="true">
                                    <Columns>
                                        <asp:BoundField DataField="SiteCode" HeaderText="廠區別" ReadOnly="true" ItemStyle-Width="10%" />
                                        <asp:BoundField DataField="Room" HeaderText="會議室代碼" ReadOnly="true" ItemStyle-Width="10%" />
                                        <asp:TemplateField HeaderText="會議室名稱" ItemStyle-Width="20%">
                                            <ItemTemplate>
                                                <asp:Label ID="lblRoomName" runat="server" Text='<%# Eval("RoomName") %>' />
                                            </ItemTemplate>
                                            <EditItemTemplate>
                                                <asp:TextBox ID="txtRoomName" runat="server" Text='<%# Bind("RoomName") %>' CssClass="form-control" />
                                            </EditItemTemplate>
                                        </asp:TemplateField>
                                        <asp:TemplateField HeaderText="容量" ItemStyle-Width="10%">
                                            <ItemTemplate>
                                                <asp:Label ID="lblCapacity" runat="server" Text='<%# Eval("Capacity") %>' />
                                            </ItemTemplate>
                                            <EditItemTemplate>
                                                <asp:TextBox ID="txtCapacity" runat="server" Text='<%# Bind("Capacity") %>' CssClass="form-control" TextMode="Number" />
                                            </EditItemTemplate>
                                        </asp:TemplateField>
                                        <asp:TemplateField HeaderText="啟用狀態" ItemStyle-Width="10%">
                                            <ItemTemplate>
                                                <asp:Label ID="lblIsActive" runat="server" Text='<%# Convert.ToBoolean(Eval("IsActive")) ? "啟用" : "停用" %>' />
                                            </ItemTemplate>
                                            <EditItemTemplate>
                                                <asp:CheckBox ID="chkIsActive" runat="server" Checked='<%# Convert.ToBoolean(Eval("IsActive")) %>' />
                                            </EditItemTemplate>
                                        </asp:TemplateField>
                                        <asp:BoundField DataField="CreatedAt" HeaderText="建立時間" ReadOnly="true" ItemStyle-Width="15%" DataFormatString="{0:yyyy/MM/dd HH:mm}" />
                                        <asp:TemplateField HeaderText="操作" ItemStyle-Width="25%">
                                            <ItemTemplate>
                                                <asp:Button ID="btnEdit" runat="server" Text="編輯" CommandName="Edit" CssClass="btn btn-sm btn-primary me-1" />
                                                <asp:Button ID="btnDelete" runat="server" Text="刪除" CommandName="Delete" CssClass="btn btn-sm btn-danger" 
                                                    OnClientClick="return confirm('確定要刪除此會議室嗎？');" />
                                            </ItemTemplate>
                                            <EditItemTemplate>
                                                <asp:Button ID="btnUpdate" runat="server" Text="更新" CommandName="Update" CssClass="btn btn-sm btn-success me-1" />
                                                <asp:Button ID="btnCancel" runat="server" Text="取消" CommandName="Cancel" CssClass="btn btn-sm btn-secondary" />
                                            </EditItemTemplate>
                                        </asp:TemplateField>
                                    </Columns>
                                </asp:GridView>
                            </ContentTemplate>
                        </asp:UpdatePanel>
                    </div>

                    <!-- 新增/編輯表單 -->
                    <asp:Panel ID="pnlAddEdit" runat="server" Visible="false" CssClass="mt-4">
                        <div class="card">
                            <div class="card-header bg-primary text-white">
                                <h5 class="mb-0">
                                    <asp:Label ID="lblFormTitle" runat="server" Text="新增會議室" />
                                </h5>
                            </div>
                            <div class="card-body">
                                <div class="row g-3">
                                    <div class="col-md-6">
                                        <label class="form-label"><asp:Label ID="lblSiteCodeLabel" runat="server" Text="廠區別"></asp:Label> <span class="text-danger">*</span></label>
                                        <asp:DropDownList ID="ddlSiteCode" runat="server" CssClass="form-select" required="true">
                                            <asp:ListItem Text="---請選擇---" Value="" />
                                        </asp:DropDownList>
                                    </div>
                                    <div class="col-md-6">
                                        <label class="form-label"><asp:Label ID="lblRoomCodeLabel" runat="server" Text="會議室代碼"></asp:Label> <span class="text-danger">*</span></label>
                                        <asp:TextBox ID="txtRoom" runat="server" CssClass="form-control" required="true" />
                                    </div>
                                    <div class="col-md-12">
                                        <label class="form-label"><asp:Label ID="lblRoomNameLabel" runat="server" Text="會議室名稱"></asp:Label> <span class="text-danger">*</span></label>
                                        <asp:TextBox ID="txtRoomName" runat="server" CssClass="form-control" required="true" />
                                    </div>
                                    <div class="col-md-6">
                                        <label class="form-label"><asp:Label ID="lblCapacityLabel" runat="server" Text="容量"></asp:Label> <span class="text-danger">*</span></label>
                                        <asp:TextBox ID="txtCapacity" runat="server" CssClass="form-control" TextMode="Number" min="1" required="true" />
                                    </div>
                                    <div class="col-md-6">
                                        <label class="form-label"><asp:Label ID="lblStatusLabel" runat="server" Text="啟用狀態"></asp:Label></label>
                                        <div class="mt-2">
                                            <asp:CheckBox ID="chkIsActive" runat="server" Text="啟用" Checked="true" />
                                        </div>
                                    </div>
                                    <div class="col-md-12">
                                        <asp:Button ID="btnSave" runat="server" Text="儲存" CssClass="btn btn-primary-soft me-2" OnClick="btnSave_Click" />
                                        <asp:Button ID="btnCancel" runat="server" Text="取消" CssClass="btn btn-secondary" OnClick="btnCancel_Click" />
                                    </div>
                                </div>
                            </div>
                        </div>
                    </asp:Panel>
                </div>
            </div>
        </div>
    </form>
    <script src="https://cdn.jsdelivr.net/npm/bootstrap@5.3.2/dist/js/bootstrap.bundle.min.js"></script>
    <script type="text/javascript">
        function changeLang(lang) {
            window.location.href = '<%= Request.Path %>?lang=' + lang;
        }
    </script>
</body>
</html>
