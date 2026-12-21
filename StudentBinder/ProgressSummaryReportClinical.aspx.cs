using Microsoft.Reporting.WebForms;
using System;
using System.Collections.Generic;
using System.Configuration;
using System.Globalization;
using System.Linq;
using System.Net;
using System.Web;
using System.Web.UI;
using System.Web.UI.WebControls;
using System.Data;
using System.Diagnostics;
using System.IO;
using System.Data.SqlClient;
using System.Drawing;
using NPOI.SS.UserModel;
using NPOI.XSSF.UserModel;
using NPOI.HSSF.UserModel;
using NPOI.SS.Util;

public partial class StudentBinder_ProgressSummaryReportClinical : System.Web.UI.Page
{
    clsSession sess = null;
    ClsTemplateSession ObjTempSess;
    clsData ObjData = null;
    clsData oData = null;
    DataTable allclsviewdata = new DataTable();
    DataTable dateandcount = new DataTable();
    DataTable allless = new DataTable();
    DataTable alldata = new DataTable();
    public bool checkhc_ssrs = false;    

    protected void Page_Load(object sender, EventArgs e)
    {
                //CPSR 
        if ((ConfigurationManager.AppSettings["CPSRDefault"].ToString() == "SSRS" && highcheck.Checked == true)
                    || (ConfigurationManager.AppSettings["CPSRDefault"].ToString() == "Highchart" && highcheck.Checked == false))
                {
                    checkhc_ssrs = true;
                }

        if ((ConfigurationManager.AppSettings["CPSRDefault"].ToString() == "SSRS" && highcheck.Checked == false)
                    || (ConfigurationManager.AppSettings["CPSRDefault"].ToString() == "Highchart" && highcheck.Checked == true))
                {
                    checkhc_ssrs = false;
                }       

        btnExport.Visible = false;
        clsview.Visible = false;
        Gvclsbehadate.Visible = false;
    }
   
    [Serializable]
    public class CustomReportCredentials : Microsoft.Reporting.WebForms.IReportServerCredentials
    {
        // local variable for network credential.
        private string _UserName;
        private string _PassWord;
        private string _DomainName;

        public CustomReportCredentials(string UserName, string PassWord, string DomainName)
        {
            _UserName = UserName;
            _PassWord = PassWord;
            _DomainName = DomainName;
        }
        public System.Security.Principal.WindowsIdentity ImpersonationUser
        {
            get
            {
                return null;  // not use ImpersonationUser
            }
        }
        public ICredentials NetworkCredentials
        {
            get
            {
                // use NetworkCredentials
                return new NetworkCredential(_UserName, _PassWord, _DomainName);
            }
        }
        public bool GetFormsCredentials(out Cookie authCookie, out string user,
            out string password, out string authority)
        {

            // not use FormsCredentials unless you have implements a custom autentication.
            authCookie = null;
            user = password = authority = null;
            return false;
        }
    }
    private bool Validation()
    {
        bool result = true;
        if (txtRepStart.Text == "")
        {
            result = false;
            tdMsg.InnerHtml = clsGeneral.warningMsg("Please Enter Start Date");
            return result;
        }
        if (txtrepEdate.Text == "")
        {
            result = false;
            tdMsg.InnerHtml = clsGeneral.warningMsg("Please Enter End Date");
            return result;
        }
        if (txtRepStart.Text != "")
        {
            DateTime dtst = new DateTime();
            dtst = DateTime.ParseExact(txtRepStart.Text.Trim().Replace("-", "/"), "MM/dd/yyyy", CultureInfo.InvariantCulture);
            if (dtst > DateTime.Now)
            {
                result = false;
                tdMsg.InnerHtml = clsGeneral.warningMsg("Invalid Start date");
                return result;
            }            
        }
        if (txtrepEdate.Text != "")
        {
            DateTime dtst = new DateTime();
            dtst = DateTime.ParseExact(txtrepEdate.Text.Trim().Replace("-", "/"), "MM/dd/yyyy", CultureInfo.InvariantCulture);
            if (dtst > DateTime.Now)
            {
                result = false;
                tdMsg.InnerHtml = clsGeneral.warningMsg("Invalid End date");
                return result;
            }            
        }
        if (txtRepStart.Text != "" && txtrepEdate.Text != "")
        {
            DateTime dtst = new DateTime();
            DateTime dted = new DateTime();
            dtst = DateTime.ParseExact(txtRepStart.Text.Trim().Replace("-", "/"), "MM/dd/yyyy", CultureInfo.InvariantCulture);
            dted = DateTime.ParseExact(txtrepEdate.Text.Trim().Replace("-", "/"), "MM/dd/yyyy", CultureInfo.InvariantCulture);
            if (dtst > dted)
            {
                result = false;
                tdMsg.InnerHtml = clsGeneral.warningMsg("Start date is must before the End date");
                return result;
            }            
        }
        return result;
    }

    private void GenerateReport()
    {
        ObjData = new clsData();
        tdMsg.InnerHtml = "";
        RV_ExcelReport.Visible = true;
        sess = (clsSession)Session["UserSession"];
        ObjTempSess = (ClsTemplateSession)Session["BiweeklySession"];
        DateTime dtst = new DateTime();
        DateTime dted = new DateTime();
        dtst = DateTime.ParseExact(txtRepStart.Text.Trim(), "MM/dd/yyyy", CultureInfo.InvariantCulture);
        dted = DateTime.ParseExact(txtrepEdate.Text.Trim(), "MM/dd/yyyy", CultureInfo.InvariantCulture);
        string StartDate = dtst.ToString("yyyy-MM-dd");
        string enddate = dted.ToString("yyyy-MM-dd");
        RV_ExcelReport.ServerReport.ReportServerCredentials = new CustomReportCredentials(ConfigurationManager.AppSettings["Username"], ConfigurationManager.AppSettings["Password"], ConfigurationManager.AppSettings["Domain"]);
        RV_ExcelReport.ServerReport.ReportPath = ConfigurationManager.AppSettings["ProgressSummaryReportClinical"];
        RV_ExcelReport.ShowParameterPrompts = false;
        ReportParameter[] parm = new ReportParameter[4];
        parm[0] = new ReportParameter("StudentId", sess.StudentId.ToString());
        parm[1] = new ReportParameter("StartDate", StartDate.ToString());
        parm[2] = new ReportParameter("EndDate", enddate.ToString());
        parm[3] = new ReportParameter("SchoolId", sess.SchoolId.ToString());
        this.RV_ExcelReport.ServerReport.SetParameters(parm);
        RV_ExcelReport.ServerReport.Refresh();
    }
    private void GenerateReportHighchart()
    {
        Stopwatch sw = Stopwatch.StartNew();
        clsReportExecutionLog csrplog = new clsReportExecutionLog();
        try
        {
            csrplog.StartTime = DateTime.Now;
        ObjData = new clsData();
        tdMsg.InnerHtml = "";
        sess = (clsSession)Session["UserSession"];
        ObjTempSess = (ClsTemplateSession)Session["BiweeklySession"];
        DateTime dtst = new DateTime();
        DateTime dted = new DateTime();
        dtst = DateTime.ParseExact(txtRepStart.Text.Trim(), "MM/dd/yyyy", CultureInfo.InvariantCulture);
        dted = DateTime.ParseExact(txtrepEdate.Text.Trim(), "MM/dd/yyyy", CultureInfo.InvariantCulture);
        string StartDate = dtst.ToString("yyyy-MM-dd");
        string enddate = dted.ToString("yyyy-MM-dd");
            csrplog.ReportName = "Clinical Progress Summary Report";
            csrplog.UserId = sess.LoginId;
            csrplog.ClassId = sess.Classid;
            csrplog.StudentId = sess.StudentId;
            csrplog.ServerID = Environment.MachineName;
            csrplog.Parameters =
                                    "StudentId=" + sess.StudentId +
                                    "&SchoolId=" + sess.SchoolId +
                                    "&StartDate=" + dtst +
                                    "&EndDate=" + dted;
        //CreateDataTable();
            csrplog.RowCount = getAllclassicViewData(StartDate, enddate, sess.StudentId, sess.SchoolId);
        ClassicLoadBehaviors();
        clsview.Visible = true;
        Gvclsbehadate.Visible = true;
            csrplog.Status = "Success";
    }
        catch (Exception ex)
        {
            csrplog.Status = "Failed";
            csrplog.ErrorMessage = ex.Message;
            throw;
        }
        finally
        {
            sw.Stop();
            csrplog.EndTime = DateTime.Now;
            csrplog.DurationMs = sw.ElapsedMilliseconds;
            ReportLogger.Save(csrplog);
        }
    }

