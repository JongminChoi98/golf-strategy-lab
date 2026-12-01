using GolfStrategyLab.Simulation.Core.Terrain;
using UnityEngine;

namespace GolfStrategyLab.Presentation
{
    [ExecuteAlways]
    [DisallowMultipleComponent]
    [RequireComponent(typeof(MeshFilter), typeof(MeshRenderer))]
    public sealed class TerrainMeshView : MonoBehaviour
    {
        [System.NonSerialized] private Mesh ownedMesh;

        private void OnEnable() => Rebuild();

        public void Rebuild()
        {
            if (!isActiveAndEnabled)
                return;

            Mesh previous = ownedMesh;
            ownedMesh = TerrainMeshBuilder.Build(new FlatTestTerrain());
            GetComponent<MeshFilter>().sharedMesh = ownedMesh;
            Release(previous);
        }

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
