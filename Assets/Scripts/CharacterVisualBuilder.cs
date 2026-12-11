using UnityEngine;

namespace ActionDemo
{
    /// <summary>
    /// Shared builder for the stylized crimson ("真红") character visual hierarchy,
    /// including the back cape ("披风") and dash trails.
    /// </summary>
    public static class CharacterVisualBuilder
    {
        public static CharacterVisualAnimator BuildVisualHierarchy(
            ActionCharacterController controller,
            Material darkMat,
            Material crimsonMat,
            Material lightMat,
            Material visorMat,
            Material trailMat)
        {
            Transform existing = controller.transform.Find("VisualRoot");
            if (existing != null)
            {
                CharacterVisualAnimator existingAnim = existing.GetComponent<CharacterVisualAnimator>();
                if (existingAnim != null)
                {
                    return existingAnim;
                }
            }

            if (darkMat == null) darkMat = CreateRuntimeMaterial(new Color(0.14f, 0.15f, 0.19f), 0.2f, 0.45f, false);
            if (crimsonMat == null) crimsonMat = CreateRuntimeMaterial(new Color(0.85f, 0.14f, 0.22f), 0.25f, 0.55f, false);
            if (lightMat == null) lightMat = CreateRuntimeMaterial(new Color(0.94f, 0.90f, 0.88f), 0.05f, 0.35f, false);
            if (visorMat == null) visorMat = CreateRuntimeMaterial(new Color(0.20f, 0.82f, 0.98f), 0.4f, 0.8f, true);
            if (trailMat == null)
            {
                Shader trailShader = Shader.Find("Sprites/Default");
                if (trailShader == null) trailShader = Shader.Find("Standard");
                trailMat = new Material(trailShader);
            }

            GameObject visualRoot = new GameObject("VisualRoot");
            visualRoot.transform.SetParent(controller.transform, false);
            visualRoot.transform.localPosition = Vector3.zero;

            // Torso & crimson chest accent
            GameObject torso = CreatePart(PrimitiveType.Capsule, "Torso", visualRoot.transform,
                new Vector3(0f, 1.04f, 0f), new Vector3(0.42f, 0.34f, 0.26f), darkMat);

            CreatePart(PrimitiveType.Cube, "ChestTrim", torso.transform,
                new Vector3(0f, 0.12f, 0.42f), new Vector3(0.55f, 0.55f, 0.35f), crimsonMat);

            // Head & glowing directional visor
            GameObject head = CreatePart(PrimitiveType.Sphere, "Head", visualRoot.transform,
                new Vector3(0f, 1.54f, 0f), new Vector3(0.32f, 0.34f, 0.32f), lightMat);

            CreatePart(PrimitiveType.Cube, "FrontVisor", head.transform,
                new Vector3(0f, 0.04f, 0.42f), new Vector3(0.68f, 0.22f, 0.32f), visorMat);

            // Flowing crimson back cape ("披风")
            GameObject scarfPivot = new GameObject("ScarfPivot");
            scarfPivot.transform.SetParent(visualRoot.transform, false);
            scarfPivot.transform.localPosition = new Vector3(0f, 1.36f, -0.11f);

            CreatePart(PrimitiveType.Cube, "CrimsonScarf", scarfPivot.transform,
                new Vector3(0f, -0.36f, -0.08f), new Vector3(0.44f, 0.74f, 0.036f), crimsonMat);

            // Arms
            GameObject leftArmPivot = new GameObject("LeftArmPivot");
            leftArmPivot.transform.SetParent(visualRoot.transform, false);
            leftArmPivot.transform.localPosition = new Vector3(-0.28f, 1.28f, 0f);
            GameObject leftArm = CreatePart(PrimitiveType.Capsule, "LeftArm", leftArmPivot.transform,
                new Vector3(0f, -0.24f, 0f), new Vector3(0.13f, 0.24f, 0.13f), darkMat);

            GameObject rightArmPivot = new GameObject("RightArmPivot");
            rightArmPivot.transform.SetParent(visualRoot.transform, false);
            rightArmPivot.transform.localPosition = new Vector3(0.28f, 1.28f, 0f);
            GameObject rightArm = CreatePart(PrimitiveType.Capsule, "RightArm", rightArmPivot.transform,
                new Vector3(0f, -0.24f, 0f), new Vector3(0.13f, 0.24f, 0.13f), darkMat);

            // Legs
            GameObject leftLegPivot = new GameObject("LeftLegPivot");
            leftLegPivot.transform.SetParent(visualRoot.transform, false);
            leftLegPivot.transform.localPosition = new Vector3(-0.12f, 0.72f, 0f);
            CreatePart(PrimitiveType.Capsule, "LeftLeg", leftLegPivot.transform,
                new Vector3(0f, -0.35f, 0f), new Vector3(0.15f, 0.36f, 0.15f), darkMat);

            GameObject rightLegPivot = new GameObject("RightLegPivot");
            rightLegPivot.transform.SetParent(visualRoot.transform, false);
            rightLegPivot.transform.localPosition = new Vector3(0.12f, 0.72f, 0f);
            CreatePart(PrimitiveType.Capsule, "RightLeg", rightLegPivot.transform,
                new Vector3(0f, -0.35f, 0f), new Vector3(0.15f, 0.36f, 0.15f), darkMat);

            // Dash trails
            TrailRenderer trailCenter = CreateDashTrail("DashTrailCenter", scarfPivot.transform, new Vector3(0f, -0.15f, -0.05f), 0.34f, trailMat);
            TrailRenderer trailLeft = CreateDashTrail("DashTrailLeft", leftArm.transform, Vector3.zero, 0.14f, trailMat);
            TrailRenderer trailRight = CreateDashTrail("DashTrailRight", rightArm.transform, Vector3.zero, 0.14f, trailMat);

            CharacterVisualAnimator anim = visualRoot.AddComponent<CharacterVisualAnimator>();
            anim.controller = controller;
            anim.visualRoot = visualRoot.transform;
            anim.torso = torso.transform;
            anim.head = head.transform;
            anim.leftArmPivot = leftArmPivot.transform;
            anim.rightArmPivot = rightArmPivot.transform;
            anim.leftLegPivot = leftLegPivot.transform;
            anim.rightLegPivot = rightLegPivot.transform;
            anim.scarfPivot = scarfPivot.transform;
            anim.dashTrails = new[] { trailCenter, trailLeft, trailRight };

            return anim;
        }