    public int getAllclassicViewData(String Sdate,String Edate,int studid, int schoolid)
    {
        SqlCommand cmd = null;
        SqlConnection con = ObjData.Open();
        try
        {
            SqlDataAdapter da = new SqlDataAdapter();
            cmd = new SqlCommand("PSR_Data_Clinical", con);
            cmd.CommandType = CommandType.StoredProcedure;
            cmd.CommandTimeout = 600;
            cmd.Parameters.AddWithValue("@StartDate", Sdate);
            cmd.Parameters.AddWithValue("@EndDate", Edate);
            cmd.Parameters.AddWithValue("@StudentId", studid);
            cmd.Parameters.AddWithValue("@SchoolId", schoolid);
            da = new SqlDataAdapter(cmd);
            da.Fill(allclsviewdata);
            countforrowsize();
            return allclsviewdata.Rows.Count;
        }
        catch (Exception ex)
        {
            Console.WriteLine("Error: " + ex);
           
            ClsErrorLog errlog = new ClsErrorLog();
            errlog.WriteToLog("Page Name: " + clsGeneral.getPageName() + "\n StudentId ID = " + studid + "\n" + ex.ToString());
            return -1;
        }
        finally
        {
            ObjData.Close(con);
        }
    }

    private void countforrowsize()
    {
        DataTable groupedTable = new DataTable();
        groupedTable.Columns.Add("date", typeof(String));
        groupedTable.Columns.Add("id", typeof(int));
        groupedTable.Columns.Add("count", typeof(int));
        var groupedData = allclsviewdata.AsEnumerable()
           .GroupBy(row => new
           {
               Date = row.Field<String>("EvntDate"),
               Id = row.Field<int>("MeasurementId")
                   
           })
           .Select(g => new
           {
               Date = g.Key.Date,
               Id = g.Key.Id,
               Count = g.Count()
           });
        foreach (var group in groupedData)
        {
            groupedTable.Rows.Add(group.Date, group.Id, group.Count);
        }


        dateandcount.Columns.Add("Date", typeof(DateTime));
        dateandcount.Columns.Add("Count", typeof(int));

        var maxCounts = new Dictionary<String, int>();

        foreach (DataRow row in groupedTable.Rows)
        {
            string date = row.Field<string>("date");
            int count = row.Field<int>("count");

            if (maxCounts.ContainsKey(date))
            {
                maxCounts[date] = Math.Max(maxCounts[date], count);
            }
            else
            {
                maxCounts[date] = count;
            }
        }

        foreach (var kvp in maxCounts)
        {
            dateandcount.Rows.Add(kvp.Key, kvp.Value);
        }


    }

    public void ClassicLoadBehaviors()
    {
        DataSet ds = LoadDataHighchart();
        int tableCount = ds.Tables.Count;
        int rowCount = ds.Tables[0].Rows.Count;
        if (ds != null && rowCount>0)
        {

            clslist.DataSource = ds;
            clslist.DataBind();
        }
        else
        {
            td1.Visible = true;
            td1.InnerHtml = clsGeneral.failedMsg("No Behaviour Found.");
        }
    }

    public DataTable ClassicLoadBehaviorsexport()
    {
        sess = (clsSession)Session["UserSession"];
        oData = new clsData();

        DateTime dtst = new DateTime();
        DateTime dted = new DateTime();
        dtst = DateTime.ParseExact(txtRepStart.Text.Trim(), "MM/dd/yyyy", CultureInfo.InvariantCulture);
        dted = DateTime.ParseExact(txtrepEdate.Text.Trim(), "MM/dd/yyyy", CultureInfo.InvariantCulture);
        string StartDate = dtst.ToString("yyyy-MM-dd");
        string enddate = dted.ToString("yyyy-MM-dd");

        String sqlStr = "SELECT MeasurementId,Behaviour,IsFrequency,IsDuration,IsYesOrNo FROM (" +
    "SELECT   B.StudentId,  B.MeasurementId,BD.Behaviour,BD.Frequency AS IsFrequency, BD.Duration AS IsDuration,BD.YesOrNo AS IsYesOrNo FROM " +
      "  BehaviourDetails BD INNER JOIN Behaviour B ON " +
       " B.MeasurementId = BD.MeasurementId  WHERE  B.StudentId = " + sess.StudentId + "  AND BD.ActiveInd IN ('A', 'N')  AND BD.SchoolId = " + sess.SchoolId + ") AS StdCalcs " +
    "WHERE  StdCalcs.StudentId = " + sess.StudentId + " GROUP BY  MeasurementId,  Behaviour, IsFrequency, IsDuration, IsYesOrNo ORDER BY  Behaviour";
        DataTable itemtable = oData.ReturnDataTable(sqlStr, false);
       

        return itemtable;

    }
 
   
    protected void btnSessView_Click(object sender, EventArgs e)
    {
        try
        {
            RV_ExcelReport.Visible = false;
            rbtnClassType.Visible = true;
            if (Validation() == true)
            {
                tdMsg.Visible = false;
                td1.Visible = false;
                btnExport.Visible = true;
                LoadBehaviors();
                dlBehavior.Visible = true;
            }
            else
            {
                dlBehavior.Visible = false;
                tdMsg.Visible = true;
            }
        }
        catch (Exception Ex)
        {
            throw Ex;
        }
    }

