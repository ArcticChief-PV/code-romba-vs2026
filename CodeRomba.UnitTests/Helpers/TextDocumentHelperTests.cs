using EnvDTE;
using Microsoft.VisualStudio.Shell;
using Microsoft.VisualStudio.Text;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using NSubstitute;
using System;
using System.Linq;
using System.Reflection;
using System.Windows.Threading;
using WinterbiteStudios.CodeRomba.Helpers;

namespace WinterbiteStudios.CodeRomba.UnitTests.Helpers
{
    /// <summary>
    /// Tests for the <see cref="TextDocumentHelper" /> class.
    /// </summary>
    [TestClass]
    public class TextDocumentHelperTests
    {
        /// <summary>
        /// Treats the test thread as the Visual Studio UI thread, which the helper requires.
        /// </summary>
        [TestInitialize]
        public void TestInitialize()
        {
            SetUIThreadDispatcher(Dispatcher.CurrentDispatcher);
        }

        /// <summary>
        /// Clears the UI thread so that other tests are not affected.
        /// </summary>
        [TestCleanup]
        public void TestCleanup()
        {
            SetUIThreadDispatcher(null);
        }

        /// <summary>
        /// Verifies that the text of a method declaration starts at the declaration itself, for
        /// both Windows and Unix line endings. An earlier call to the same method must not be
        /// included, because it makes the method look like an explicit interface implementation.
        /// </summary>
        /// <param name="lineEnding">The line ending used by the document.</param>
        [DataTestMethod]
        [DataRow("\r\n")]
        [DataRow("\n")]
        public void ShouldStartTextAtTheStartPoint(string lineEnding)
        {
            const string declaration = "private async Task OpenFileAsync";
            string text = "this.OpenFileAsync();" + string.Concat(Enumerable.Repeat(lineEnding, 40)) + declaration + "()";
            ITextSnapshot snapshot = CreateSnapshot(text, lineEnding);
            TextPoint startPoint = CreateTextPoint(line: 41, lineCharOffset: 1, absoluteCharOffset: "this.OpenFileAsync();".Length + 40 + 1);
            int endPosition = text.LastIndexOf("()", StringComparison.Ordinal);

            string result = TextDocumentHelper.GetTextToPosition(snapshot, startPoint, endPosition);

            Assert.AreEqual(declaration, result);
        }

        /// <summary>
        /// Creates a snapshot of the specified text.
        /// </summary>
        /// <param name="text">The text of the snapshot.</param>
        /// <param name="lineEnding">The line ending used by the text.</param>
        /// <returns>The snapshot.</returns>
        private static ITextSnapshot CreateSnapshot(string text, string lineEnding)
        {
            var snapshot = Substitute.For<ITextSnapshot>();
            snapshot.Length.Returns(text.Length);
            snapshot.GetText(Arg.Any<int>(), Arg.Any<int>()).Returns(x => text.Substring(x.ArgAt<int>(0), x.ArgAt<int>(1)));

            string[] lines = text.Split(new[] { lineEnding }, StringSplitOptions.None);
            int position = 0;
            for (int lineNumber = 0; lineNumber < lines.Length; lineNumber++)
            {
                var line = Substitute.For<ITextSnapshotLine>();
                var start = new SnapshotPoint(snapshot, position);
                line.Start.Returns(start);
                snapshot.GetLineFromLineNumber(lineNumber).Returns(line);
                position += lines[lineNumber].Length + lineEnding.Length;
            }

            return snapshot;
        }

        /// <summary>
        /// Creates a text point. Visual Studio counts every line ending as a single character in
        /// the absolute offset, even when the document uses two characters.
        /// </summary>
        /// <param name="line">The line number, starting at one.</param>
        /// <param name="lineCharOffset">The position within the line, starting at one.</param>
        /// <param name="absoluteCharOffset">The position within the document, starting at one.</param>
        /// <returns>The text point.</returns>
        private static TextPoint CreateTextPoint(int line, int lineCharOffset, int absoluteCharOffset)
        {
            var point = Substitute.For<TextPoint>();
            point.Line.Returns(line);
            point.LineCharOffset.Returns(lineCharOffset);
            point.AbsoluteCharOffset.Returns(absoluteCharOffset);
            return point;
        }

        /// <summary>
        /// Sets the dispatcher that Visual Studio uses to recognize the UI thread.
        /// </summary>
        /// <param name="dispatcher">The dispatcher of the UI thread, or null to clear it.</param>
        private static void SetUIThreadDispatcher(Dispatcher dispatcher)
        {
            typeof(ThreadHelper)
                .GetField("uiThreadDispatcher", BindingFlags.NonPublic | BindingFlags.Static)
                .SetValue(null, dispatcher);
        }
    }
}