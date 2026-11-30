using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Drawing;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Text;
using System.Threading;
using System.Windows.Forms;
using System.Xml.Linq;
using FileParser;
using Newtonsoft.Json;
using Primitives;
using ScratchUtility;
using ViewSupport;

internal static class RegressionTests
{
    [STAThread]
    private static int Main(string[] args)
    {
        try
        {
            Thread.CurrentThread.CurrentCulture = CultureInfo.InvariantCulture;
            Thread.CurrentThread.CurrentUICulture = CultureInfo.InvariantCulture;
            Global.DesignMode = false;
            ViewContext.CanvasSize = new Size(800, 600);
            ViewContext.ViewAngle = 0;
            TestFaceNormals();
            TestBoxes(args[0], args[1]);
            TestModelImports(args[0], args[1]);
            TestExports(args[1]);
            if (!bool.Parse(args[2]))
            {
                TestInstalledPaths();
                TestStartupPainting();
                TestCanvasPaintScheduling();
            }
            Console.WriteLine("PASS: box geometry, face normals, model imports and refreshes, SVG/JSON exports" +
                (bool.Parse(args[2]) ? "." : ", bundled sample discovery, canvas paint scheduling, dialogs, and logging."));
            return 0;
        }
        catch (Exception exception)
        {
            Console.Error.WriteLine(exception);
            return 1;
        }
    }

    private static void TestBoxes(string samples, string output)
    {
        string cube = Path.Combine(samples, "cube.x3d");
        Assert(File.Exists(cube), "The cube sample was not bundled.");
        var sample = new X3DFile(cube);
        sample.Parse(1, false);
        Assert(sample.IndexedFaceSets.Count == 1, "The cube sample must contain one box.");
        AssertBox(sample.IndexedFaceSets[0], 1, 1, 1, false);

        string fixture = Path.Combine(output, "box-regression.x3d");
        File.WriteAllText(fixture, "<X3D><Scene id='test'><Shape><Box/></Shape>" +
            "<Shape><Box size='2.5, 4, 6'/></Shape></Scene></X3D>");
        Thread.CurrentThread.CurrentCulture = CultureInfo.GetCultureInfo("fr-FR");
        try
        {
            var parser = new X3DFile(fixture);
            parser.Parse(2, false);
            Assert(parser.IndexedFaceSets.Count == 2, "Both boxes must be imported.");
            AssertBox(parser.IndexedFaceSets[0], 2, 2, 2, false);
            AssertBox(parser.IndexedFaceSets[1], 2.5, 4, 6, false);
            parser.Parse(2, true);
            AssertBox(parser.IndexedFaceSets[1], 2.5, 4, 6, true);

            File.WriteAllText(fixture, "<scene render='true'><shape><box size='2 4 6'/></shape>" +
                "<viewpoint position='1, 2, 3'/></scene>");
            parser.Parse(1, false);
            Assert(parser.CameraPosition == new Coord(2, 3, -1), "Viewpoint position was not parsed.");
            AssertBox(parser.IndexedFaceSets[0], 2, 3, 1, false);

            File.WriteAllText(fixture, "<Scene><Shape><IndexedFaceSet coordIndex='0 1 2 -1'>" +
                "<Coordinate point='0 0 0, 1.5 0 0, 0 1 0'/></IndexedFaceSet></Shape>" +
                "<Shape><Box size='4 6 8'/></Shape></Scene>");
            parser.Parse(1, false);
            Assert(parser.IndexedFaceSets.Count == 2 && parser.IndexedFaceSets[0].Vertices.Count == 3 &&
                parser.IndexedFaceSets[0].AvailableVertexLocations[1].X == 1.5,
                "Mixed mesh and box geometry must be imported in order.");
            AssertBox(parser.IndexedFaceSets[1], 2, 3, 4, false);

            File.WriteAllText(fixture, "<Scene><Shape><Box size='2 0 3'/></Shape></Scene>");
            bool rejected = false;
            try { parser.Parse(1, false); }
            catch (FormatException) { rejected = true; }
            Assert(rejected, "Invalid box dimensions must be rejected.");

            File.WriteAllText(fixture, "<Scene><Shape><Box USE='other'/></Shape></Scene>");
            rejected = false;
            try { parser.Parse(1, false); }
            catch (NotSupportedException) { rejected = true; }
            Assert(rejected, "Unsupported box references must not produce default geometry.");
        }
        finally
        {
            Thread.CurrentThread.CurrentCulture = CultureInfo.InvariantCulture;
            File.Delete(fixture);
        }
    }