    protected void btnClassicView_Click(object sender, EventArgs e)
    {
        try
        {
            dlBehavior.Visible = false;
            rbtnClassType.Visible = false;
            if (Validation() == true)
            {
                tdMsg.Visible = false;
                td1.Visible = false;
                btnExport.Visible = true;
                if (checkhc_ssrs == false)
                {
 				btnExport.Visible = false;
                RV_ExcelReport.Visible = true;
                GenerateReport();
            }
            else
            {
                RV_ExcelReport.Visible = false;
                    GenerateReportHighchart();
                }
            }
            else
            {
                RV_ExcelReport.Visible = false;
                tdMsg.Visible = true;
            }
        }
        catch (Exception Ex)
        {
            throw Ex;
        }
    }

    public override void VerifyRenderingInServerForm(Control control)
    {
        return;
    }


    protected void ExportExcel()
    {
            sess = (clsSession)Session["UserSession"];

        IWorkbook workbook = new XSSFWorkbook();

        ISheet sheet = workbook.CreateSheet("Clinical Report");

        // ==========================================
        // Header Style
        // ==========================================

        ICellStyle headerStyle = workbook.CreateCellStyle();

        headerStyle.Alignment =
            HorizontalAlignment.Center;

        headerStyle.VerticalAlignment =
            VerticalAlignment.Center;

        IFont headerFont = workbook.CreateFont();

        headerFont.IsBold = true;

        headerStyle.SetFont(headerFont);

        // ==========================================
        // Title Style
        // ==========================================

        ICellStyle titleStyle = workbook.CreateCellStyle();

        titleStyle.Alignment =
            HorizontalAlignment.Center;

        titleStyle.VerticalAlignment =
            VerticalAlignment.Center;

        titleStyle.FillForegroundColor =
            IndexedColors.DarkBlue.Index;

        titleStyle.FillPattern =
            FillPattern.SolidForeground;

        IFont titleFont = workbook.CreateFont();

        titleFont.IsBold = true;
        titleFont.FontHeightInPoints = 14;
        titleFont.Color = IndexedColors.White.Index;

        titleStyle.SetFont(titleFont);

        // ==========================================
        // Date Range
        // ==========================================

        DateTime dtst = DateTime.ParseExact(
            txtRepStart.Text.Trim(),
            "MM/dd/yyyy",
            CultureInfo.InvariantCulture);

        DateTime dted = DateTime.ParseExact(
            txtrepEdate.Text.Trim(),
            "MM/dd/yyyy",
            CultureInfo.InvariantCulture);

        string StartDate =
            dtst.ToString("yyyy-MM-dd");

        string EndDate =
            dted.ToString("yyyy-MM-dd");

        // ==========================================
        // Column Mapping
        // ==========================================

        Dictionary<string, string> columnMap =
            new Dictionary<string, string>()
        {
        { "Behvdate", "Date" },
        { "Behvtime", "Time" },
        { "username", "User" },
        { "classtype", "Class Type" },
        { "duration", "Duration" },
        { "frequency", "Frequency" },
        { "yesorno", "Yes/No" },
        { "eventname", "Event Name" },
        { "eventtype", "Event Type" }
        };

        // ==========================================
        // Column Order
        // ==========================================

        List<string> columnOrder =
            new List<string>()
        {
        "Behvdate",
        "Behvtime",
        "username",
        "classtype",
        "duration",
        "frequency",
        "yesorno",
        "eventname",
        "eventtype"
        };

        // ==========================================
        // First Grid Start Column
        // ==========================================

        int startColumn = 0;

        // ==========================================
        // Loop DataList
        // ==========================================

        foreach (DataListItem item in dlBehavior.Items)
        {
            try
            {
                string behaviorId =
                    (item.FindControl("BehaviorId")
                    as Label).Text;

                int frq = 0;
                int dur = 0;
                int yesNo = 0;

                string behaviorName = "";

                // ==========================================
                // Get Behavior Settings
                // ==========================================

                string sqlStr =
                    "SELECT Behaviour, " +
                    "ISNULL(Frequency,0) AS IsFrequency, " +
                    "ISNULL(Duration,0) AS IsDuration, " +
                    "ISNULL(YesOrNo,0) AS IsYesOrNo " +
                    "FROM BehaviourDetails " +
                    "WHERE MeasurementId=" + behaviorId;

                DataTable DT =
                    oData.ReturnDataTable(
                        sqlStr,
                        false);

                if (DT != null && DT.Rows.Count > 0)
                {
                    frq =
                        Convert.ToInt32(
                            DT.Rows[0]["IsFrequency"]);

                    dur =
                        Convert.ToInt32(
                            DT.Rows[0]["IsDuration"]);

                    yesNo =
                        Convert.ToInt32(
                            DT.Rows[0]["IsYesOrNo"]);

                    behaviorName =
                        DT.Rows[0]["Behaviour"]
                        .ToString();
                }

                // ==========================================
                // Get Grid Data
                // ==========================================

                DataTable dt = new DataTable();

                ObjData = new clsData();

                SqlConnection con = ObjData.Open();

                try
                {
                    SqlCommand cmd =
                        new SqlCommand(
                            "PSR_GridData_Clinical",
                            con);

                    cmd.CommandType =
                        CommandType.StoredProcedure;

                    cmd.CommandTimeout = 600;

                    cmd.Parameters.AddWithValue(
                        "@StartDate",
                        StartDate);

                    cmd.Parameters.AddWithValue(
                        "@EndDate",
                        EndDate);

                    cmd.Parameters.AddWithValue(
                        "@Studentid",
                        sess.StudentId);

                    cmd.Parameters.AddWithValue(
                        "@MeasurementId",
                        behaviorId);

                    cmd.Parameters.AddWithValue(
                        "@TypeofClass",
                        rbtnClassType.SelectedValue);

                    SqlDataAdapter da =
                        new SqlDataAdapter(cmd);

                    da.Fill(dt);
                }
                finally
                {
                    ObjData.Close(con);
                }

                // ==========================================
                // Get Visible Columns
                // ==========================================

                List<int> visibleColumns =
                    new List<int>();

                foreach (string dbColName
                    in columnOrder)
                {
                    if (!dt.Columns.Contains(dbColName))
                        continue;

                    bool visible = true;

                    if (dbColName.ToLower() ==
                        "frequency"
                        && frq == 0)
                        visible = false;

                    if (dbColName.ToLower() ==
                        "duration"
                        && dur == 0)
                        visible = false;

                    if (dbColName.ToLower() ==
                        "yesorno"
                        && yesNo == 0)
                        visible = false;

                    if (!visible)
                        continue;

                    visibleColumns.Add(
                        dt.Columns[dbColName]
                        .Ordinal);
                }

                int currentRow = 0;

                // ==========================================
                // Behavior Title
                // ==========================================

                IRow titleRow =
                    sheet.GetRow(currentRow)
                    ?? sheet.CreateRow(currentRow);

                ICell titleCell =
                    titleRow.CreateCell(startColumn);

                titleCell.SetCellValue(
                    behaviorName);

                titleCell.CellStyle =
                    titleStyle;

                int totalColumns =
                    visibleColumns.Count > 0
                    ? visibleColumns.Count - 1
                    : 0;

                sheet.AddMergedRegion(
                    new CellRangeAddress(
                        currentRow,
                        currentRow,
                        startColumn,
                        startColumn + totalColumns));

                for (int i = startColumn;
                     i <= startColumn + totalColumns;
                     i++)
                {
                    ICell cell =
                        titleRow.GetCell(i)
                        ?? titleRow.CreateCell(i);

                    cell.CellStyle =
                        titleStyle;
                }

                currentRow++;

                // ==========================================
                // Show Headers Only If Data Exists
                // ==========================================

                if (dt.Rows.Count > 0)
                {
                    // ======================================
                    // Header Row
                    // ======================================

                    IRow headerRow =
                        sheet.GetRow(currentRow)
                        ?? sheet.CreateRow(currentRow);

                    int excelColumn =
                        startColumn;

                    foreach (string dbColName
                        in columnOrder)
                    {
                        if (!dt.Columns.Contains(
                            dbColName))
                            continue;

                        bool visible = true;

                        if (dbColName.ToLower() ==
                            "frequency"
                            && frq == 0)
                            visible = false;

                        if (dbColName.ToLower() ==
                            "duration"
                            && dur == 0)
                            visible = false;

                        if (dbColName.ToLower() ==
                            "yesorno"
                            && yesNo == 0)
                            visible = false;

                        if (!visible)
                            continue;

                        ICell cell =
                            headerRow.CreateCell(
                                excelColumn);

                        cell.SetCellValue(
                            columnMap[dbColName]);

                        cell.CellStyle =
                            headerStyle;

                        excelColumn++;
                    }

                    currentRow++;

                    // ======================================
                    // Data Rows
                    // ======================================

                    foreach (DataRow dr in dt.Rows)
                    {
                        IRow row =
                            sheet.GetRow(currentRow)
                            ?? sheet.CreateRow(currentRow);

                        int colIndex =
                            startColumn;

                        foreach (int actualCol
                            in visibleColumns)
                        {
                            string columnName =
                                dt.Columns[actualCol]
                                .ColumnName
                                .ToLower();

                            string value = "";

                            if (dr[actualCol]
                                != DBNull.Value)
                            {
                                // Date Formatting

                                if (columnName ==
                                    "behvdate")
                                {
                                    DateTime dateValue;

                                    if (DateTime.TryParse(
                                        dr[actualCol]
                                        .ToString(),
                                        out dateValue))
                                    {
                                        value =
                                            dateValue
                                            .ToString(
                                                "MM/dd/yyyy");
                                    }
                                }

                                // Time Formatting

                                else if (columnName ==
                                    "behvtime")
                                {
                                    DateTime timeValue;

                                    if (DateTime.TryParse(
                                        dr[actualCol]
                                        .ToString(),
                                        out timeValue))
                                    {
                                        value =
                                            timeValue
                                            .ToString(
                                                "h:mmtt");
                                    }
                                    else
                                    {
                                        value =
                                            dr[actualCol]
                                            .ToString();
                                    }
                                }

                                else
                                {
                                    value =
                                        dr[actualCol]
                                        .ToString();
                                }
                            }

                            row.CreateCell(colIndex)
                               .SetCellValue(value);

                            colIndex++;
                        }

                        currentRow++;
                    }
                }

                // ==========================================
                // Auto Size Columns
                // ==========================================

                for (int i = startColumn;
                     i < startColumn +
                     Math.Max(visibleColumns.Count, 1);
                     i++)
                {
                    sheet.AutoSizeColumn(i);
                }

                // ==========================================
                // Move Next Grid To Right
                // ==========================================

                startColumn +=
                    Math.Max(visibleColumns.Count, 1)
                    + 3;
            }
            catch (Exception ex)
            {
                ClsErrorLog errlog =
                    new ClsErrorLog();

                errlog.WriteToLog(
                    "Excel Export Error\n" +
                    ex.ToString());
            }
        }

        // ==========================================
        // Export Excel
        // ==========================================

        using (MemoryStream ms =
            new MemoryStream())
        {
            workbook.Write(ms);

            string fileName =
                sess.StudentName +
                "_ClinicalProgressSummaryReport.xlsx";

            Response.Clear();
            Response.Buffer = true;

            Response.ContentType =
                "application/vnd.openxmlformats-officedocument.spreadsheetml.sheet";

            Response.AddHeader(
                "content-disposition",
                "attachment; filename=" +
                Server.UrlEncode(fileName));

            Response.BinaryWrite(
                ms.ToArray());

            Response.Flush();
            Response.End();
        }
    }

