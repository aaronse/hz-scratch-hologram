using System;
using System.Diagnostics;
using System.IO;
using System.Windows.Forms;

namespace ScratchTest
{
    static class Program
    {
        /// <summary>
        /// The main entry point for the application.
        /// </summary>
        [STAThread]
        static int Main()
        {
            Application.EnableVisualStyles();
            Application.SetCompatibleTextRenderingDefault(false);

            try
            {
                InitializeLogging();
            }
            catch (Exception exception) when (exception is IOException || exception is UnauthorizedAccessException)
            {
                MessageBox.Show("HoloZens could not open its log file in your local application data folder.\n\n" +
                    exception.Message, "HoloZens", MessageBoxButtons.OK, MessageBoxIcon.Error);
                return 1;
            }

            try
            {
                Trace.WriteLine("Starting HoloZens " + Application.ProductVersion);
                Application.Run(new ScratchTest());
                return 0;
            }
            finally
            {
                Trace.Close();
            }
        }

        private static void InitializeLogging()
        {
            string logDirectory = Path.Combine(
                Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "HoloZens");
            Directory.CreateDirectory(logDirectory);
            var logStream = new FileStream(Path.Combine(logDirectory, "HoloZens.log"),
                FileMode.Append, FileAccess.Write, FileShare.ReadWrite);
            Trace.Listeners.Add(new TextWriterTraceListener(new StreamWriter(logStream), "textListener"));
            Trace.AutoFlush = true;
        }
    }
}