    private static void AssertBox(IndexedFaceSet model, double x, double y, double z, bool autoCenter)
    {
        Assert(model.Vertices.Count == 8 && model.Edges.Count == 12 && model.IndexedFaces.Count == 6,
            "Box topology must have 8 vertices, 12 edges and 6 faces.");
        Assert(model.Edges.All(edge => edge.OtherFace != null), "Box must be closed.");
        Coord[] vertices = model.AvailableVertexLocations;
        Assert(vertices.Min(v => v.X) == -x && vertices.Max(v => v.X) == x &&
            vertices.Min(v => v.Y) == -y && vertices.Max(v => v.Y) == y &&
            vertices.Min(v => v.Z) == (autoCenter ? -2 * z : -z) &&
            vertices.Max(v => v.Z) == (autoCenter ? 0 : z), "Box dimensions or centering are incorrect.");
        Coord center = new Coord(0, 0, autoCenter ? -z : 0);
        foreach (var face in model.IndexedFaces)
        {
            Assert(face.Vertices.Count == 4, "Box faces must be quads.");
            Coord a = face.Vertices[0].ModelingCoord;
            Coord b = face.Vertices[1].ModelingCoord;
            Coord c = face.Vertices[2].ModelingCoord;
            Coord normal = (b - a).CrossProduct(c - a);
            Coord outward = a - center;
            Assert(normal.X * outward.X + normal.Y * outward.Y + normal.Z * outward.Z > 0,
                "Box face winding must point outward.");
        }
    }

    private static void TestModelImports(string samples, string output)
    {
        var snapshot = new StringBuilder();
        foreach (string file in Directory.GetFiles(samples, "*", SearchOption.AllDirectories)
            .Where(IsModel).OrderBy(f => f, StringComparer.Ordinal))
        {
            Console.WriteLine("Importing " + Path.GetFileName(file));
            List<IndexedFaceSet> models;
            if (Path.GetExtension(file).Equals(".stl", StringComparison.OrdinalIgnoreCase))
            {
                models = new List<IndexedFaceSet> { StlSerializer.Deserialize(file) };
            }
            else
            {
                var parser = new X3DFile(file);
                parser.Parse(1.0, true);
                models = parser.IndexedFaceSets;
            }
            Assert(models.Count > 0, "No geometry imported from " + file);
            snapshot.AppendLine(Path.GetFileName(file));
            foreach (var model in models)
            {
                Assert(model.Vertices.Count > 0 && model.Edges.Count > 0, "Empty model: " + file);
                snapshot.AppendLine(model.Vertices.Count + "," + model.Edges.Count + "," + model.IndexedFaces.Count);
                foreach (Coord point in model.AvailableVertexLocations)
                {
                    snapshot.AppendLine(point.X.ToString("R") + "," + point.Y.ToString("R") + "," + point.Z.ToString("R"));
                }
                foreach (double angle in new[] { -30.0, 0.0, 30.0 })
                {
                    ViewContext.ViewAngle = angle;
                    foreach (bool switchBackFront in new[] { false, true })
                    {
                        model.Refresh(switchBackFront);
                        foreach (var face in model.IndexedFaces)
                        {
                            Assert(IsFinite(face.NormalVector) && IsFinite(face.NormalVector_ModelingCoordinates),
                                "Invalid face normal in " + file);
                        }
                    }
                }
            }
        }
        ViewContext.ViewAngle = 0;
        Assert(snapshot.Length > 0, "No sample models were tested.");
        File.WriteAllText(Path.Combine(output, "models.txt"), snapshot.ToString());
    }