    protected void btnExport_Click(object sender, ImageClickEventArgs e)
    {
        if (checkhc_ssrs == false || dlBehavior.Visible == true)//Highcharts Session View & SSRS
        {
            //sess = (clsSession)Session["UserSession"];
            //Response.Clear();
            //string filename = sess.StudentName + "_ClinicalProgressSummaryReport.xls";
            //string enCodeFileName = Server.UrlEncode(filename);
            //Response.AddHeader("content-disposition", "attachment;filename=" + enCodeFileName);
            //Response.ContentType = "application/ms-excel";
            //Response.ContentEncoding = System.Text.Encoding.Unicode;
            //Response.BinaryWrite(System.Text.Encoding.Unicode.GetPreamble());
            //System.IO.StringWriter sw = new System.IO.StringWriter();
            //System.Web.UI.HtmlTextWriter hw = new HtmlTextWriter(sw);
            //dlBehavior.RenderControl(hw);
            //Response.Write(sw.ToString());
            //Response.End();
            DataSet ds = LoadData();
            int tableCount = ds.Tables.Count;
            int rowCount = ds.Tables[0].Rows.Count;
            if (rowCount <= 0)
            {
                ScriptManager.RegisterClientScriptBlock(this, typeof(Page), Guid.NewGuid().ToString(), "alert('No Data Available');", true);

            }
            else
            {
                Session["BehaviorData"] = ds;
                ExportExcel();
            }
        }
        else // Highcharts Classic View
        {
            ObjData = new clsData();
            tdMsg.InnerHtml = "";
            sess = (clsSession)Session["UserSession"];
            ObjTempSess = (ClsTemplateSession)Session["BiweeklySession"];
            DateTime dtst = new DateTime();
            DateTime dted = new DateTime();
            dtst = DateTime.ParseExact(txtRepStart.Text.Trim(), "MM/dd/yyyy", CultureInfo.InvariantCulture);
            dted = DateTime.ParseExact(txtrepEdate.Text.Trim(), "MM/dd/yyyy", CultureInfo.InvariantCulture);
            string StartDate = dtst.ToString("yyyy-MM-dd");
            string enddate = dted.ToString("yyyy-MM-dd");
            getAllclassicViewData(StartDate, enddate, sess.StudentId, sess.SchoolId);
            allless=ClassicLoadBehaviorsexport();
            if (allless.Rows.Count > 0)
            {
                ViewState["allless"] = allless;
                ViewState["alldata"] = allclsviewdata;
                tdMsgExport.InnerHtml = clsGeneral.sucessMsg("Export Successfully Created...");
                hdnExport.Value = "true";
                string script = "hideOverlay();";
                ScriptManager.RegisterStartupScript(this, this.GetType(), "show", script, true);
            }
            else
            {
                ScriptManager.RegisterClientScriptBlock(this, typeof(Page), Guid.NewGuid().ToString(), "alert('No Data Available');", true);


            }

        }
    }

