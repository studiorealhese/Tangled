using System.Collections.Generic;
using System.Globalization;
using System.IO;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;

namespace Tangled.EditorTools
{
    /// <summary>
    /// Reads the kit's OBJ + MTL files directly and bakes Unity Mesh assets with flat (faceted) normals,
    /// one submesh per material, plus URP/Lit materials made from the MTL diffuse (Kd) colours.
    ///
    /// Why not Unity's own OBJ import: the kit's OBJs have no normals and their MTL materials would come in
    /// as Built-in Standard materials (pink under URP). Baking here gives predictable materials, axes and
    /// pivots. Axis conversion matches Unity's OBJ importer: X is negated (right-handed -> left-handed)
    /// and the triangle winding is reversed, so a model looks the same as if dragged into the project.
    /// </summary>
    public class ObjModelBaker
    {
        public class Part
        {
            public string Name;
            public string Material;
            public readonly List<int> Triangles = new List<int>(); // indices into Positions, Unity winding
        }

        public readonly List<Vector3> Positions = new List<Vector3>();   // already in Unity space
        public readonly List<Part> Parts = new List<Part>();
        public readonly Dictionary<string, Color> Colors = new Dictionary<string, Color>();

        public static ObjModelBaker Load(string objPath)
        {
            var model = new ObjModelBaker();
            Part current = null;
            string name = Path.GetFileNameWithoutExtension(objPath), mat = "default";
            foreach (var raw in File.ReadAllLines(objPath))
            {
                var line = raw.Trim();
                if (line.Length == 0 || line[0] == '#') continue;
                var s = line.Split((char[])null, System.StringSplitOptions.RemoveEmptyEntries);
                switch (s[0])
                {
                    case "v":
                        model.Positions.Add(new Vector3(-F(s[1]), F(s[2]), F(s[3])));
                        break;
                    case "o":
                    case "g":
                        name = s.Length > 1 ? s[1] : name; current = null;
                        break;
                    case "usemtl":
                        mat = s.Length > 1 ? s[1] : "default"; current = null;
                        break;
                    case "mtllib":
                        string mtl = Path.Combine(Path.GetDirectoryName(objPath), s[1]);
                        if (File.Exists(mtl)) ReadMtl(mtl, model.Colors);
                        break;
                    case "f":
                        if (current == null) { current = new Part { Name = name, Material = mat }; model.Parts.Add(current); }
                        var idx = new int[s.Length - 1];
                        for (int i = 1; i < s.Length; i++)
                        {
                            int v = int.Parse(s[i].Split('/')[0], CultureInfo.InvariantCulture);
                            idx[i - 1] = v < 0 ? model.Positions.Count + v : v - 1;
                        }
                        // Fan triangulation; reverse winding because X was mirrored.
                        for (int k = 1; k + 1 < idx.Length; k++)
                        {
                            current.Triangles.Add(idx[0]);
                            current.Triangles.Add(idx[k + 1]);
                            current.Triangles.Add(idx[k]);
                        }
                        break;
                }
            }
            return model;
        }

        private static float F(string s) => float.Parse(s, NumberStyles.Float, CultureInfo.InvariantCulture);

        private static void ReadMtl(string path, Dictionary<string, Color> colors)
        {
            string current = null;
            foreach (var raw in File.ReadAllLines(path))
            {
                var s = raw.Trim().Split((char[])null, System.StringSplitOptions.RemoveEmptyEntries);
                if (s.Length == 0) continue;
                if (s[0] == "newmtl") { current = s[1]; colors[current] = Color.white; }
                else if (s[0] == "Kd" && current != null) colors[current] = new Color(F(s[1]), F(s[2]), F(s[3]), 1f);
            }
        }

        /// <summary>Bounds (Unity space) of the parts that pass the filter.</summary>
        public Bounds BoundsOf(System.Func<int, Part, bool> include)
        {
            bool any = false;
            var b = new Bounds();
            for (int i = 0; i < Parts.Count; i++)
            {
                if (!include(i, Parts[i])) continue;
                foreach (int t in Parts[i].Triangles)
                {
                    if (!any) { b = new Bounds(Positions[t], Vector3.zero); any = true; }
                    else b.Encapsulate(Positions[t]);
                }
            }
            return b;
        }

        /// <summary>
        /// Builds a mesh from the parts that pass the filter, with one submesh per material and flat normals.
        /// The pivot is moved to <paramref name="pivot"/>. Returns the material names in submesh order.
        /// </summary>
        public Mesh BuildMesh(string meshName, System.Func<int, Part, bool> include, Vector3 pivot, out List<string> materials)
        {
            materials = new List<string>();
            var byMat = new Dictionary<string, List<int>>();
            for (int i = 0; i < Parts.Count; i++)
            {
                var p = Parts[i];
                if (!include(i, p)) continue;
                if (!byMat.TryGetValue(p.Material, out var list)) { list = new List<int>(); byMat[p.Material] = list; materials.Add(p.Material); }
                list.AddRange(p.Triangles);
            }

            var verts = new List<Vector3>();
            var subs = new List<int[]>();
            foreach (var m in materials)
            {
                var src = byMat[m];
                var tris = new int[src.Count];
                for (int i = 0; i < src.Count; i++)
                {
                    tris[i] = verts.Count;
                    verts.Add(Positions[src[i]] - pivot); // unshared vertices -> faceted normals
                }
                subs.Add(tris);
            }

            var mesh = new Mesh { name = meshName };
            if (verts.Count > 65000) mesh.indexFormat = IndexFormat.UInt32;
            mesh.SetVertices(verts);
            mesh.subMeshCount = subs.Count;
            for (int i = 0; i < subs.Count; i++) mesh.SetTriangles(subs[i], i);
            mesh.RecalculateNormals();
            mesh.RecalculateBounds();
            mesh.RecalculateTangents();
            return mesh;
        }

        public Color ColorOf(string material) => Colors.TryGetValue(material, out var c) ? c : new Color(1f, 0f, 1f);

        /// <summary>Saves (or overwrites in place, keeping references) a mesh asset.</summary>
        public static Mesh SaveMesh(Mesh mesh, string path)
        {
            var existing = AssetDatabase.LoadAssetAtPath<Mesh>(path);
            if (existing != null)
            {
                existing.Clear();
                EditorUtility.CopySerialized(mesh, existing);
                Object.DestroyImmediate(mesh);
                EditorUtility.SetDirty(existing);
                return existing;
            }
            AssetDatabase.CreateAsset(mesh, path);
            return mesh;
        }
    }
}
