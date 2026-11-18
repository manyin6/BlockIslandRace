using System.Collections.Generic;
using BlockIslandRace.Core;
using UnityEngine;
using UnityEngine.Rendering;

namespace BlockIslandRace
{
    internal static class MeshUtil
    {
        internal static Mesh ToMesh(MeshData md, string name)
        {
            var mesh = new Mesh { name = name };
            if (md.Verts.Count > 65000) mesh.indexFormat = IndexFormat.UInt32;
            var v = new List<Vector3>(md.Verts.Count);
            foreach (var p in md.Verts) v.Add(new Vector3(p.x, p.y, p.z));
            var uv = new List<Vector2>(md.Uvs.Count);
            foreach (var p in md.Uvs) uv.Add(new Vector2(p.x, p.y));
            mesh.SetVertices(v);
            mesh.SetUVs(0, uv);
            mesh.subMeshCount = md.TriLists.Count;
            for (int i = 0; i < md.TriLists.Count; i++) mesh.SetTriangles(md.TriLists[i], i, false);
            mesh.RecalculateNormals();
            mesh.RecalculateBounds();
            return mesh;
        }

        /// <summary>纯视觉物体：没有碰撞体，不影响赛车物理和游戏射线检测。</summary>
        internal static GameObject Spawn(string name, MeshData md, Transform parent, int layer, bool castShadows)
        {
            if (md == null || md.Verts.Count == 0) return null;
            var mats = BlockMats.Get(md.TexOrder);
            foreach (var m in mats) if (m == null) return null;
            var go = new GameObject(name) { layer = layer };
            if (parent != null) go.transform.SetParent(parent, false);
            go.AddComponent<MeshFilter>().sharedMesh = ToMesh(md, name);
            var r = go.AddComponent<MeshRenderer>();
            r.sharedMaterials = mats;
            r.shadowCastingMode = castShadows ? ShadowCastingMode.On : ShadowCastingMode.Off;
            r.receiveShadows = true;
            r.lightProbeUsage = LightProbeUsage.Off;
            r.reflectionProbeUsage = ReflectionProbeUsage.Off;
            return go;
        }
    }
}