    protected void btnRefresh_Click(object sender, ImageClickEventArgs e)
    {
        rbtnClassType.Visible = false;
        rbtnClassType.SelectedIndex = 2; 
        txtRepStart.Text = string.Empty;
        txtrepEdate.Text = string.Empty;
        RV_ExcelReport.Visible = false;
        td1.Visible = false;
        tdMsg.Visible = false;
        dlBehavior.Visible = false;
        btnSessView.Visible = true;
        btnClassicView.Visible = true;
        btnExport.Visible = false;
    }

    public void LoadBehaviors()
    {
        DataSet ds = LoadData();
        int tableCount = ds.Tables.Count;
        int rowCount = ds.Tables[0].Rows.Count;
        if (ds != null && rowCount>0)
        {
            dlBehavior.DataSource = ds;
            dlBehavior.DataBind();
        }
        else
        {
            td1.Visible = true;
            td1.InnerHtml = clsGeneral.failedMsg("No Behaviour Found.");
        }
    }


    protected DataSet LoadDataHighchart()
    {
        sess = (clsSession)Session["UserSession"];
        oData = new clsData();

        DateTime dtst = new DateTime();
        DateTime dted = new DateTime();
        dtst = DateTime.ParseExact(txtRepStart.Text.Trim(), "MM/dd/yyyy", CultureInfo.InvariantCulture);
        dted = DateTime.ParseExact(txtrepEdate.Text.Trim(), "MM/dd/yyyy", CultureInfo.InvariantCulture);
        string StartDate = dtst.ToString("yyyy-MM-dd");
        string enddate = dted.ToString("yyyy-MM-dd");

        String sqlStr = "SELECT MeasurementId,Behaviour,IsFrequency,IsDuration,IsYesOrNo FROM ("+
    "SELECT   B.StudentId,  B.MeasurementId,BD.Behaviour,BD.Frequency AS IsFrequency, BD.Duration AS IsDuration,BD.YesOrNo AS IsYesOrNo FROM "+
      "  BehaviourDetails BD INNER JOIN Behaviour B ON "+
       " B.MeasurementId = BD.MeasurementId  WHERE  B.StudentId = " + sess.StudentId + "  AND BD.ActiveInd IN ('A', 'N')  AND BD.SchoolId = " + sess.SchoolId + ") AS StdCalcs " +
	"WHERE  StdCalcs.StudentId = "+sess.StudentId+" GROUP BY  MeasurementId,  Behaviour, IsFrequency, IsDuration, IsYesOrNo ORDER BY  Behaviour";
        DataSet ds = oData.ReturnDataSet(sqlStr, false);
        return ds;
    }

