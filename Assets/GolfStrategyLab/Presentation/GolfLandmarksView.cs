using System;
using GolfStrategyLab.Simulation.Core;
using GolfStrategyLab.Simulation.Core.Terrain;
using UnityEngine;

namespace GolfStrategyLab.Presentation
{
    /// <summary>Places the authored meshes in terrain coordinates; all display dimensions are in metres.</summary>
    [ExecuteAlways, DisallowMultipleComponent]
    public sealed class GolfLandmarksView : MonoBehaviour
    {
        [SerializeField] private ShortGameSceneContext context;
        public FlatTestTerrain Terrain => ShortGameSceneContext.RequireTerrain(context, this);
        [NonSerialized] private (double X, double Y, double Z)? currentBallCenter;
        public (double X, double Y, double Z) CurrentBallCenter =>
            currentBallCenter ?? GolfEquipmentSpecs.BallCenter(Terrain.Start);
        internal event Action BallCenterChanged;

        [SerializeField] private Transform ball;
        [SerializeField] private Transform holeDisc;
        [SerializeField] private Transform flagstick;
        [SerializeField] private Transform flag;
        [SerializeField] private Transform contactShadow;
        [SerializeField] private Transform ballMarker;
        [SerializeField] private Transform holeMarker;

        // L0 presentation choices. The thin cylinder represents the opening at its top face.
        private const float DiscTopOffset = 0.003f;
        private const float DiscThickness = 0.001f;
        private const float FlagstickHeight = 1.8f;
        private const float FlagstickDiameter = 0.018f;
        private const float FlagLength = 0.45f;
        private const float FlagHeight = 0.30f;
        private const float FlagThickness = 0.012f;

        [SerializeField, Min(1f)] private float markerDiameterPixels = 20f;
        public float MarkerDiameterPixels
        {
            get => markerDiameterPixels;
            set
            {
                if (!(value > 0f) || float.IsInfinity(value))
                    throw new ArgumentOutOfRangeException(nameof(value));
                markerDiameterPixels = value;
            }
        }
        private void OnEnable() => ApplyLayout();

        [ContextMenu("Apply Landmark Layout")]
        public void ApplyLayout()
        {
            // An author can add the component before assigning the child mesh references.
            if (ball == null || holeDisc == null || flagstick == null || flag == null ||
                ballMarker == null || holeMarker == null)
                return;

            Vector3 hole = SceneCoordinates.ToVector3(Terrain.Hole);

            ball.localScale = Vector3.one * (float)GolfEquipmentSpecs.BallDiameter;

            // The built-in cylinder is one unit across and two units tall.
            float opening = (float)GolfEquipmentSpecs.HoleDiameter;
            holeDisc.localPosition = hole + Vector3.up * (DiscTopOffset - DiscThickness / 2f);
            holeDisc.localScale = new Vector3(opening, DiscThickness / 2f, opening);
            flagstick.localPosition = hole + Vector3.up * (FlagstickHeight / 2f);
            flagstick.localScale = new Vector3(FlagstickDiameter, FlagstickHeight / 2f, FlagstickDiameter);
            flag.localPosition = hole + new Vector3(FlagLength / 2f, FlagstickHeight - FlagHeight / 2f, 0f);
            flag.localScale = new Vector3(FlagLength, FlagHeight, FlagThickness);
            SetBallCenter(CurrentBallCenter);
        }

        /// <summary>Shows a calculated ball centre in metres, including its supplied height above or below ground.</summary>
        public void SetBallCenter((double X, double Y, double Z) center)
        {
            Vector3 position = SceneCoordinates.ToVector3(center);
            ball.localPosition = position;
            if(contactShadow)
            {
                float ground=(float)Terrain.GroundHeight;
                float height=Mathf.Max(0,position.y-ground-(float)GolfEquipmentSpecs.BallRadius);
                float size=.07f+Mathf.Min(.4f,height*.13f);
                contactShadow.localPosition=new Vector3(position.x+height*.16f,ground+.0018f,position.z+height*.12f);
                contactShadow.localScale=new Vector3(size,size,1);
            }
            currentBallCenter = center;
            BallCenterChanged?.Invoke();
        }

        private Transform aimGuide;
        private Mesh aimMesh;

