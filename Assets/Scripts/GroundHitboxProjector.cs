using UnityEngine;

namespace ActionDemo
{
    /// <summary>
    /// Renders the 2D ground-plane rectangular projection of a 3D cuboid melee hitbox
    /// using an unlit vertex-colored quad with exact alpha blending (e.g. 70% opacity bright blue or red),
    /// and provides exact 3D OBB / 2D swept-segment geometry checks.
    /// </summary>
    public class GroundHitboxProjector : MonoBehaviour
    {
        private MeshFilter _meshFilter;
        private MeshRenderer _meshRenderer;
        private Mesh _quadMesh;
        private Material _mat;
        private readonly Color[] _vertexColors = new Color[4];

        public static GroundHitboxProjector Create(string name, Transform parent = null)
        {
            GameObject go = new GameObject(name);
            if (parent != null)
            {
                go.transform.SetParent(parent, false);
            }
            GroundHitboxProjector proj = go.AddComponent<GroundHitboxProjector>();
            proj.InitializeMesh();
            go.SetActive(false);
            return proj;
        }

        private void Awake()
        {
            InitializeMesh();
        }

        private void InitializeMesh()
        {
            if (_quadMesh != null) return;

            _meshFilter = GetComponent<MeshFilter>();
            if (_meshFilter == null) _meshFilter = gameObject.AddComponent<MeshFilter>();

            _meshRenderer = GetComponent<MeshRenderer>();
            if (_meshRenderer == null) _meshRenderer = gameObject.AddComponent<MeshRenderer>();

            // Unit horizontal quad in XZ plane: X in [-0.5, 0.5], Z in [-0.5, 0.5], normal +Y
            _quadMesh = new Mesh { name = "GroundHitboxQuad" };
            _quadMesh.vertices = new[]
            {
                new Vector3(-0.5f, 0f, -0.5f),
                new Vector3(-0.5f, 0f,  0.5f),
                new Vector3( 0.5f, 0f,  0.5f),
                new Vector3( 0.5f, 0f, -0.5f)
            };
            _quadMesh.uv = new[]
            {
                new Vector2(0f, 0f),
                new Vector2(0f, 1f),
                new Vector2(1f, 1f),
                new Vector2(1f, 0f)
            };
            _quadMesh.normals = new[]
            {
                Vector3.up, Vector3.up, Vector3.up, Vector3.up
            };
            _quadMesh.triangles = new[] { 0, 1, 2, 0, 2, 3 };

            for (int i = 0; i < 4; i++)
            {
                _vertexColors[i] = new Color(1f, 1f, 1f, 0.70f);
            }
            _quadMesh.colors = _vertexColors;
            _meshFilter.sharedMesh = _quadMesh;

            Shader shader = Shader.Find("Sprites/Default");
            if (shader == null) shader = Shader.Find("Unlit/Transparent");
            if (shader == null) shader = Shader.Find("Standard");

            _mat = new Material(shader)
            {
                mainTexture = Texture2D.whiteTexture,
                color = Color.white,
                renderQueue = 3000
            };

            _meshRenderer.sharedMaterial = _mat;
            _meshRenderer.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            _meshRenderer.receiveShadows = false;
        }

        /// <summary>
        /// Displays the ground projection rectangle of a front-facing 3D cuboid hitbox.
        /// </summary>
        public void Show(Vector3 originPos, Vector3 planarForward, float forwardStartOffset, float width, float length, Color color, float groundY = 0.015f)
        {
            InitializeMesh();

            planarForward.y = 0f;
            if (planarForward.sqrMagnitude < 0.0001f) planarForward = Vector3.forward;
            planarForward.Normalize();

            Vector3 boxCenterXZ = originPos + planarForward * (forwardStartOffset + length * 0.5f);
            transform.position = new Vector3(boxCenterXZ.x, groundY, boxCenterXZ.z);
            transform.rotation = Quaternion.LookRotation(planarForward, Vector3.up);
            transform.localScale = new Vector3(width, 1f, length);

            for (int i = 0; i < 4; i++)
            {
                _vertexColors[i] = color;
            }
            _quadMesh.colors = _vertexColors;

            if (!gameObject.activeSelf)
            {
                gameObject.SetActive(true);
            }
        }

        public void Hide()
        {
            if (gameObject.activeSelf)
            {
                gameObject.SetActive(false);
            }
        }

        private void OnDestroy()
        {
            if (_quadMesh != null) Destroy(_quadMesh);
            if (_mat != null) Destroy(_mat);
        }