    protected DataSet LoadData()
    {
        sess = (clsSession)Session["UserSession"];
        oData = new clsData();

        String sqlStr = "SELECT MeasurementId,Behaviour FROM BehaviourDetails WHERE SchoolId=" + sess.SchoolId + " AND StudentId=" + sess.StudentId + " AND ActiveInd IN('A','N') "+
        "ORDER BY Behaviour,MeasurementId";
        DataSet ds = oData.ReturnDataSet(sqlStr, false);
        return ds;
    }

 
    protected void clslist_ItemDataBound(object sender, DataListItemEventArgs e)
    {

        Gvclsbehadate.DataSource = GetDataForDate(); // Method to get data for the first GridView
        Gvclsbehadate.DataBind();

        if (e.Item.ItemType == ListItemType.Item || e.Item.ItemType == ListItemType.AlternatingItem)
        {
            ObjData = new clsData();
            sess = (clsSession)Session["UserSession"];
            DataSet ds = new DataSet();
            oData = new clsData();
            DateTime dtst = new DateTime();
            DateTime dted = new DateTime();
            dtst = DateTime.ParseExact(txtRepStart.Text.Trim(), "MM/dd/yyyy", CultureInfo.InvariantCulture);
            dted = DateTime.ParseExact(txtrepEdate.Text.Trim(), "MM/dd/yyyy", CultureInfo.InvariantCulture);
            string StartDate = dtst.ToString("yyyy-MM-dd");
            string enddate = dted.ToString("yyyy-MM-dd");
            //enddate = enddate + " 23:59:59.998";


            GridView Gvclsbeha = (e.Item.FindControl("Gvclsbeha") as GridView);
            string BehaviorId = (e.Item.FindControl("bhid") as Label).Text;
            int frq = 0, dur = 0, yesNo = 0;
            string sqlStr = "SELECT ISNULL(Frequency,0) AS IsFrequency, ISNULL(Duration,0) AS IsDuration, ISNULL(YesOrNo,0) AS IsYesOrNo FROM BehaviourDetails WHERE MeasurementId=" + BehaviorId;
            DataTable DT = oData.ReturnDataTable(sqlStr, false);
            if (DT != null && DT.Rows.Count == 1)
            {
                frq = Convert.ToInt32(DT.Rows[0]["IsFrequency"]);
                dur = Convert.ToInt32(DT.Rows[0]["IsDuration"]);
                yesNo = Convert.ToInt32(DT.Rows[0]["IsYesOrNo"]);
            }
            if (frq == 0)
            {
                ((DataControlField)Gvclsbeha.Columns.Cast<DataControlField>()
                    .Where(fld => (fld.HeaderText == "Frequency"))
                    .SingleOrDefault()).Visible = false;
            }
            if (dur == 0)
            {
                ((DataControlField)Gvclsbeha.Columns.Cast<DataControlField>()
                    .Where(fld => (fld.HeaderText == "Duration"))
                    .SingleOrDefault()).Visible = false;
            }
            if (yesNo == 0)
            {
                ((DataControlField)Gvclsbeha.Columns.Cast<DataControlField>()
                    .Where(fld => (fld.HeaderText == "Yes/No"))
                    .SingleOrDefault()).Visible = false;
            }

                ((DataControlField)Gvclsbeha.Columns.Cast<DataControlField>()
                    .Where(fld => (fld.HeaderText == "Date"))
                    .SingleOrDefault()).Visible = false;
            

            DataTable dt = getClsDataByMeasurementId(BehaviorId,StartDate,enddate);

            Gvclsbeha.DataSource = dt;
            Gvclsbeha.DataBind();

            foreach (GridViewRow row in Gvclsbeha.Rows)
            {
                Label datelabel = (Label)row.FindControl("dateid");
                foreach (DataRow rows in dateandcount.Rows)
                 {
                     DateTime dateTime = DateTime.Parse((rows["date"]).ToString());
                     string dateOnly = dateTime.ToString("MM/dd/yyyy");
                     if (datelabel.Text == dateOnly)
                     {
                         if (Convert.ToInt32(rows["count"]) > 1)
                         {
                             int count = 30 + (Convert.ToInt32(rows["count"]) * 15);
                             row.Style["height"] = count + "px";

                         }
                         else
                         {
                             
                                 row.Style["height"] = "40px";
                             
                         }
                     }
                
                 }
            }
            foreach (GridViewRow row in Gvclsbehadate.Rows)
            {
                Label datelabel = (Label)row.FindControl("dateid2");
                foreach (DataRow rows in dateandcount.Rows)
                {
                    DateTime dateTime = DateTime.Parse((rows["date"]).ToString());
                    string dateOnly = dateTime.ToString("MM/dd/yyyy");
                    if (datelabel.Text == dateOnly)
                    {
                        if (Convert.ToInt32(rows["count"]) > 1)
                        {
                            int count = 30 + (Convert.ToInt32(rows["count"]) * 15);
                            row.Style["height"] = count + "px";

                        }
                        else
                        {
                            row.Style["height"] = "40px";
                        }
                    }

                }
            }
            
        }
    
    }
    private DataTable GetDataForDate()
    {
        DateTime dtst = new DateTime();
        DateTime dted = new DateTime();
        dtst = DateTime.ParseExact(txtRepStart.Text.Trim(), "MM/dd/yyyy", CultureInfo.InvariantCulture);
        dted = DateTime.ParseExact(txtrepEdate.Text.Trim(), "MM/dd/yyyy", CultureInfo.InvariantCulture);
        string StartDate = dtst.ToString("yyyy-MM-dd");
        string enddate = dted.ToString("yyyy-MM-dd"); 

        DataTable table = new DataTable();
        table.Columns.Add("Date", typeof(DateTime));

        DateTime startDate = DateTime.Parse(StartDate);
        DateTime endDate = DateTime.Parse(enddate);

        for (DateTime date = startDate; date <= endDate; date = date.AddDays(1))
        {
            DataRow row = table.NewRow();
            row["Date"] = date;
            table.Rows.Add(row);
        }

        

        return table;
    }
    protected DataTable getClsDataByMeasurementId(string BehaviorId, String StartDate,string enddate)
    {
        DataTable dt = new DataTable();

        dt.Columns.Add("EvntDate", typeof(DateTime));
        dt.Columns.Add("Time", typeof(string));
        dt.Columns.Add("Name", typeof(string));
        dt.Columns.Add("Frequency", typeof(string));
        dt.Columns.Add("Duration", typeof(string));
        dt.Columns.Add("YesOrNo", typeof(string));
        dt.Columns.Add("EventName", typeof(string));
        dt.Columns.Add("StdtSessEventType", typeof(string));

        DateTime startDate = DateTime.Parse(StartDate);
        DateTime endDate = DateTime.Parse(enddate);

        for (DateTime date = startDate; date <= endDate; date = date.AddDays(1))
        {
            string totDate = date.ToString("MM/dd/yyyy");
            string time = "";
            string user = "";
            string fre="";
            string yorn="";
            string dur="";
            string evname="";
            string type="";
            DataRow row = dt.NewRow();
            row["EvntDate"] = date;
            if (allclsviewdata != null && allclsviewdata.Rows.Count > 0)
            {
                for (int r = 0; r < allclsviewdata.Rows.Count;r++ )
                {
                    if (allclsviewdata.Rows[r]["EvntDate"].ToString() == totDate && Convert.ToInt32(allclsviewdata.Rows[r]["MeasurementId"]) == Convert.ToInt32(BehaviorId))
                    {
                        
                            time = time + "<br/>" + allclsviewdata.Rows[r]["Time"].ToString();
                        
                            user = user + "<br/>" + allclsviewdata.Rows[r]["Name"].ToString();
                       
                            fre = fre + "<br/>" + allclsviewdata.Rows[r]["Frequency"].ToString();
                        
                            dur = dur + "<br/>" + allclsviewdata.Rows[r]["Duration"].ToString();
                        
                            yorn = yorn + "<br/>" + allclsviewdata.Rows[r]["YesOrNo"].ToString();
                        
                            evname = evname + "<br/>" + allclsviewdata.Rows[r]["EventName"].ToString();
                        
                            type = type + "<br/>" + allclsviewdata.Rows[r]["StdtSessEventType"].ToString();
                        

                    }
                }
                row["Time"] = time;
                row["Name"] = user;
                row["Frequency"] = fre;
                row["Duration"] = dur;
                row["YesOrNo"] = yorn;
                row["EventName"] = evname;
                row["StdtSessEventType"] = type;
            }
          
            dt.Rows.Add(row);
        }

        return dt;
    }

