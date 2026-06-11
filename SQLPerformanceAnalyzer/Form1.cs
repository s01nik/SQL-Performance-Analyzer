using System;
using System.Drawing;
using System.IO;
using System.Windows.Forms;
using SQLPerformanceAnalyzer.Core;
using SQLPerformanceAnalyzer.Data;
using System.Runtime.InteropServices;
using System.Linq;
using System.Text.RegularExpressions;
using iTextSharp.text;
using iTextSharp.text.pdf;
using System.Windows.Forms.DataVisualization.Charting;
using System.Data;

namespace SQLPerformanceAnalyzer
{
    public partial class Form1 : Form
    {
        private SqlAnalyzer _analyzer = new SqlAnalyzer();
        private bool _isColorizing = false;
        private bool _isDarkMode = false;
        private int _lastHistoryId = 0;

        [DllImport("user32.dll")]
        public static extern int SendMessage(IntPtr hWnd, int wMsg, bool wParam, int lParam);
        private const int WM_SETREDRAW = 11;
        public Form1()
        {
            InitializeComponent();
            DatabaseManager.Initialize();

            sqlGauge1 = new Core.SqlGauge();
            sqlGauge1.Name = "sqlGauge1";
            sqlGauge1.Size = new Size(220, 140);
            sqlGauge1.ForeColor = Color.Black;
            if (tabPage1 != null)
            {
                tabPage1.Controls.Add(sqlGauge1);
            }
            tabControl1.Dock = DockStyle.Fill;
            tabControl1.DrawMode = TabDrawMode.OwnerDrawFixed;
            tabControl1.SizeMode = TabSizeMode.Fixed;
            tabControl1.ItemSize = new Size(140, 35);

            tabControl1.DrawItem += tabControl1_DrawItem;

            this.Padding = new Padding(0);

            this.MinimumSize = new Size(950, 700);
            this.WindowState = FormWindowState.Maximized;

            this.Resize += (s, e) => SetupLayout();
            this.Load += (s, e) => { SetupLayout(); ApplyTheme(); };
        }

        private void Form1_Load(object sender, EventArgs e)
        {
            SetupLayout();
        }

        private void btnAnalyze_Click(object sender, EventArgs e)
        {
            string query = txtInput.Text;
            if (string.IsNullOrWhiteSpace(query)) return;

            var result = _analyzer.Analyze(query);
            lstIssues.Items.Clear();
            lblScore.Visible = true; 

            if (sqlGauge1 != null)
            {
                sqlGauge1.Value = result.Score;
                sqlGauge1.Refresh();
            }
            if (sqlGauge1 != null)
            {
                sqlGauge1.Value = result.Score;
                sqlGauge1.Refresh();
            }

            if (!result.IsValidSyntax)
            {
                lblScore.Text = "Status: SQL Error";
                lblScore.ForeColor = Color.Red;
                foreach (var err in result.SyntaxErrors) lstIssues.Items.Add("⚠️ " + err);
            }
            else
            {
                lblScore.Text = $"Score: {result.Score}%";
                UpdateScoreColor(result.Score);

                lstIssues.Items.Add("📊 QUERY ANALYSIS REPORT");
                lstIssues.Items.Add($"   Complexity: {result.Stats.Complexity}");
                lstIssues.Items.Add($"   Tables: {result.Stats.TablesCount} | JOINs: {result.Stats.JoinsCount}");
                lstIssues.Items.Add(new string('=', 50));
                lstIssues.Items.Add("");

                foreach (var issue in result.FoundIssues)
                {
                    lstIssues.Items.Add($"❌ [{issue.Code}] {issue.Title}");
                    lstIssues.Items.Add($"   Tip: {issue.Recommendation}");
                    lstIssues.Items.Add("");
                }
                if (result.FoundIssues.Count == 0) lstIssues.Items.Add("✅ Query is perfectly optimized!");

                _lastHistoryId = DatabaseManager.Save(query, result.Score);
            }
        }

