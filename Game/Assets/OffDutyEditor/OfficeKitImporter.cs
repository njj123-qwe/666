using System;
using System.Collections.Generic;
using System.IO;
using OffDuty.Play;
using UnityEditor;
using UnityEditor.AssetImporters;
using UnityEngine;

namespace OffDuty.Editor
{
    // One deterministic import for both front ends' metric meshes. Bypass
    // OBJ importer unit/axis heuristics and rebuild URP colors from MTL Kd.
    [ScriptedImporter(1, "officekit")]
    public sealed class OfficeKitImporter : ScriptedImporter
    {
        private const string Art = "Assets/OffDuty/Art/";

        public override void OnImportAsset(AssetImportContext context)
        {
            const string surface = Art + "Office.mat";
            context.DependsOnArtifact(surface);
            var template = AssetDatabase.LoadAssetAtPath<Material>(surface);
            if (!template) throw new InvalidDataException("Missing URP palette material " + surface);
            var root = new GameObject("OfficeKit");
            context.AddObjectToAsset("OfficeKit", root);
            context.SetMainObject(root);
            var palette = new Dictionary<string, Material>(StringComparer.Ordinal);
            foreach (string model in File.ReadAllLines(context.assetPath))
            {
                if (string.IsNullOrWhiteSpace(model)) continue;
                if (model != Path.GetFileNameWithoutExtension(model) || model.Contains("/") || model.Contains("\\"))
                    throw new InvalidDataException("Expected a kit model name");
                string path = Art + "Models/" + model;
                context.DependsOnSourceAsset(path + ".obj");
                context.DependsOnSourceAsset(path + ".mtl");
                var source = KitMesh.Parse(File.ReadAllText(path + ".obj"), File.ReadAllText(path + ".mtl"));
                var instance = new GameObject(model, typeof(MeshFilter), typeof(MeshRenderer));
                instance.transform.SetParent(root.transform, false);

                var materials = new List<Material>();
                var triangles = new List<List<int>>();
                var positions = new List<Vector3>();
                var normals = new List<Vector3>();
                foreach (var part in source.Parts)
                {
                    if (!palette.TryGetValue(part.Material, out Material material))
                    {
                        material = new Material(template) { name = part.Material };
                        material.SetColor("_BaseColor", new Color(part.Color.X, part.Color.Y, part.Color.Z));
                        context.AddObjectToAsset("Palette/" + part.Material, material);
                        palette.Add(part.Material, material);
                    }
                    int group = materials.IndexOf(material);
                    if (group < 0)
                    {
                        group = materials.Count;
                        materials.Add(material);
                        triangles.Add(new List<int>());
                    }
                    // One vertex per triangle corner preserves the authored flat normals.
                    for (int i = 0; i < part.Indices.Length; ++i)
                    {
                        var v = source.Vertices[part.Indices[i]];
                        var n = source.Normals[part.NormalIndices[i]];
                        triangles[group].Add(positions.Count);
                        positions.Add(new Vector3(v.X, v.Y, v.Z));
                        normals.Add(new Vector3(n.X, n.Y, n.Z));
                    }
                }
                var mesh = new Mesh { name = model, subMeshCount = materials.Count };
                mesh.SetVertices(positions);
                mesh.SetNormals(normals);
                for (int i = 0; i < triangles.Count; ++i) mesh.SetTriangles(triangles[i], i);
                mesh.RecalculateBounds();
                context.AddObjectToAsset("Mesh/" + model, mesh);
                instance.GetComponent<MeshFilter>().sharedMesh = mesh;
                instance.GetComponent<MeshRenderer>().sharedMaterials = materials.ToArray();
            }
        }
    }
}