    protected void dlBehavior_ItemDataBound(object sender, DataListItemEventArgs e)
    {
        if (e.Item.ItemType == ListItemType.Item || e.Item.ItemType == ListItemType.AlternatingItem)
        {
            ObjData = new clsData();
            sess = (clsSession)Session["UserSession"];
            DataSet ds = new DataSet();
            oData = new clsData();
            DateTime dtst = new DateTime();
            DateTime dted = new DateTime();
            dtst = DateTime.ParseExact(txtRepStart.Text.Trim(), "MM/dd/yyyy", CultureInfo.InvariantCulture);
            dted = DateTime.ParseExact(txtrepEdate.Text.Trim(), "MM/dd/yyyy", CultureInfo.InvariantCulture);
            string StartDate = dtst.ToString("yyyy-MM-dd");
            string enddate = dted.ToString("yyyy-MM-dd");
            //enddate = enddate + " 23:59:59.998";

            GridView gVBehvior = (e.Item.FindControl("gVBehvior") as GridView);
            string BehaviorId = (e.Item.FindControl("BehaviorId") as Label).Text;
            int frq = 0, dur = 0, yesNo = 0;
            string sqlStr = "SELECT ISNULL(Frequency,0) AS IsFrequency, ISNULL(Duration,0) AS IsDuration, ISNULL(YesOrNo,0) AS IsYesOrNo FROM BehaviourDetails WHERE MeasurementId=" + BehaviorId;
            DataTable DT = oData.ReturnDataTable(sqlStr, false);
            if (DT != null && DT.Rows.Count == 1)
            {
                frq = Convert.ToInt32(DT.Rows[0]["IsFrequency"]);
                dur = Convert.ToInt32(DT.Rows[0]["IsDuration"]);
                yesNo = Convert.ToInt32(DT.Rows[0]["IsYesOrNo"]);
            }
            if (frq == 0)
            {
                ((DataControlField)gVBehvior.Columns.Cast<DataControlField>()
                    .Where(fld => (fld.HeaderText == "Frequency"))
                    .SingleOrDefault()).Visible = false;
            }
            if (dur == 0)
            {
                ((DataControlField)gVBehvior.Columns.Cast<DataControlField>()
                    .Where(fld => (fld.HeaderText == "Duration"))
                    .SingleOrDefault()).Visible = false;
            }
            if (yesNo == 0)
            {
                ((DataControlField)gVBehvior.Columns.Cast<DataControlField>()
                    .Where(fld => (fld.HeaderText == "Yes/No"))
                    .SingleOrDefault()).Visible = false;
            }
            
            SqlCommand cmd = null;
            DataTable Dt = new DataTable();
            SqlConnection con = ObjData.Open();
            try
            {
                SqlDataAdapter da = new SqlDataAdapter();
                cmd = new SqlCommand("PSR_GridData_Clinical", con);
                cmd.CommandType = CommandType.StoredProcedure;
                cmd.CommandTimeout = 600;
                cmd.Parameters.AddWithValue("@StartDate", StartDate);
                cmd.Parameters.AddWithValue("@EndDate", enddate);
                cmd.Parameters.AddWithValue("@Studentid", sess.StudentId);
                cmd.Parameters.AddWithValue("@MeasurementId", BehaviorId);
                cmd.Parameters.AddWithValue("@TypeofClass", rbtnClassType.SelectedValue);
                da = new SqlDataAdapter(cmd);
                da.Fill(Dt);
            }
            catch (Exception ex)
            {
                Console.WriteLine("Error: " + ex);
                tdMsg.InnerHtml = clsGeneral.warningMsg("Some of the behaviours may not be displayed due to larger amount of data. Please select a shorter date range.");
                tdMsg.Visible = true;
                ClsErrorLog errlog = new ClsErrorLog();
                errlog.WriteToLog("Page Name: " + clsGeneral.getPageName() + "\nBehaviour ID = " + BehaviorId + "\n" + ex.ToString());
            }
            finally
            {
                ObjData.Close(con);
            }
            gVBehvior.DataSource = Dt;
            gVBehvior.DataBind();
        }
    }
    public void SummaryBound(object sender, EventArgs e)
    {
       

        GridViewRow row = new GridViewRow(0, 0, DataControlRowType.Header, DataControlRowState.Normal);

        TableHeaderCell tec = new TableHeaderCell();
        tec.ColumnSpan = 1;
        tec.Text = "";
        tec.BackColor = ColorTranslator.FromHtml("#0080FF");
        row.Controls.Add(tec);
        GridViewRow subRow = new GridViewRow(1, 0, DataControlRowType.Header, DataControlRowState.Normal);

        TableHeaderCell subTec0 = new TableHeaderCell();
        subTec0.ColumnSpan = 1; 
        subTec0.Text = "";
        subTec0.BackColor = ColorTranslator.FromHtml("#0080FF"); 
        subRow.Controls.Add(subTec0);
        foreach (DataRow rows in allless.Rows)
        {
            string lessid = rows["MeasurementId"].ToString();

            int len = 0;
            int frq = Convert.ToInt32(rows.Field<bool>("IsFrequency"));
            int dur = Convert.ToInt32(rows.Field<bool>("IsDuration"));
            int yesno = Convert.ToInt32(rows.Field<bool>("IsYesOrNo"));

            if (frq == 1) len++;
            if (dur == 1) len++;
            if (yesno == 1) len++;

            tec = new TableHeaderCell();
            tec.ColumnSpan = len + 4; // Account for extra columns
            tec.Text = rows["Behaviour"].ToString();
            tec.BackColor = ColorTranslator.FromHtml("#0080FF");
            row.Controls.Add(tec);

            TableHeaderCell subTec = new TableHeaderCell();
            subTec.ColumnSpan = len + 2; 
            subTec.Text = "";
            subTec.BackColor = ColorTranslator.FromHtml("#FFDEAD"); 
            subRow.Controls.Add(subTec);

            TableHeaderCell subTec2 = new TableHeaderCell();
            subTec2.ColumnSpan = 2;
            subTec2.Text = "Condition Lines/ Arrow Notes";
            subTec2.BackColor = ColorTranslator.FromHtml("#dbe4c0");
            subRow.Controls.Add(subTec2);
        }

        exportgrid.HeaderRow.Parent.Controls.AddAt(0, row);  
        exportgrid.HeaderRow.Parent.Controls.AddAt(1, subRow); 


    }
    protected void btnDownload_Click(object sender, EventArgs e)
    {
        this.BindGrid();
        sess = (clsSession)Session["UserSession"];
        string sname = sess.StudentName.ToString().Replace(",", "");
        string Filename = sname + DateTime.Now + ".xls";
        Response.ClearContent();
        Response.Clear();
        Response.Buffer = true;
        Response.ClearHeaders();
        Response.Charset = "";
        Response.ContentType = "application/vnd.ms-excel";
        Response.AddHeader("Content-Disposition", "attachment;Filename=" + Filename);
        StringWriter str = new StringWriter();
        HtmlTextWriter htw = new HtmlTextWriter(str);
        Response.Cache.SetCacheability(HttpCacheability.NoCache);
        exportgrid.AllowPaging = false;
        exportgrid.GridLines = GridLines.Both;
        exportgrid.HeaderStyle.Font.Bold = true;
        //exportgrid.HeaderStyle.BackColor = System.Drawing.ColorTranslator.FromHtml("#2E2EFF");
            exportgrid.Columns[0].HeaderStyle.BackColor = System.Drawing.ColorTranslator.FromHtml("#0080FF");
        foreach (GridViewRow row in exportgrid.Rows)
        {
            row.Cells[0].BackColor = System.Drawing.ColorTranslator.FromHtml("#0080FF");  // First column in each row
        }

        exportgrid.RenderControl(htw);
        string fileContent = str.ToString();
        Response.Write(str.ToString());
        Response.Flush();
        //Response.Close();
        Response.End();


    }
    private void BindGrid()
    {
        int subcolumn = 0;
        allless = (DataTable)ViewState["allless"];
        alldata = (DataTable)ViewState["alldata"];
        DataTable allcolumn = new DataTable();
        allcolumn.Columns.Add("lessid", typeof(string));
        allcolumn.Columns.Add("colname", typeof(string));
        allcolumn.Columns.Add("subcol", typeof(int));
        foreach (DataRow rows in allless.Rows)
        {
            int frq = 0, dur = 0, yesno = 0; int isLp = 0; int intrvl = 0;
            
                frq = Convert.ToInt32(rows.Field<bool>("IsFrequency"));
                dur = Convert.ToInt32(rows.Field<bool>("IsDuration"));
                yesno = Convert.ToInt32(rows.Field<bool>("IsYesOrNo"));
            string lessid = rows["MeasurementId"].ToString();
            subcolumn = subcolumn + 1;
            allcolumn.Rows.Add(lessid, "Time", subcolumn);
            subcolumn = subcolumn + 1;
            allcolumn.Rows.Add(lessid, "User", subcolumn);
              if (dur == 1)
                {
                    subcolumn = subcolumn + 1;
                    allcolumn.Rows.Add(lessid, "Duration(In minutes)", subcolumn);

                }

                if (frq == 1)
                {
                    subcolumn = subcolumn + 1;
                    allcolumn.Rows.Add(lessid, "Frequency", subcolumn);
                }
                if (yesno == 1)
                {
                    subcolumn = subcolumn + 1;
                    allcolumn.Rows.Add(lessid, "Yes/No", subcolumn);
                }
                subcolumn = subcolumn + 1;
                allcolumn.Rows.Add(lessid, "Name", subcolumn);
                subcolumn = subcolumn + 1;
                allcolumn.Rows.Add(lessid, "Type", subcolumn);
            
        }
        DataTable dt = new DataTable();
        dt.Columns.Add("Date", typeof(string));
        BoundField boundField1 = new BoundField();
        boundField1.DataField = "Date";
        boundField1.HeaderText = "Date";
        exportgrid.Columns.Add(boundField1);
        foreach (DataRow rows in allcolumn.Rows)
        {
            
            TemplateField templateField = new TemplateField();
            templateField.HeaderText = rows["colname"].ToString();
            templateField.HeaderStyle.ForeColor = System.Drawing.Color.Black;
            templateField.HeaderStyle.CssClass = "nowrapText";
            //templateField.HeaderStyle.BorderColor = System.Drawing.Color.Black;
            templateField.HeaderStyle.VerticalAlign = VerticalAlign.Top;
            templateField.HeaderStyle.HorizontalAlign = HorizontalAlign.Center;
            templateField.ItemStyle.HorizontalAlign = HorizontalAlign.Center;
            templateField.ItemTemplate = new AddGridViewTemplate(ListItemType.Item, "Subcol" + rows["subcol"].ToString());
            if (templateField.HeaderText == "Time" || templateField.HeaderText == "User" || templateField.HeaderText == "Frequency" || templateField.HeaderText == "Duration(In minutes)" || templateField.HeaderText == "Yes/No")
            {
                templateField.HeaderStyle.BackColor = System.Drawing.ColorTranslator.FromHtml("#FFDEAD");
            }
            else {
                if (templateField.HeaderText == "Name" || templateField.HeaderText == "Type")
                {
                    templateField.HeaderStyle.BackColor = System.Drawing.ColorTranslator.FromHtml("#dbe4c0");
                    templateField.ItemStyle.BackColor = System.Drawing.ColorTranslator.FromHtml("#dbe4c0"); 
                }
                else {
                    templateField.HeaderStyle.BackColor = System.Drawing.ColorTranslator.FromHtml("#4498c2");
                }
            }
            
            exportgrid.Columns.Add(templateField);
            dt.Columns.Add("Subcol" + rows["subcol"].ToString(), typeof(string));
        }
       
      
         
        dt = getAllData(allcolumn, dt);

        exportgrid.DataSource = dt;
        exportgrid.DataBind();
    }
    private DataTable getAllData(DataTable dt, DataTable findt)
    {
        DateTime dtst = new DateTime();
        DateTime dted = new DateTime();
        dtst = DateTime.ParseExact(txtRepStart.Text.Trim(), "MM/dd/yyyy", CultureInfo.InvariantCulture);
        dted = DateTime.ParseExact(txtrepEdate.Text.Trim(), "MM/dd/yyyy", CultureInfo.InvariantCulture);
        string StartDate = dtst.ToString("yyyy-MM-dd");
        string enddate = dted.ToString("yyyy-MM-dd");
        DateTime startDate = DateTime.Parse(StartDate);
        DateTime endDate = DateTime.Parse(enddate);
        for (DateTime date = startDate; date <= endDate; date = date.AddDays(1))
        {
            DataRow newRow = findt.NewRow();
            string currdate = date.ToString("MM/dd/yyyy");
            newRow["Date"] = currdate;
            string lessid = "";
            string colname = "";
            foreach (DataRow rows in dt.Rows)
            {

               string subcol = "Subcol" + rows["subcol"].ToString();
               lessid = rows["lessid"].ToString();
               colname = rows["colname"].ToString();
                string value = "";
                foreach (DataRow rows1 in alldata.Rows)
                {
                    if (rows1["MeasurementId"].ToString() == lessid && rows1["EvntDate"].ToString() == currdate)
                    {
                        if (colname == "Time")
                        {
                            value = value + "<br/>" + rows1["Time"].ToString();
                        }
                        if (colname == "User")
                        {
                            value = value + "<br/>" + rows1["Name"].ToString();
                        }
                        if (colname == "Frequency")
                        {
                            value = value + "<br/>" + rows1["Frequency"].ToString();
                        }
                        if (colname == "Duration(In minutes)")
                        {
                            value = value + "<br/>" + rows1["Duration"].ToString();
                        }
                        if (colname == "Yes/No")
                        {
                            value = value + "<br/>" + rows1["YesOrNo"].ToString();
                        }
                        if (colname == "Name")
                        {
                            value = value + "<br/>" + rows1["EventName"].ToString();
                        }
                        if (colname == "Type")
                        {
                            value = value + "<br/>" + rows1["StdtSessEventType"].ToString();
                        }
                    }
                }
                newRow[subcol] = value;

            }
            findt.Rows.Add(newRow);

        }

        return findt;
    }
}