        public static Texture2D GenerateCheckerGridTexture()
        {
            const int size = 256;
            Texture2D tex = new Texture2D(size, size, TextureFormat.RGBA32, true)
            {
                wrapMode = TextureWrapMode.Repeat,
                filterMode = FilterMode.Trilinear,
                anisoLevel = 8
            };

            Color baseA = new Color(0.82f, 0.84f, 0.88f, 1f);
            Color baseB = new Color(0.76f, 0.79f, 0.84f, 1f);
            Color minorLine = new Color(0.67f, 0.70f, 0.76f, 1f);
            Color majorLine = new Color(0.52f, 0.56f, 0.64f, 1f);

            int half = size / 2;
            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    bool quad = ((x / half) + (y / half)) % 2 == 0;
                    Color c = quad ? baseA : baseB;

                    if (x < 3 || y < 3 || x >= size - 1 || y >= size - 1)
                    {
                        c = majorLine;
                    }
                    else if (Mathf.Abs(x - half) <= 1 || Mathf.Abs(y - half) <= 1)
                    {
                        c = minorLine;
                    }

                    tex.SetPixel(x, y, c);
                }
            }
            tex.Apply();
            return tex;
        }

        public static void EnsureRuntimeArenaFloorStyle(float arenaSize = 120f)
        {
            GameObject floor = GameObject.Find("SquareFloor");
            if (floor == null) return;

            MeshRenderer mr = floor.GetComponent<MeshRenderer>();
            if (mr != null && (mr.sharedMaterial == null || mr.sharedMaterial.mainTexture == null))
            {
                Material mat = CreateRuntimeMaterial(Color.white, 0.05f, 0.25f, false);
                mat.mainTexture = GenerateCheckerGridTexture();
                mat.mainTextureScale = new Vector2(arenaSize / 4f, arenaSize / 4f);
                mr.sharedMaterial = mat;
            }
        }

        public static Material CreateRuntimeMaterial(Color albedo, float metallic, float smoothness, bool emissive)
        {
            Shader std = Shader.Find("Standard");
            Material mat = new Material(std);
            mat.color = albedo;
            mat.SetFloat("_Metallic", metallic);
            mat.SetFloat("_Glossiness", smoothness);
            if (emissive)
            {
                mat.EnableKeyword("_EMISSION");
                mat.SetColor("_EmissionColor", albedo * 0.85f);
            }
            return mat;
        }

        private static GameObject CreatePart(PrimitiveType type, string name, Transform parent, Vector3 localPos, Vector3 localScale, Material mat)
        {
            GameObject go = GameObject.CreatePrimitive(type);
            go.name = name;
            go.transform.SetParent(parent, false);
            go.transform.localPosition = localPos;
            go.transform.localScale = localScale;
            go.GetComponent<MeshRenderer>().sharedMaterial = mat;

            Collider col = go.GetComponent<Collider>();
            if (col != null)
            {
                if (Application.isPlaying)
                    Object.Destroy(col);
                else
                    Object.DestroyImmediate(col);
            }
            return go;
        }

        private static TrailRenderer CreateDashTrail(string name, Transform parent, Vector3 localPos, float startWidth, Material mat)
        {
            GameObject go = new GameObject(name);
            go.transform.SetParent(parent, false);
            go.transform.localPosition = localPos;

            TrailRenderer tr = go.AddComponent<TrailRenderer>();
            tr.time = 0.22f;
            tr.startWidth = startWidth;
            tr.endWidth = 0.0f;
            tr.minVertexDistance = 0.04f;
            tr.sharedMaterial = mat;
            tr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            tr.receiveShadows = false;
            tr.emitting = false;

            Gradient grad = new Gradient();
            grad.SetKeys(
                new[]
                {
                    new GradientColorKey(new Color(1f, 0.25f, 0.35f), 0f),
                    new GradientColorKey(new Color(0.85f, 0.1f, 0.25f), 1f)
                },
                new[]
                {
                    new GradientAlphaKey(0.85f, 0f),
                    new GradientAlphaKey(0.0f, 1f)
                });
            tr.colorGradient = grad;

            return tr;
        }
    }
}
