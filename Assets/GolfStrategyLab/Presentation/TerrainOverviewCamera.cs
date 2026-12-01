using GolfStrategyLab.Simulation.Core.Terrain;
using UnityEngine;
using UnityEngine.Rendering;

namespace GolfStrategyLab.Presentation
{
    [ExecuteAlways, DisallowMultipleComponent, RequireComponent(typeof(Camera))]
    public sealed class TerrainOverviewCamera : MonoBehaviour
    {
        private const float FramingMargin = 1.05f;
        private readonly FlatTestTerrain terrain = new FlatTestTerrain();
        private Camera overview;

        private void OnEnable()
        {
            overview = GetComponent<Camera>();
            Fit();
            RenderPipelineManager.beginCameraRendering += BeforeCameraRendering;
        }

        private void OnDisable()
        {
            RenderPipelineManager.beginCameraRendering -= BeforeCameraRendering;
            if (overview != null)
                overview.ResetAspect();
        }

        public void Fit()
        {
            if (overview == null)
                overview = GetComponent<Camera>();

            var bounds = terrain.Bounds;
            var centre = new Vector3((float)((bounds.MinX + bounds.MaxX) / 2),
                (float)(terrain.GroundHeight + bounds.MaxZ - bounds.MinZ),
                (float)((bounds.MinZ + bounds.MaxZ) / 2));
            transform.SetPositionAndRotation(centre, Quaternion.Euler(90f, 0f, 0f));
            overview.orthographic = true;
            FitViewport();
        }

        private void BeforeCameraRendering(ScriptableRenderContext context, Camera camera)
        {
            if (camera == overview)
                FitViewport();
        }

        private void FitViewport()
        {
            int width = overview.pixelWidth;
            int height = overview.pixelHeight;
            if (width <= 0 || height <= 0)
                return;

            float aspect = (float)width / height;
            var bounds = terrain.Bounds;
            float halfWidth = (float)((bounds.MaxX - bounds.MinX) / 2);
            float halfLength = (float)((bounds.MaxZ - bounds.MinZ) / 2);
            float size = FramingMargin * Mathf.Max(halfLength, halfWidth / aspect);
            if (overview.aspect != aspect)
                overview.aspect = aspect;
            if (overview.orthographicSize != size)
                overview.orthographicSize = size;
        }
    }
}