        private void SetupLayout()
        {
            int margin = 20;
            int rightPanelWidth = 320;

            if (tabPage1 != null && tabControl1 != null)
            {
                int w = tabPage1.Width;
                int h = tabPage1.Height;

                if (w < 200) return;

                int leftW = w - rightPanelWidth - (margin * 3);

                label3.Location = new Point(margin, margin);
                txtInput.Location = new Point(margin, label3.Bottom + 5);
                txtInput.Size = new Size(leftW, (int)(h * 0.45));

                label2.Location = new Point(margin, txtInput.Bottom + 15);
                lstIssues.Location = new Point(margin, label2.Bottom + 5);
                lstIssues.Size = new Size(leftW, h - lstIssues.Top - margin);

                int rx = w - rightPanelWidth - margin;

                btnAnalyze.Location = new Point(rx, txtInput.Top);
                btnAnalyze.Size = new Size(rightPanelWidth, 60);

                if (sqlGauge1 != null)
                {
                    sqlGauge1.Location = new Point(rx, btnAnalyze.Bottom + 20);
                    sqlGauge1.Size = new Size(rightPanelWidth, 180);
                }

                lblScore.Location = new Point(rx, (sqlGauge1?.Bottom ?? 400) + 10);
                lblScore.Size = new Size(rightPanelWidth, 30);
                btnExportPdf.Location = new Point(rx, h - margin - 140);
                btnExportPdf.Size = new Size(rightPanelWidth, 40);
                btnToggleTheme.Location = new Point(rx, h - margin - 40);
                btnToggleTheme.Size = new Size(rightPanelWidth, 40);
            }

            if (tabPage2 != null && gridHistory != null)
            {
                int w2 = tabPage2.Width;
                int h2 = tabPage2.Height;

                btnRefresh.Size = new Size(200, 40);
                btnRefresh.Location = new Point(margin, h2 - btnRefresh.Height - margin);
                btnQualityGraph.Size = new Size(220, 40);

                btnQualityGraph.Location =
                    new Point(btnRefresh.Right + 15,
                    h2 - btnQualityGraph.Height - margin);
                gridHistory.Location = new Point(margin, margin);
                gridHistory.Size = new Size(w2 - (margin * 2), btnRefresh.Top - (margin * 2));
                qualityChart.Location = new Point(margin, margin);

                qualityChart.Size = new Size(
                    w2 - (margin * 2),
                    btnRefresh.Top - (margin * 2)
                );
            }
            if (tabControl1.TabCount > 0)
            {
                int tabWidth = (tabControl1.Width / tabControl1.TabCount) - 2;
                tabControl1.ItemSize = new Size(tabWidth, 35);
            }
        }
        private void LoadQualityChart()
        {
            gridHistory.Visible = false;
            qualityChart.Visible = true;

            qualityChart.Series.Clear();
            qualityChart.ChartAreas.Clear();
            qualityChart.Legends.Clear();

            ChartArea area = new ChartArea();

            area.BackColor = _isDarkMode
                ? Color.FromArgb(20, 20, 20)
                : Color.White;

            area.AxisX.MajorGrid.LineColor =
                _isDarkMode ? Color.FromArgb(45, 45, 45) : Color.LightGray;

            area.AxisY.MajorGrid.LineColor =
                _isDarkMode ? Color.FromArgb(45, 45, 45) : Color.LightGray;

            area.AxisX.MinorGrid.Enabled = false;
            area.AxisY.MinorGrid.Enabled = false;

            area.AxisX.LabelStyle.ForeColor =
                _isDarkMode ? Color.Gainsboro : Color.Black;

            area.AxisY.LabelStyle.ForeColor =
                _isDarkMode ? Color.Gainsboro : Color.Black;

            area.AxisX.LineColor =
                _isDarkMode ? Color.DimGray : Color.Gray;

            area.AxisY.LineColor =
                _isDarkMode ? Color.DimGray : Color.Gray;

            area.AxisX.TitleForeColor =
                _isDarkMode ? Color.White : Color.Black;

            area.AxisY.TitleForeColor =
                _isDarkMode ? Color.White : Color.Black;

            area.AxisX.Title = "Query ID";
            area.AxisY.Title = "Score";

            qualityChart.ChartAreas.Add(area);

            Series series = new Series();

            series.ChartType = SeriesChartType.Spline;
            series.BorderWidth = 3;

            series.Color = _isDarkMode
                ? Color.DeepSkyBlue
                : Color.RoyalBlue;

            series.MarkerStyle = MarkerStyle.Circle;
            series.MarkerSize = 7;
            series.MarkerColor = _isDarkMode
                ? Color.White
                : Color.Black;

            series.MarkerBorderWidth = 2;
            series.MarkerBorderColor = series.Color;

            series.BackGradientStyle = GradientStyle.TopBottom;
            series.BackSecondaryColor = _isDarkMode
                ? Color.FromArgb(30, 0, 120, 255)
                : Color.FromArgb(80, 100, 149, 237);

            qualityChart.Series.Add(series);

            DataTable dt = DatabaseManager.GetHistory();

            foreach (DataRow row in dt.Rows)
            {
                int id = Convert.ToInt32(row["Id"]);
                double score = Convert.ToDouble(row["Score"]);

                series.Points.AddXY(id, score);
            }

            qualityChart.BackColor = _isDarkMode
                ? Color.FromArgb(20, 20, 20)
                : Color.White;

            qualityChart.BorderlineDashStyle = ChartDashStyle.Solid;
            qualityChart.BorderlineColor = _isDarkMode
                ? Color.FromArgb(50, 50, 50)
                : Color.LightGray;

            qualityChart.BorderlineWidth = 1;
            series.ToolTip = "Query ID: #VALX\nScore: #VALY%";

        }
        private void ExportToPdf()
        {
            SaveFileDialog sfd = new SaveFileDialog();

            sfd.Filter = "PDF files (*.pdf)|*.pdf";
            string timestamp = DateTime.Now.ToString("yyyy-MM-dd_HH-mm");

            sfd.FileName =
                $"SQL_Report_ID{_lastHistoryId}_{timestamp}.pdf";

            if (sfd.ShowDialog() != DialogResult.OK)
                return;

            try
            {
                Document doc = new Document(PageSize.A4, 40, 40, 40, 40);

                PdfWriter.GetInstance(doc, new FileStream(sfd.FileName, FileMode.Create));

                doc.Open();

                var titleFont = FontFactory.GetFont(FontFactory.HELVETICA_BOLD, 22);
                var headerFont = FontFactory.GetFont(FontFactory.HELVETICA_BOLD, 14);
                var normalFont = FontFactory.GetFont(FontFactory.HELVETICA, 12);
                var redFont = FontFactory.GetFont(FontFactory.HELVETICA_BOLD, 12, BaseColor.RED);

                Paragraph title = new Paragraph(
                    "SQL PERFORMANCE AUDIT REPORT",
                    titleFont
                );

                title.Alignment = Element.ALIGN_CENTER;

                doc.Add(title);

                doc.Add(new Paragraph("\n"));

                doc.Add(new Paragraph(
                    $"Generated: {DateTime.Now}",
                    normalFont
                ));

                doc.Add(new Paragraph(
                    lblScore.Text,
                    headerFont
                ));

                doc.Add(new Paragraph("\n"));

                doc.Add(new Paragraph(
                    "SQL Query:",
                    headerFont
                ));

                doc.Add(new Paragraph(
                    txtInput.Text,
                    normalFont
                ));

                doc.Add(new Paragraph("\n"));

                doc.Add(new Paragraph(
                    "Detected Issues:",
                    headerFont
                ));

                foreach (var item in lstIssues.Items)
                {
                    string text = item.ToString();

                    if (text.Contains("❌") || text.Contains("WARNING"))
                    {
                        doc.Add(new Paragraph(text, redFont));
                    }
                    else
                    {
                        doc.Add(new Paragraph(text, normalFont));
                    }
                }

                doc.Add(new Paragraph("\n"));

                Paragraph footer = new Paragraph(
                    "Generated by SQLPerformanceAnalyzer",
                    headerFont
                );

                footer.Alignment = Element.ALIGN_RIGHT;

                doc.Add(footer);

                doc.Close();

                MessageBox.Show(
                    "PDF report exported successfully.",
                    "Export Complete",
                    MessageBoxButtons.OK,
                    MessageBoxIcon.Information
                );
            }
            catch (Exception ex)
            {
                MessageBox.Show(
                    ex.Message,
                    "PDF Export Error",
                    MessageBoxButtons.OK,
                    MessageBoxIcon.Error
                );
            }
        }
        private void ApplyTheme()
        {
            bool isDark = _isDarkMode;

            Color bgDark = Color.FromArgb(30, 30, 30);
            Color bgField = Color.FromArgb(45, 45, 48);
            Color textMain = Color.FromArgb(220, 220, 220);
            Color accentBlue = Color.FromArgb(0, 122, 204);

            this.BackColor = isDark ? bgDark : SystemColors.Control;

            tabControl1.BackColor = isDark ? bgDark : SystemColors.Control;

            foreach (TabPage tp in tabControl1.TabPages)
            {
                tp.BackColor = isDark ? bgDark : Color.WhiteSmoke;

                foreach (Control c in tp.Controls)
                {
                    if (c is Label)
                    {
                        c.ForeColor = isDark ? textMain : Color.Black;
                        if (c.Name == "lblScore" && sqlGauge1 != null)
                        {
                            c.Visible = (sqlGauge1.Value > 0);
                        }
                    }

                    if (c is RichTextBox || c is ListBox)
                    {
                        c.BackColor = isDark ? Color.FromArgb(37, 37, 38) : Color.White;
                        c.ForeColor = isDark ? Color.FromArgb(156, 220, 254) : Color.Black;

                        if (c is ListBox lb)
                        {
                            lb.BorderStyle = isDark ? BorderStyle.FixedSingle : BorderStyle.Fixed3D;
                        }
                    }

                    if (c is Button b)
                    {
                        b.FlatStyle = FlatStyle.Flat;
                        b.FlatAppearance.BorderSize = 0;
                        b.BackColor = isDark ? accentBlue : Color.DodgerBlue;
                        b.ForeColor = Color.White;
                    }

                    if (c is DataGridView dgv)
                    {
                        dgv.BackgroundColor = isDark ? bgDark : Color.White;
                        dgv.GridColor = isDark ? Color.FromArgb(64, 64, 64) : Color.LightGray;
                        dgv.BorderStyle = BorderStyle.None; 

                        dgv.RowHeadersDefaultCellStyle.BackColor = isDark ? bgField : Color.LightGray;
                        dgv.RowHeadersDefaultCellStyle.ForeColor = isDark ? Color.White : Color.Black;
                        dgv.RowHeadersBorderStyle = DataGridViewHeaderBorderStyle.Single;

                        dgv.DefaultCellStyle.BackColor = isDark ? bgField : Color.White;
                        dgv.DefaultCellStyle.ForeColor = isDark ? textMain : Color.Black;
                        dgv.DefaultCellStyle.SelectionBackColor = accentBlue;
                        dgv.DefaultCellStyle.SelectionForeColor = Color.White;

                        dgv.EnableHeadersVisualStyles = false;
                        dgv.ColumnHeadersDefaultCellStyle.BackColor = isDark ? Color.FromArgb(50, 50, 50) : Color.LightGray;
                        dgv.ColumnHeadersDefaultCellStyle.ForeColor = isDark ? Color.White : Color.Black;

                        dgv.CellBorderStyle = DataGridViewCellBorderStyle.SingleHorizontal;
                        dgv.AdvancedCellBorderStyle.Top = DataGridViewAdvancedCellBorderStyle.None;
                        dgv.AdvancedCellBorderStyle.Bottom = DataGridViewAdvancedCellBorderStyle.None;

                        dgv.GridColor = isDark ? Color.FromArgb(55, 55, 55) : Color.LightGray;
                    }
                }
            }
            tabControl1.Invalidate();
            if (sqlGauge1 != null)
            {
                sqlGauge1.BackColor = isDark ? bgDark : Color.WhiteSmoke;
                sqlGauge1.ForeColor = isDark ? Color.White : Color.Black;
                sqlGauge1.Invalidate();
            }

            this.Invalidate(true);

            btnToggleTheme.Text = isDark ? "☀️ Light Theme" : "🌙 Dark Theme";

            if (lblScore.Visible)
            {
                string text = lblScore.Text;

                if (text.Contains("SQL Error"))
                {
                    UpdateScoreColor(0, true);
                }
                else
                {
                    double score = sqlGauge1?.Value ?? 0;
                    UpdateScoreColor(score);
                }
            }
        }
        private void UpdateScoreColor(double score, bool isError = false)
        {
            if (isError)
            {
                UpdateScoreColor(0, true);
                return;
            }

            if (score >= 70)
            {
                lblScore.ForeColor = _isDarkMode
                    ? Color.SpringGreen
                    : Color.DarkGreen;
            }
            else if (score >= 30)
            {
                lblScore.ForeColor = _isDarkMode
                    ? Color.Gold
                    : Color.DarkOrange;
            }
            else
            {
                lblScore.ForeColor = _isDarkMode
                    ? Color.OrangeRed
                    : Color.OrangeRed;
            }
        }

