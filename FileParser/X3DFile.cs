using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using Primitives;
using System.Xml;
using System.IO;
using System.Globalization;
using System.Text.RegularExpressions;
using ScratchUtility;

namespace FileParser
{
    public class X3DFile
    {
        public string Name { get; set; }
        public string FullPath { get; set; }

        public List<IndexedFaceSet> IndexedFaceSets { get; set; }

        private bool _hasCamera = false;
        public Coord CameraPosition { get; set; }

        public X3DFile(string fullPath)
        {
            Name = Path.GetFileName(fullPath);
            FullPath = fullPath;
        }

        /// <summary>Parses the x3d file that this X3dFile represents and extracts the IndexedFaces and CameraPosition.</summary>
        public void Parse(double scale, bool autoCenter)
        {
            this.IndexedFaceSets = new List<IndexedFaceSet>();

            // Some exported files contain invalid metadata before Scene, so read the scene as a fragment.
            string scene;
            using (var sr = new StreamReader(FullPath))
            {
                string line;
                scene = null;
                while ((line = sr.ReadLine()) != null)
                {
                    Match match = Regex.Match(line, @"<scene(?=[\s/>])", RegexOptions.IgnoreCase);
                    if (match.Success)
                    {
                        scene = line.Substring(match.Index) + Environment.NewLine + sr.ReadToEnd();
                        break;
                    }
                }
            }
            if (scene == null)
                throw new FormatException("X3D file does not contain a Scene element.");
            
            string name = "";
            List<string> coordIndices = new List<string>();
            List<string> points = new List<string>();
            _hasCamera = false;

            try
            {
                using (var reader = new XmlTextReader(new StringReader(scene))
                    { DtdProcessing = DtdProcessing.Prohibit, XmlResolver = null, Normalization = false })
                {
                    while (reader.Read())
                    {
                        if (reader.NodeType == XmlNodeType.Element)
                        {
                            if (IsElement(reader, "Transform"))
                                name = GetAttribute(reader, "DEF");
                            else if (IsElement(reader, "IndexedFaceSet"))
                                coordIndices.Add(GetAttribute(reader, "coordIndex"));
                            else if (IsElement(reader, "Coordinate"))
                                points.Add(GetAttribute(reader, "point"));
                            else if (IsElement(reader, "Box"))
                            {
                                if (GetAttribute(reader, "USE") != null)
                                    throw new NotSupportedException("Box USE references are not supported.");
                                coordIndices.Add("0 3 2 1 -1, 4 5 6 7 -1, 0 1 5 4 -1, " +
                                    "3 7 6 2 -1, 0 4 7 3 -1, 1 2 6 5 -1");
                                points.Add(BoxPoints(GetAttribute(reader, "size")));
                            }
                            else if (IsElement(reader, "Viewpoint"))
                            {
                                double[] camera = ParseTriple(GetAttribute(reader, "position") ?? "0 0 10", "Viewpoint position");
                                CameraPosition = new Coord(camera[1] * scale, camera[2] * scale, -camera[0] * scale);
                                _hasCamera = true;
                            }
                        }

                        if (reader.NodeType == XmlNodeType.EndElement && IsElement(reader, "Scene"))
                            break;
                    }
                }

                for (int i = 0; i < coordIndices.Count; i++)
                {
                    CoordMode coordMode = (_hasCamera) ? CoordMode.YZX : CoordMode.XYZ;
                    IndexedFaceSet ifs = new IndexedFaceSet(
                        coordMode, 
                        name, 
                        coordIndices[i], 
                        points[i], 
                        scale,
                        autoCenter);

                    IndexedFaceSets.Add(ifs);
                }
            }
            catch (Exception e)
            {
                Console.WriteLine(e);
                throw;
            }
        }

        private static bool IsElement(XmlReader reader, string name)
        {
            return string.Equals(reader.LocalName, name, StringComparison.OrdinalIgnoreCase);
        }

        private static string GetAttribute(XmlReader reader, string name)
        {
            string value = null;
            if (reader.MoveToFirstAttribute())
            {
                do
                {
                    if (string.Equals(reader.LocalName, name, StringComparison.OrdinalIgnoreCase))
                    {
                        value = reader.Value;
                        break;
                    }
                } while (reader.MoveToNextAttribute());
                reader.MoveToElement();
            }
            return value;
        }

        private static double[] ParseTriple(string text, string field)
        {
            string[] values = text.Split(new[] { ' ', '\t', '\r', '\n', ',' }, StringSplitOptions.RemoveEmptyEntries);
            var result = new double[3];
            if (values.Length != 3)
                throw new FormatException(field + " must contain three numbers.");
            for (int i = 0; i < result.Length; i++)
            {
                if (!double.TryParse(values[i], NumberStyles.Float, CultureInfo.InvariantCulture, out result[i]) ||
                    double.IsNaN(result[i]) || double.IsInfinity(result[i]))
                    throw new FormatException(field + " must contain three finite numbers.");
            }
            return result;
        }

        private static string BoxPoints(string size)
        {
            double[] dimensions = ParseTriple(size ?? "2 2 2", "Box size");
            if (dimensions.Any(value => value <= 0))
                throw new FormatException("Box size must contain positive numbers.");
            double x = dimensions[0] / 2, y = dimensions[1] / 2, z = dimensions[2] / 2;
            var corners = new[]
            {
                new Coord(-x, -y, -z), new Coord(x, -y, -z),
                new Coord(x, y, -z), new Coord(-x, y, -z),
                new Coord(-x, -y, z), new Coord(x, -y, z),
                new Coord(x, y, z), new Coord(-x, y, z)
            };
            return string.Join(", ", corners.Select(c => string.Format(CultureInfo.InvariantCulture,
                "{0:R} {1:R} {2:R}", c.X, c.Y, c.Z)));
        }

        public override string ToString()
        {
            return Name;
        }
    }
}
