using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Imaging;
using System.IO;
using System.Windows.Forms;
using EdgeRedirector.Shared;
using EdgeRedirectorSetup;

namespace EdgeRedirector.UiQa
{
    internal static class Program
    {
        private static int _failures = 0;

        [STAThread]
        private static int Main(string[] args)
        {
            Application.EnableVisualStyles();
            Application.SetCompatibleTextRenderingDefault(false);

            string outDir = (args.Length > 0 && !string.IsNullOrWhiteSpace(args[0]))
                ? args[0]
                : Path.Combine(Path.GetTempPath(), "edgeredirector_ui_qa");
            Directory.CreateDirectory(outDir);

            string docsShotDir = (args.Length > 1 && !string.IsNullOrWhiteSpace(args[1]))
                ? args[1]
                : null;
            if (!string.IsNullOrEmpty(docsShotDir))
            {
                Directory.CreateDirectory(docsShotDir);
            }

            string[] langs = new string[] { "en", "ko" };
            string[] screens = new string[]
            {
                "smart_ready",
                "smart_conflict",
                "smart_lockout",
                "smart_nobrowser",
                "smart_options",
                "apply_uac_retry",
                "apply_manual",
                "finish",
                "maintenance",
                "uninstall"
            };

            using (WizardForm form = new WizardForm(false))
            {
                form.ShowInTaskbar = false;
                form.StartPosition = FormStartPosition.Manual;
                form.Location = new Point(-2000, -2000);
                form.Show();
                Application.DoEvents();

                Console.WriteLine("Actual DPI: " + form.DeviceDpi + " (scale=" + (form.DeviceDpi / 96.0).ToString("0.00") + "x)");
                Console.WriteLine("Form Size: " + form.Size.Width + "x" + form.Size.Height + " | ClientSize: " + form.ClientSize.Width + "x" + form.ClientSize.Height);
                Console.WriteLine("Footer: " + form.QaFooter.Bounds + " | FooterButtons: " + form.QaFooterButtons.Bounds);

                for (int li = 0; li < langs.Length; li++)
                {
                    string lang = langs[li];
                    form.QaSetLanguage(lang);
                    for (int si = 0; si < screens.Length; si++)
                    {
                        string screen = screens[si];
                        form.QaShowScreen(screen);
                        form.PerformLayout();
                        form.Refresh();
                        Application.DoEvents();
                        System.Threading.Thread.Sleep(50);
                        form.Refresh();
                        Application.DoEvents();

                        string tag = string.Format("{0:00}_{1}_{2}", si + 1, screen, lang);
                        ValidateTree(form, form, tag, lang == "en");
                        ValidateFooter(form, tag);

                        string pngPath = Path.Combine(outDir, tag + ".png");
                        CaptureForm(form, pngPath);
                    }

                    // Also test & capture custom localized dialog (no OS-locale buttons!)
                    using (Form dlg = form.QaCreateSampleDialog("w5.test_not_connected", "w5.test_fail_title", true))
                    {
                        dlg.ShowInTaskbar = false;
                        dlg.StartPosition = FormStartPosition.Manual;
                        dlg.Location = new Point(-2000, -2000);
                        dlg.Show();
                        Application.DoEvents();
                        string dlgTag = "09_dialog_" + lang;
                        ValidateTree(dlg, dlg, dlgTag, lang == "en");
                        CaptureForm(dlg, Path.Combine(outDir, dlgTag + ".png"));
                        dlg.Close();
                    }
                }

                // Clean doc screenshots (no third-party conflict text)
                if (!string.IsNullOrEmpty(docsShotDir))
                {
                    form.QaSanitizeWelcomeForDocs();

                    form.QaSetLanguage("en");
                    form.QaShowScreen("smart_ready");
                    form.PerformLayout(); form.Refresh(); Application.DoEvents();
                    CaptureForm(form, Path.Combine(docsShotDir, "01_welcome_en.png"));

                    form.QaSetLanguage("ko");
                    form.QaShowScreen("smart_ready");
                    form.PerformLayout(); form.Refresh(); Application.DoEvents();
                    CaptureForm(form, Path.Combine(docsShotDir, "02_welcome_ko.png"));

                    form.QaSetLanguage("en");
                    form.QaShowScreen("smart_conflict");
                    form.PerformLayout(); form.Refresh(); Application.DoEvents();
                    CaptureForm(form, Path.Combine(docsShotDir, "03_conflict_auto_en.png"));

                    form.QaSetLanguage("en");
                    form.QaShowScreen("finish");
                    form.PerformLayout(); form.Refresh(); Application.DoEvents();
                    CaptureForm(form, Path.Combine(docsShotDir, "04_finish_en.png"));
                }

                form.Close();
            }

            Console.WriteLine();
            Console.WriteLine("UI QA complete. Failures: " + _failures);
            return (_failures == 0) ? 0 : 1;
        }

        private static void Fail(string tag, string msg)
        {
            _failures++;
            Console.WriteLine("  [FAIL] [" + tag + "] " + msg);
        }