    private static void TestFaceNormals()
    {
        Matrix previousMatrix = Transformer.ModelToWindowMatrix;
        Transformer.ModelToWindowMatrix = new Matrix();
        try
        {
            string[] polygons =
            {
                "0 0 0, 2 0 0, 0 2 0",
                "0 0 0, 2 0 0, 2 2 0, 0 2 0",
                "0 0 0, 2 0 0, 2 0 0, 0 2 0",
                "0 0 0, 0 0 0, 2 0 0, 0 2 0",
                "0 0 0, 1 0 0, 2 0 0, 2 2 0, 0 2 0",
                "0 0 0, 2 0 0, 1 1 0, 2 2 0, 0 2 0",
                "0 0 0, 1 0 0, 2 0 0",
                "0 0 0, 0 0 0, 0 0 0"
            };
            for (int i = 0; i < polygons.Length; i++)
            {
                int count = polygons[i].Split(',').Length;
                var indices = Enumerable.Range(0, count).Select(n => n.ToString()).ToArray();
                var model = new IndexedFaceSet(CoordMode.XYZ, "normal regression " + i,
                    string.Join(" ", indices) + " -1, " +
                    string.Join(" ", indices.Reverse()) + " -1", polygons[i], 1, false);
                bool zeroArea = i >= polygons.Length - 2;
                Assert(model.Edges.All(e => e.OtherFace != null),
                    "Normal test must exercise closed-face culling.");
                foreach (bool switchBackFront in new[] { false, true })
                {
                    model.Refresh(switchBackFront);
                    for (int faceIndex = 0; faceIndex < model.IndexedFaces.Count; faceIndex++)
                    {
                        var face = model.IndexedFaces[faceIndex];
                        Coord expected = zeroArea ? new Coord(0, 0, 0) :
                            new Coord(0, 0, faceIndex == 0 ? -1 : 1);
                        Assert(face.NormalVector == expected && face.NormalVector_ModelingCoordinates == expected,
                            "Incorrect normal or winding for polygon " + i);
                        Assert(face.IsFrontFacing == (!zeroArea && (switchBackFront ? faceIndex == 0 : faceIndex == 1)),
                            "Incorrect front/back classification for polygon " + i);
                    }
                }

                model.AvailableViewVertexLocations_ZeroAngle =
                    Enumerable.Repeat(new Coord(0, 0, 0), count).ToArray();
                model.RefreshArcLocationsOnly(false);
                foreach (var face in model.IndexedFaces)
                {
                    Assert(face.NormalVector == new Coord(0, 0, 0),
                        "Collapsed view geometry must have a finite zero normal.");
                    Assert(!face.IsBetweenCameraAndPoint3D(new Coord(0, 0, -1)),
                        "Zero-area faces must not occlude other geometry.");
                }
            }
        }
        finally
        {
            Transformer.ModelToWindowMatrix = previousMatrix;
        }
    }

    private static bool IsFinite(Coord coord)
    {
        return coord.IsValid() && !double.IsInfinity(coord.X) &&
            !double.IsInfinity(coord.Y) && !double.IsInfinity(coord.Z);
    }

    private static void TestExports(string output)
    {
        var arcs = new List<ArcShape>
        {
            new ArcShape { EdgeID = 2, ZeroCoord = new Coord(1.25, 2.5, 3.75),
                ArcRect = new Rectangle(10, 20, 40, 40), StartAngle = 12.5f, SweepAngle = 45 },
            new ArcShape { EdgeID = 1, ZeroCoord = new Coord(-1.25, 0, 0),
                ArcRect = new Rectangle(0, 0, 20, 20), StartAngle = 180, SweepAngle = 0 }
        };
        var vectors = new List<VectorShape>
        {
            new LineShape { Color = "black", Start = new PointF(1.25f, 2.5f), End = new PointF(12.5f, 25.75f) },
            new PathShape { Color = "blue", Path = new List<Tuple<PointF, PointF>>
                { Tuple.Create(new PointF(0, 0), new PointF(10.5f, 20.25f)) } }
        };
        var serializer = new SvgSerializer();
        string svg = serializer.Serialize(arcs, vectors).ToString();
        var document = XDocument.Parse(svg);
        XNamespace ns = "http://www.w3.org/2000/svg";
        Assert(document.Root.Name == ns + "svg" && document.Root.Elements(ns + "path").Count() == 3,
            "SVG geometry is missing.");
        File.WriteAllText(Path.Combine(output, "export.svg"), svg);

        string arcFile = Path.Combine(output, "arcs.json");
        File.WriteAllText(arcFile, JsonConvert.SerializeObject(arcs));
        var restored = serializer.DeSerializeJson(arcFile);
        Assert(restored.Count == 2 && restored[1].StartAngle == 12.5f &&
            restored[1].ZeroCoord.X == 1.25 && restored[1].ArcRect.Width == 40,
            "Arc JSON did not round-trip.");
        var shapes = new List<VectorShape>();
        shapes.AddRange(arcs);
        shapes.AddRange(vectors);
        File.WriteAllText(Path.Combine(output, "shapes.json"), JsonConvert.SerializeObject(shapes));

        Thread.CurrentThread.CurrentCulture = CultureInfo.GetCultureInfo("fr-FR");
        try
        {
            Assert(serializer.Serialize(arcs, vectors).ToString() == svg, "SVG changed with UI locale.");
            Assert(JsonConvert.SerializeObject(shapes) == File.ReadAllText(Path.Combine(output, "shapes.json")),
                "JSON changed with UI locale.");
        }
        finally
        {
            Thread.CurrentThread.CurrentCulture = CultureInfo.InvariantCulture;
        }
    }

