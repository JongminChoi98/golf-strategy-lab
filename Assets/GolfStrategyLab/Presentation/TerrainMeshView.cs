using GolfStrategyLab.Simulation.Core.Terrain;
using UnityEngine;

namespace GolfStrategyLab.Presentation
{
    [ExecuteAlways]
    [DisallowMultipleComponent]
    [RequireComponent(typeof(MeshFilter), typeof(MeshRenderer))]
    public sealed class TerrainMeshView : MonoBehaviour
    {
        [SerializeField] private ShortGameSceneContext context;
        public FlatTestTerrain Terrain => ShortGameSceneContext.RequireTerrain(context, this);
        [System.NonSerialized] private Mesh ownedMesh;

        private void OnEnable() => Rebuild();

        public void Rebuild()
        {
            if (!isActiveAndEnabled)
                return;

            Mesh previous = ownedMesh;
            ownedMesh = TerrainMeshBuilder.Build(Terrain);
            GetComponent<MeshFilter>().sharedMesh = ownedMesh;
            var terrain = Terrain;
            var properties = new MaterialPropertyBlock();
            properties.SetVector("_GreenEllipse", new Vector4((float)terrain.GreenCenter.X, (float)terrain.GreenCenter.Z,
                (float)terrain.GreenRadiusX, (float)terrain.GreenRadiusZ));
            properties.SetVector("_FairwayRect", RectVector(terrain.FairwayBounds));
            properties.SetVector("_BareRect", terrain.IncludesBareGround ? RectVector(terrain.BareGroundBounds) :
                new Vector4(1,1,-1,-1));
            GetComponent<MeshRenderer>().SetPropertyBlock(properties);
            Release(previous);
        }

        private static Vector4 RectVector(TerrainBounds b) =>
            new Vector4((float)b.MinX, (float)b.MinZ, (float)b.MaxX, (float)b.MaxZ);

        private void OnDisable()
        {
            if (ownedMesh == null)
                return;

            if (TryGetComponent<MeshFilter>(out var filter) && filter.sharedMesh == ownedMesh)
                filter.sharedMesh = null;
            Release(ownedMesh);
            ownedMesh = null;
        }

        private void Release(Mesh mesh)
        {
            if (mesh == null)
                return;

            if (Application.IsPlaying(gameObject))
                Destroy(mesh);
            else
                DestroyImmediate(mesh);
        }
    }
}