        private static void ValidateFooter(WizardForm form, string tag)
        {
            Panel footer = form.QaFooter;
            if (footer.Width < form.ClientSize.Width - 2)
            {
                Fail(tag, "Footer width " + footer.Width + " < Form ClientSize.Width " + form.ClientSize.Width);
            }

            FlowLayoutPanel flp = form.QaFooterButtons;
            Rectangle flpScreen = footer.RectangleToClient(flp.RectangleToScreen(flp.ClientRectangle));
            if (flpScreen.Left < 0 || flpScreen.Right > footer.ClientSize.Width || flpScreen.Bottom > footer.ClientSize.Height)
            {
                Fail(tag, "Footer button strip clipped: " + flpScreen + " inside " + footer.ClientSize);
            }

            List<Control> visBtns = new List<Control>();
            foreach (Control c in flp.Controls)
            {
                if (c.Visible)
                {
                    visBtns.Add(c);
                    Rectangle bRect = footer.RectangleToClient(c.RectangleToScreen(c.ClientRectangle));
                    if (bRect.Left < 0 || bRect.Top < 0 || bRect.Right > footer.ClientSize.Width || bRect.Bottom > footer.ClientSize.Height)
                    {
                        Fail(tag, "Footer button '" + c.Text + "' clipped: " + bRect + " inside " + footer.ClientSize);
                    }
                }
            }

            visBtns.Sort(delegate(Control a, Control b) { return a.Left.CompareTo(b.Left); });
            for (int i = 1; i < visBtns.Count; i++)
            {
                int gap = visBtns[i].Left - visBtns[i - 1].Right;
                if (gap < 4)
                {
                    Fail(tag, "Footer buttons overlap/too close: '" + visBtns[i - 1].Text + "' & '" + visBtns[i].Text + "' gap=" + gap);
                }
            }
        }

        private static void ValidateTree(Control rootForm, Control parent, string tag, bool forbidHangul)
        {
            foreach (Control c in parent.Controls)
            {
                if (!c.Visible)
                {
                    continue;
                }

                if (forbidHangul && !(c is ComboBox) && Strings.ContainsHangul(c.Text))
                {
                    Fail(tag, "Hangul leaked in English UI control (" + c.GetType().Name + "): '" + Short(c.Text) + "'");
                }
                if (forbidHangul && (c is ComboBox) && Strings.ContainsHangul(c.Text))
                {
                    Fail(tag, "Hangul leaked in English ComboBox text: '" + Short(c.Text) + "'");
                }

                // Skip hidden scrollbar chrome or empty spacer panels
                if (c.Width > 0 && c.Height > 0 && parent != rootForm)
                {
                    if (c.Left < -1 || c.Top < -1 || c.Right > parent.ClientSize.Width + 1 || c.Bottom > parent.ClientSize.Height + 1)
                    {
                        Fail(tag, "Child clipped: type=" + c.GetType().Name + " text='" + Short(c.Text) + "' bounds=" + c.Bounds + " parentClient=" + parent.ClientSize);
                    }
                }

                Label lbl = c as Label;
                if (lbl != null)
                {
                    if (lbl.UseMnemonic)
                    {
                        Fail(tag, "Label has UseMnemonic=true: '" + Short(lbl.Text) + "'");
                    }
                    // Use GDI UseCompatibleTextRendering=false measurement for exact WinForms Label height
                    if (!string.IsNullOrEmpty(lbl.Text))
                    {
                        Size proposed = new Size(Math.Max(10, lbl.Width), int.MaxValue);
                        Size measured = TextRenderer.MeasureText(lbl.Text, lbl.Font, proposed, TextFormatFlags.WordBreak | TextFormatFlags.NoPrefix | TextFormatFlags.TextBoxControl);
                        if (measured.Height > lbl.Height + 2)
                        {
                            Fail(tag, "Label text height overflow: '" + Short(lbl.Text) + "' measured=" + measured.Height + "px > height=" + lbl.Height + "px (w=" + lbl.Width + ")");
                        }
                    }
                }

                Button btn = c as Button;
                if (btn != null)
                {
                    if (btn.UseMnemonic)
                    {
                        Fail(tag, "Button has UseMnemonic=true: '" + Short(btn.Text) + "'");
                    }
                    if (!string.IsNullOrEmpty(btn.Text))
                    {
                        Size measured = TextRenderer.MeasureText(btn.Text, btn.Font, new Size(int.MaxValue, int.MaxValue), TextFormatFlags.NoPrefix);
                        if (measured.Width > btn.Width - 4)
                        {
                            Fail(tag, "Button text width overflow: '" + Short(btn.Text) + "' measured=" + measured.Width + "px > btn.Width=" + btn.Width + "px");
                        }
                    }
                }

                RadioButton rb = c as RadioButton;
                if (rb != null && rb.UseMnemonic)
                {
                    Fail(tag, "RadioButton has UseMnemonic=true: '" + Short(rb.Text) + "'");
                }

                CheckBox chk = c as CheckBox;
                if (chk != null && chk.UseMnemonic)
                {
                    Fail(tag, "CheckBox has UseMnemonic=true: '" + Short(chk.Text) + "'");
                }

                if (c.HasChildren)
                {
                    ValidateTree(rootForm, c, tag, forbidHangul);
                }
            }
        }

        private static string Short(string s)
        {
            if (string.IsNullOrEmpty(s)) return string.Empty;
            string clean = s.Replace("\r", " ").Replace("\n", " ");
            return clean.Length > 45 ? clean.Substring(0, 45) + "..." : clean;
        }

        private static void CaptureForm(Form form, string path)
        {
            using (Bitmap bmp = new Bitmap(form.Width, form.Height))
            {
                form.DrawToBitmap(bmp, new Rectangle(0, 0, form.Width, form.Height));
                bmp.Save(path, ImageFormat.Png);
            }
        }
    }
}