    private static void TestInstalledPaths()
    {
        string appDirectory = AppDomain.CurrentDomain.BaseDirectory;
        Assert(!Path.GetFullPath(Environment.CurrentDirectory).TrimEnd('\\').Equals(
            appDirectory.TrimEnd('\\'), StringComparison.OrdinalIgnoreCase), "Test must run from an unrelated directory.");
        Application.EnableVisualStyles();
        Application.SetCompatibleTextRenderingDefault(false);
        using (var form = new ScratchTest.ScratchTest())
        {
            var files = (ComboBox)GetField(form, "mFilesComboBox");
            string dataDirectory = Path.Combine(appDirectory, "Data");
            int expected = Directory.GetFiles(dataDirectory, "*", SearchOption.AllDirectories).Count(IsModel);
            Assert(expected > 0 && files.Items.Count == expected, "Bundled samples were not discovered.");
            Assert(files.SelectedItem != null &&
                (string)files.SelectedItem.GetType().GetProperty("FilePath").GetValue(files.SelectedItem, null) ==
                    Path.Combine(dataDirectory, "v1e-10mm.stl"),
                "The default bundled STL was not selected at startup.");
            var view = (Control)GetField(form, "mView");
            using (var bitmap = new Bitmap(view.Width, view.Height))
            using (var emptyBitmap = new Bitmap(view.Width, view.Height))
            {
                view.DrawToBitmap(bitmap, view.ClientRectangle);
                Drawing.ClearShapes();
                Drawing.MarkAsDirty(RedrawTypeRequired.RecalculateViewPrimitives);
                view.DrawToBitmap(emptyBitmap, view.ClientRectangle);
                bool hasDrawing = false;
                for (int y = 0; y < bitmap.Height && !hasDrawing; y++)
                    for (int x = 0; x < bitmap.Width && !hasDrawing; x++)
                        hasDrawing = bitmap.GetPixel(x, y).ToArgb() != emptyBitmap.GetPixel(x, y).ToArgb();
                Assert(hasDrawing, "The default model did not render on the canvas.");
            }
            Assert(files.Items.Cast<object>().Any(item => item.ToString() == "cube.x3d"),
                "The cube sample is missing from the model dropdown.");
            foreach (object item in files.Items)
            {
                string path = (string)item.GetType().GetProperty("FilePath").GetValue(item, null);
                Assert(Path.IsPathRooted(path) && File.Exists(path) &&
                    path.StartsWith(dataDirectory + Path.DirectorySeparatorChar, StringComparison.OrdinalIgnoreCase),
                    "Sample path depends on the working directory.");
            }
            form.GetType().GetMethod("HandleOpenFile", BindingFlags.Instance | BindingFlags.NonPublic)
                .Invoke(form, new object[] { Path.Combine(dataDirectory, "v1e-10mm.x3d") });
            Assert(files.SelectedItem != null && files.SelectedItem.ToString() == "v1e-10mm.x3d",
                "Opening another model after startup did not select it.");
            files.SelectedItem = files.Items.Cast<object>().First(item => item.ToString() == "cube.x3d");
            foreach (string field in new[] { "mOpenFileDialog", "mExportSvgDialog" })
            {
                var dialog = (FileDialog)GetField(form, field);
                Assert(dialog.InitialDirectory == Environment.GetFolderPath(Environment.SpecialFolder.MyDocuments) &&
                    dialog.RestoreDirectory, "File dialog retains a developer-specific directory.");
            }
        }

        Type program = typeof(ScratchTest.ScratchTest).Assembly.GetType("ScratchTest.Program");
        program.GetMethod("InitializeLogging", BindingFlags.Static | BindingFlags.NonPublic).Invoke(null, null);
        var listener = (TextWriterTraceListener)Trace.Listeners["textListener"];
        try
        {
            string expectedLog = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
                "HoloZens", "HoloZens.log");
            var writer = (StreamWriter)listener.Writer;
            Assert(((FileStream)writer.BaseStream).Name == expectedLog, "Log is not in per-user application data.");
            string marker = "HoloZens path regression " + Guid.NewGuid().ToString("N");
            Trace.WriteLine(marker);
            Trace.Flush();
            using (var stream = new FileStream(expectedLog, FileMode.Open, FileAccess.Read, FileShare.ReadWrite))
            using (var reader = new StreamReader(stream))
            {
                Assert(reader.ReadToEnd().Contains(marker), "Log output was not persisted.");
            }
            Assert(!File.Exists(Path.Combine(Environment.CurrentDirectory, "ScratchTest.log")) &&
                !File.Exists(Path.Combine(appDirectory, "ScratchTest.log")), "Log leaked into a working/install directory.");
        }
        finally
        {
            Trace.Listeners.Remove(listener);
            listener.Dispose();
        }
    }

    private static void TestStartupPainting()
    {
        using (var form = new ScratchTest.ScratchTest())
        using (var timer = new System.Windows.Forms.Timer())
        {
            var view = (Control)GetField(form, "mView");
            var openButton = (Control)GetField(form, "mOpenButton");
            int canvasPaints = 0;
            int buttonPaints = 0;
            view.Paint += delegate { canvasPaints++; };
            openButton.Paint += delegate { buttonPaints++; };
            timer.Interval = 500;
            timer.Tick += delegate { form.Close(); };
            form.Shown += delegate { timer.Start(); };
            Application.Run(form);
            Assert(buttonPaints > 0, "Startup animation starved the other controls' initial painting.");
            Assert(canvasPaints > 1, "Glow animation did not continue after the initial paint.");
        }
    }

    private static void TestCanvasPaintScheduling()
    {
        bool previousGlow = DrawOptions.ShowGlow;
        bool previousDoDraw = Drawing.DoDraw;
        try
        {
            using (var view = new ScratchView.ViewControl())
            using (var bitmap = new Bitmap(view.Width, view.Height))
            {
                DrawOptions.ShowGlow = true;
                Drawing.DoDraw = true;
                view.DrawToBitmap(bitmap, view.ClientRectangle);
                int invalidations = 0;
                view.Invalidated += delegate { invalidations++; };

                view.DrawToBitmap(bitmap, view.ClientRectangle);
                Assert(invalidations == 0, "Painting glow immediately requested another paint.");

                var timer = (System.Windows.Forms.Timer)GetField(view, "mAnimationTimer");
                MethodInfo tick = typeof(System.Windows.Forms.Timer).GetMethod("OnTick",
                    BindingFlags.Instance | BindingFlags.NonPublic);
                tick.Invoke(timer, new object[] { EventArgs.Empty });
                Assert(invalidations > 0, "The animation timer did not request the next glow frame.");

                DrawOptions.ShowGlow = false;
                invalidations = 0;
                tick.Invoke(timer, new object[] { EventArgs.Empty });
                Assert(invalidations == 0, "The animation timer repainted with glow disabled.");

                DrawOptions.ShowGlow = true;
                Drawing.DoDraw = false;
                invalidations = 0;
                tick.Invoke(timer, new object[] { EventArgs.Empty });
                Assert(invalidations == 0, "The animation timer repainted with drawing disabled.");
            }
        }
        finally
        {
            DrawOptions.ShowGlow = previousGlow;
            Drawing.DoDraw = previousDoDraw;
        }
    }

    private static object GetField(object instance, string name)
    {
        return instance.GetType().GetField(name, BindingFlags.Instance | BindingFlags.NonPublic).GetValue(instance);
    }

    private static bool IsModel(string path)
    {
        string extension = Path.GetExtension(path);
        return extension.Equals(".stl", StringComparison.OrdinalIgnoreCase) ||
            extension.Equals(".x3d", StringComparison.OrdinalIgnoreCase);
    }

    private static void Assert(bool condition, string message)
    {
        if (!condition) throw new InvalidOperationException(message);
    }
}