        /// <summary>
        /// Exact 3D overlap check between an oriented cuboid hitbox (bottom at boxBaseY, height = boxHeight)
        /// and a vertical cylinder target (e.g. CharacterController or Enemy body).
        /// </summary>
        public static bool CuboidOverlapsVerticalCylinder(
            Vector3 attackerOrigin,
            Vector3 attackerPlanarForward,
            float forwardStartOffset,
            float boxWidth,
            float boxLength,
            float boxBaseY,
            float boxHeight,
            Vector3 targetBasePos,
            float targetRadius,
            float targetHeight)
        {
            // 1. Vertical interval overlap: [boxBaseY, boxBaseY + boxHeight] vs [targetBasePos.y, targetBasePos.y + targetHeight]
            float boxTopY = boxBaseY + boxHeight;
            float targetTopY = targetBasePos.y + targetHeight;
            if (targetBasePos.y > boxTopY || targetTopY < boxBaseY)
            {
                return false;
            }

            // 2. Transform target XZ into cuboid's local XZ axes
            attackerPlanarForward.y = 0f;
            if (attackerPlanarForward.sqrMagnitude < 0.0001f) attackerPlanarForward = Vector3.forward;
            attackerPlanarForward.Normalize();
            Vector3 attackerRight = new Vector3(attackerPlanarForward.z, 0f, -attackerPlanarForward.x);

            Vector3 delta = targetBasePos - attackerOrigin;
            delta.y = 0f;

            float localX = Vector3.Dot(delta, attackerRight);
            float localZ = Vector3.Dot(delta, attackerPlanarForward);

            float halfW = boxWidth * 0.5f;
            float zMin = forwardStartOffset;
            float zMax = forwardStartOffset + boxLength;

            // Closest point on rectangle [-halfW, halfW] x [zMin, zMax] to circle center (localX, localZ)
            float closestX = Mathf.Clamp(localX, -halfW, halfW);
            float closestZ = Mathf.Clamp(localZ, zMin, zMax);

            float dx = localX - closestX;
            float dz = localZ - closestZ;
            return (dx * dx + dz * dz) <= (targetRadius * targetRadius);
        }

        /// <summary>
        /// Checks whether a dash starting at dashStart and moving along dashDir for dashDist
        /// either starts inside OR enters/passes through the oriented XZ hitbox (expanded by targetRadius).
        /// Used for Perfect Dodge ("极限闪避") spatial detection.
        /// </summary>
        public static bool SweptCircleIntersectsBoxXZ(
            Vector3 attackerOrigin,
            Vector3 attackerPlanarForward,
            float forwardStartOffset,
            float boxWidth,
            float boxLength,
            Vector3 dashStart,
            Vector3 dashDir,
            float dashDist,
            float targetRadius)
        {
            attackerPlanarForward.y = 0f;
            if (attackerPlanarForward.sqrMagnitude < 0.0001f) attackerPlanarForward = Vector3.forward;
            attackerPlanarForward.Normalize();
            Vector3 attackerRight = new Vector3(attackerPlanarForward.z, 0f, -attackerPlanarForward.x);

            Vector3 startRel = dashStart - attackerOrigin;
            startRel.y = 0f;
            Vector2 p0 = new Vector2(Vector3.Dot(startRel, attackerRight), Vector3.Dot(startRel, attackerPlanarForward));

            Vector3 endWorld = dashStart + dashDir.normalized * dashDist;
            Vector3 endRel = endWorld - attackerOrigin;
            endRel.y = 0f;
            Vector2 p1 = new Vector2(Vector3.Dot(endRel, attackerRight), Vector3.Dot(endRel, attackerPlanarForward));

            // Expand rectangle bounds by targetRadius (Minkowski sum approximation with exact corner safety)
            float xMin = -boxWidth * 0.5f - targetRadius;
            float xMax = boxWidth * 0.5f + targetRadius;
            float zMin = forwardStartOffset - targetRadius;
            float zMax = forwardStartOffset + boxLength + targetRadius;

            // Slab / Liang-Barsky segment-AABB intersection for s in [0, 1]
            Vector2 d = p1 - p0;
            float tMin = 0f;
            float tMax = 1f;

            if (!ClipAxis(p0.x, d.x, xMin, xMax, ref tMin, ref tMax)) return false;
            if (!ClipAxis(p0.y, d.y, zMin, zMax, ref tMin, ref tMax)) return false;

            return tMax >= tMin;
        }

        private static bool ClipAxis(float p, float delta, float minBound, float maxBound, ref float tMin, ref float tMax)
        {
            if (Mathf.Abs(delta) < 1e-6f)
            {
                return p >= minBound && p <= maxBound;
            }

            float inv = 1f / delta;
            float t1 = (minBound - p) * inv;
            float t2 = (maxBound - p) * inv;
            if (t1 > t2)
            {
                float tmp = t1;
                t1 = t2;
                t2 = tmp;
            }

            if (t1 > tMin) tMin = t1;
            if (t2 < tMax) tMax = t2;
            return tMax >= tMin;
        }
    }
}