        private void btnToggleTheme_Click(object sender, EventArgs e)
        {
            _isDarkMode = !_isDarkMode;
            ApplyTheme();
            ColorizeSql();
        }

        private void txtInput_TextChanged(object sender, EventArgs e)
        {
            if (_isColorizing) return;
            colorTimer.Stop(); colorTimer.Start();
        }

        private void colorTimer_Tick(object sender, EventArgs e)
        {
            colorTimer.Stop(); _isColorizing = true; ColorizeSql(); _isColorizing = false;
        }

        private void ColorizeSql()
        {
            if (string.IsNullOrEmpty(txtInput.Text)) return;

            int start = txtInput.SelectionStart;
            int len = txtInput.SelectionLength;

            SendMessage(txtInput.Handle, WM_SETREDRAW, false, 0);

            txtInput.SelectAll();
            txtInput.SelectionColor = _isDarkMode ? Color.White : Color.Black;
            txtInput.SelectionFont = new System.Drawing.Font("Consolas", 11, FontStyle.Regular);

            string[] keywords = { "SELECT", "FROM", "WHERE", "JOIN", "AND", "OR", "GROUP", "ORDER", "BY", "LIMIT", "TOP", "COUNT", "IN", "NULL", "IS", "NOT", "AS", "HAVING", "VALUES", "INSERT", "UPDATE", "DELETE" };
            foreach (var word in keywords)
            {
                int ix = 0;
                while ((ix = txtInput.Text.ToUpper().IndexOf(word, ix)) != -1)
                {
                    if (IsWholeWord(txtInput.Text, ix, word.Length))
                    {
                        txtInput.Select(ix, word.Length);
                        txtInput.SelectionColor = Color.DodgerBlue;
                        txtInput.SelectionFont = new System.Drawing.Font("Consolas", 11, FontStyle.Bold);
                    }
                    ix += word.Length;
                }
            }

            var numberMatches = Regex.Matches(txtInput.Text, @"\b\d+(\.\d+)?\b");
            foreach (Match match in numberMatches)
            {
                txtInput.Select(match.Index, match.Length);
                txtInput.SelectionColor = _isDarkMode ? Color.Orange : Color.DarkOrange;
            }

            var stringMatches = Regex.Matches(txtInput.Text, @"'[^']*'");
            foreach (Match match in stringMatches)
            {
                txtInput.Select(match.Index, match.Length);
                txtInput.SelectionColor = Color.LightCoral;
            }

            txtInput.SelectionStart = start;
            txtInput.SelectionLength = len;
            txtInput.SelectionColor = _isDarkMode ? Color.White : Color.Black;

            SendMessage(txtInput.Handle, WM_SETREDRAW, true, 0);
            txtInput.Invalidate();
        }

