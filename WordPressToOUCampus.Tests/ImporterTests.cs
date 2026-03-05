using Microsoft.VisualStudio.TestTools.UnitTesting;
using PressSharper;
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;

namespace WordPressToOUCampus.Tests
{
    [TestClass]
    public class ImporterTests
    {
        private string _tempDir;
        private string _template;

        [TestInitialize]
        public void Setup()
        {
            _tempDir = Path.Combine(Path.GetTempPath(), Guid.NewGuid().ToString());
            Directory.CreateDirectory(_tempDir);
            _template = "Title: {{post-title}}\nBody: {{post-body}}";
        }

        [TestCleanup]
        public void Cleanup()
        {
            try { Directory.Delete(_tempDir, true); } catch { }
        }

        [TestMethod]
        public void ImportPosts_CreatesFileWithReplacements()
        {
            var post = new Post
            {
                Title = "Hello & World",
                Body = "This is body",
                Slug = "hello-world",
                PublishDate = new DateTime(2020, 1, 1),
                Excerpt = "",
                Author = new Author { DisplayName = "A", Email = "a@b" },
                Tags = new List<Tag>(),
                Categories = new List<Category>(),
            };

            Importer.ImportPosts(new[] { post }, _template, _tempDir);
            string path = Path.Combine(_tempDir, "posts", "hello-world.pcf");
            Assert.IsTrue(File.Exists(path), "Output file should exist");

            string content = File.ReadAllText(path);
            Assert.IsTrue(content.Contains("Hello &amp; World"));
            Assert.IsTrue(content.Contains("This is body"));
        }

        [TestMethod]
        public void ImportPages_CreatesPageFile()
        {
            var page = new Page
            {
                Title = "Page 1",
                Body = "<p>Content</p>",
                Slug = "page-1",
                PublishDate = new DateTime(2021, 2, 2),
                ParentId = null,
            };

            Importer.ImportPages(new[] { page }, "<html>{{page-body}}</html>", _tempDir);
            string path = Path.Combine(_tempDir, "pages", "page-1.pcf");
            Assert.IsTrue(File.Exists(path));
            string content = File.ReadAllText(path);
            Assert.IsTrue(content.Contains("<p>Content</p>"));
        }

        [TestMethod]
        public void SanitizeSlug_RemovesUnsafeCharacters()
        {
            Assert.AreEqual("untitled", Importer.SanitizeSlug("..\\..\\"));
            Assert.AreEqual("example-slug", Importer.SanitizeSlug("Example Slug!!"));
            Assert.AreEqual("abc123", Importer.SanitizeSlug("a_b c/./123"));
        }

        [TestMethod]
        public void ImportPosts_DoesNotWriteOutsideOutputRoot()
        {
            var malicious = new Post
            {
                Title = "Evil",
                Body = "<p>X</p>",
                Slug = "..\\outside\\evil",
                PublishDate = DateTime.Now,
                Excerpt = "",
                Author = new Author { DisplayName = "A", Email = "a@b" },
                Tags = new List<Tag>(),
                Categories = new List<Category>(),
            };

            Importer.ImportPosts(new[] { malicious }, _template, _tempDir);

            // ensure no files exist outside _tempDir
            var all = Directory.EnumerateFiles(_tempDir, "*", SearchOption.AllDirectories);
            Assert.IsTrue(all.All(p => p.StartsWith(Path.GetFullPath(_tempDir), StringComparison.OrdinalIgnoreCase)));

            // check that a sanitized file exists inside
            var postsDir = Path.Combine(_tempDir, "posts");
            Assert.IsTrue(Directory.Exists(postsDir));
            var files = Directory.GetFiles(postsDir);
            Assert.IsTrue(files.Length == 1);
            Assert.IsTrue(Path.GetFileName(files[0]).StartsWith("untitled") || Path.GetFileName(files[0]) == "evil.pcf");
        }

        [TestMethod]
        public void ImportPages_DoesNotWriteOutsideOutputRoot()
        {
            var page = new Page
            {
                Title = "Safe",
                Body = "OK",
                Slug = "normal",
                PublishDate = DateTime.Now,
                ParentId = 1,
            };
            var parent = new Page
            {
                Id = 1,
                Title = "Parent",
                Body = "",
                Slug = "..\\..\\evil",
                PublishDate = DateTime.Now,
                ParentId = null,
            };
            var pages = new List<Page> { parent, page };

            Importer.ImportPages(pages, "<html>{{page-body}}</html>", _tempDir);
            var all = Directory.EnumerateFiles(_tempDir, "*", SearchOption.AllDirectories);
            Assert.IsTrue(all.All(p => p.StartsWith(Path.GetFullPath(_tempDir), StringComparison.OrdinalIgnoreCase)));
        }
    }
}