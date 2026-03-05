using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text.RegularExpressions;
using System.Windows.Forms;
using PressSharper;

namespace WordPressToOUCampus
{
    public partial class Form1 : Form
    {
        public Form1()
        {
            InitializeComponent();
        }

        private void btnBrowseWordPressExportFile_Click(object sender, EventArgs e)
        {
            var fileDialog = new OpenFileDialog();
            fileDialog.Filter = "WordPress Export Files|*.xml";
            var dialogResult = fileDialog.ShowDialog();

            if (dialogResult == DialogResult.OK)
            {
                txtWordPressExportFile.Text = fileDialog.FileName;
            }
        }

        private void cbImportPosts_CheckedChanged(object sender, EventArgs e)
        {
            txtPostTemplate.Enabled = cbImportPosts.Checked;
            btnBrowsePostTemplate.Enabled = cbImportPosts.Checked;
        }

        private void cbImportPages_CheckedChanged(object sender, EventArgs e)
        {
            txtPageTemplate.Enabled = cbImportPages.Checked;
            btnBrowsePageTemplate.Enabled = cbImportPages.Checked;
        }

        private void btnBrowsePostTemplate_Click(object sender, EventArgs e)
        {
            var fileDialog = new OpenFileDialog { Filter = "OU Campus Template Files|*.pcf" };
            var dialogResult = fileDialog.ShowDialog();

            if (dialogResult == DialogResult.OK)
            {
                txtPostTemplate.Text = fileDialog.FileName;
            }
        }

        private void btnBrowsePageTemplate_Click(object sender, EventArgs e)
        {
            var fileDialog = new OpenFileDialog { Filter = "OU Campus Template Files|*.pcf" };
            var dialogResult = fileDialog.ShowDialog();

            if (dialogResult == DialogResult.OK)
            {
                txtPageTemplate.Text = fileDialog.FileName;
            }
        }

        private void btnBrowseOutputDirectory_Click(object sender, EventArgs e)
        {
            var folderDialog = new FolderBrowserDialog();
            var dialogResult = folderDialog.ShowDialog();

            if (dialogResult == DialogResult.OK)
            {
                txtOutputDirectory.Text = folderDialog.SelectedPath;
            }
        }

        private void btnImport_Click(object sender, EventArgs e)
        {
            if (string.IsNullOrWhiteSpace(txtWordPressExportFile.Text))
            {
                MessageBox.Show("Please select a WordPress export file", "Error", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                txtWordPressExportFile.Focus();
                return;
            }

            if (!cbImportPosts.Checked && !cbImportPages.Checked)
            {
                MessageBox.Show("You must choose whether to import posts or pages (or both)", "Error", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }

            if (cbImportPosts.Checked && string.IsNullOrWhiteSpace(txtPostTemplate.Text))
            {
                MessageBox.Show("Please select a post template", "Error", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                txtPostTemplate.Focus();
                return;
            }

            if (cbImportPages.Checked && string.IsNullOrWhiteSpace(txtPageTemplate.Text))
            {
                MessageBox.Show("Please select a page template", "Error", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                txtPageTemplate.Focus();
                return;
            }

            if (string.IsNullOrWhiteSpace(txtOutputDirectory.Text))
            {
                MessageBox.Show("Please select an output directory", "Error", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                txtOutputDirectory.Focus();
                return;
            }

            Cursor.Current = Cursors.WaitCursor;

            try
            {
                string xml = File.ReadAllText(txtWordPressExportFile.Text);
                var blog = new Blog(xml);

                if (cbImportPosts.Checked)
                    Importer.ImportPosts(blog.GetPosts(), File.ReadAllText(txtPostTemplate.Text), txtOutputDirectory.Text);

                if (cbImportPages.Checked)
                    Importer.ImportPages(blog.GetPages(), File.ReadAllText(txtPageTemplate.Text), txtOutputDirectory.Text);
            }
            catch (Exception ex)
            {
                // TODO: handle error (could show messagebox etc.)
                throw;
            }

            Cursor.Current = Cursors.Default;
        }

        private void ImportPosts(Blog blog) { Importer.ImportPosts(blog.GetPosts(), File.ReadAllText(txtPostTemplate.Text), txtOutputDirectory.Text); }
        private void ImportPages(Blog blog) { Importer.ImportPages(blog.GetPages(), File.ReadAllText(txtPageTemplate.Text), txtOutputDirectory.Text); }
    }
}