        private bool IsWholeWord(string text, int index, int length)
        {
            if (index > 0 && char.IsLetterOrDigit(text[index - 1])) return false;
            if (index + length < text.Length && char.IsLetterOrDigit(text[index + length])) return false;
            return true;
        }

        private void btnRefresh_Click(object sender, EventArgs e)
        {
            qualityChart.Visible = false;
            gridHistory.Visible = true;
            gridHistory.DataSource = DatabaseManager.GetHistory();
            if (gridHistory.Columns["QueryText"] != null)
                gridHistory.Columns["QueryText"].AutoSizeMode = DataGridViewAutoSizeColumnMode.Fill;
        }

        private void btnExport_Click(object sender, EventArgs e) { MessageBox.Show("Експорт активовано."); }

        private void tabControl1_SelectedIndexChanged(object sender, EventArgs e) { SetupLayout(); }
        private void label1_Click(object sender, EventArgs e) { }
        private void label2_Click(object sender, EventArgs e) { }
        private void lstIssues_SelectedIndexChanged(object sender, EventArgs e) { }
        private void gridHistory_CellContentClick(object sender, DataGridViewCellEventArgs e) { }
        private void gridHistory_CellDoubleClick(object sender, DataGridViewCellEventArgs e)
        {
            if (e.RowIndex >= 0)
            {
                var val = gridHistory.Rows[e.RowIndex].Cells["QueryText"].Value;
                if (val != null) { txtInput.Text = val.ToString(); tabControl1.SelectedIndex = 0; btnAnalyze_Click(null, null); }
            }
        }
        private void tabControl1_DrawItem(object sender, DrawItemEventArgs e)
        {
            Graphics g = e.Graphics;
            TabPage tab = tabControl1.TabPages[e.Index];
            System.Drawing.Rectangle rect = tabControl1.GetTabRect(e.Index);

            bool selected = (e.State & DrawItemState.Selected) == DrawItemState.Selected;

            Color bg;
            Color text;

            if (_isDarkMode)
            {
                bg = selected
                    ? Color.FromArgb(45, 45, 48)
                    : Color.FromArgb(30, 30, 30);

                text = selected
                    ? Color.White
                    : Color.Silver;
            }
            else
            {
                bg = selected
                    ? Color.White
                    : Color.LightGray;

                text = Color.Black;
            }

            using (SolidBrush br = new SolidBrush(bg))
            {
                g.FillRectangle(br, rect);
            }

            TextRenderer.DrawText(
                g,
                tab.Text,
                new System.Drawing.Font("Segoe UI", 10, FontStyle.Regular),
                rect,
                text,
                TextFormatFlags.HorizontalCenter |
                TextFormatFlags.VerticalCenter
            );

            if (selected)
            {
                using (Pen pen = new Pen(Color.DodgerBlue, 3))
                {
                    g.DrawLine(
                        pen,
                        rect.Left + 5,
                        rect.Bottom - 2,
                        rect.Right - 5,
                        rect.Bottom - 2
                    );
                }
            }

        }

        private void sqlGauge_Click(object sender, EventArgs e) { }
        private void tabPage2_Click(object sender, EventArgs e) { }
        private void btnAnalyze_Click_1(object sender, EventArgs e) => btnAnalyze_Click(sender, e);
        private void btnRefresh_Click_1(object sender, EventArgs e) => btnRefresh_Click(sender, e);
        private void timer1_Tick(object sender, EventArgs e) => colorTimer_Tick(sender, e); 
        private void lblScore_Click(object sender, EventArgs e) { }
        private void tabPage1_Click(object sender, EventArgs e) { }

        private void label3_Click(object sender, EventArgs e)
        {

        }

        private void btnExportPdf_Click(object sender, EventArgs e)
        {
            ExportToPdf();
        }

        private void btnQualityGraph_Click(object sender, EventArgs e)
        {
            LoadQualityChart();
        }
    }
}