        internal void ShowAim((double X,double Y,double Z) ground,double heading)
        {
            if(!aimGuide)
            {
                var go=new GameObject("Aim guide",typeof(MeshFilter),typeof(MeshRenderer));
                go.hideFlags=HideFlags.DontSave;
                aimGuide=go.transform;aimGuide.SetParent(transform,false);
                var vertices=new Vector3[18];var faces=new int[36];
                for(int i=0;i<3;i++)
                {
                    float z=.32f+i*.31f,w=.048f+i*.009f;
                    int j=6*i;
                    vertices[j]=new Vector3(-w,0,z);vertices[j+1]=new Vector3(0,0,z+w*.65f);
                    vertices[j+2]=new Vector3(w,0,z);vertices[j+3]=vertices[j]+Vector3.forward*.011f;
                    vertices[j+4]=vertices[j+1]+Vector3.forward*.011f;vertices[j+5]=vertices[j+2]+Vector3.forward*.011f;
                    int[] ribbon={0,3,1,1,3,4,1,4,2,2,4,5};
                    for(int k=0;k<ribbon.Length;k++)faces[i*12+k]=j+ribbon[k];
                }
                aimMesh=new Mesh{name="Address chevrons",hideFlags=HideFlags.DontSave};
                aimMesh.vertices=vertices;aimMesh.triangles=faces;aimMesh.RecalculateNormals();aimMesh.RecalculateBounds();
                go.GetComponent<MeshFilter>().sharedMesh=aimMesh;
                var renderer=go.GetComponent<MeshRenderer>();
                renderer.sharedMaterial=ballMarker.GetComponent<MeshRenderer>().sharedMaterial;
                renderer.shadowCastingMode=UnityEngine.Rendering.ShadowCastingMode.Off;
                var tint=new MaterialPropertyBlock();
                tint.SetColor("_BaseColor",new Color(.74f,.84f,.60f));renderer.SetPropertyBlock(tint);
            }
            aimGuide.localPosition=SceneCoordinates.ToVector3(ground)+Vector3.up*.004f;
            aimGuide.localRotation=Quaternion.Euler(0,(float)(heading*180/Math.PI),0);
            aimGuide.gameObject.SetActive(true);
        }

        internal void HideAim(){if(aimGuide)aimGuide.gameObject.SetActive(false);}
        private void OnDestroy()
        {
            if(aimMesh){if(Application.isPlaying)Destroy(aimMesh);else DestroyImmediate(aimMesh);}
        }

        public void ResetBallCenter() => SetBallCenter(GolfEquipmentSpecs.BallCenter(Terrain.Start));

        public void ProjectMarkers(Camera lens, bool overhead, Rect visibleArea)
        {
            if (!ball || !holeDisc || !ballMarker || !holeMarker || lens.pixelHeight <= 0) return;
            Place(ballMarker, ball.position, true);
            Place(holeMarker, holeDisc.position, false);

            void Place(Transform marker, Vector3 anchor, bool isBall)
            {
                var uv = lens.WorldToViewportPoint(anchor);
                bool visible = uv.z >= lens.nearClipPlane && uv.z <= lens.farClipPlane &&
                    uv.x > 0 && uv.x < 1 && uv.y > 0 && uv.y < 1;
                float worldHeight = lens.orthographic ? 2 * lens.orthographicSize :
                    2 * uv.z * Mathf.Tan(lens.fieldOfView * Mathf.Deg2Rad / 2);
                float diameter = worldHeight * markerDiameterPixels / lens.pixelHeight *
                    (Mathf.Min(lens.pixelWidth, lens.pixelHeight) / 720f);
                if (isBall && GolfEquipmentSpecs.BallDiameter >= diameter * 0.65f)
                    visible = false;
                // A small halo sits just clear of the cover; the pin locator stays beside the opening.
                Vector3 position = overhead ? anchor + Vector3.up * (.008f + diameter * .53f * Mathf.Abs(lens.transform.up.y)) :
                    anchor + lens.transform.up * (diameter * .63f) - lens.transform.forward * .009f;
                if (visible)
                {
                    var centre = (Vector2)lens.WorldToViewportPoint(position);
                    float halfHeight = diameter / (2 * worldHeight);
                    var margin = new Vector2(halfHeight / lens.aspect, halfHeight);
                    visible = visibleArea.Contains(centre - margin) && visibleArea.Contains(centre + margin);
                }
                marker.gameObject.SetActive(visible);
                if (!visible) return;
                marker.SetPositionAndRotation(position, lens.transform.rotation * Quaternion.Euler(-90, 0, 0));
                marker.localScale = new Vector3(diameter, 1, diameter);
            }
        }
    }
}
