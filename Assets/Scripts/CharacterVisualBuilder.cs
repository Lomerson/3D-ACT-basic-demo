using UnityEngine;

namespace ActionDemo
{
    /// <summary>
    /// Shared builder for the stylized crimson ("真红") character visual hierarchy,
    /// including the back cape ("披风") and its glowing numeral '1' badge for Enhanced Mode 1.
    /// </summary>
    public static class CharacterVisualBuilder
    {
        public static CharacterVisualAnimator BuildVisualHierarchy(
            ActionCharacterController controller,
            Material darkMat,
            Material crimsonMat,
            Material lightMat,
            Material visorMat,
            Material trailMat,
            Material badgeGoldMat = null)
        {
            Transform existing = controller.transform.Find("VisualRoot");
            if (existing != null)
            {
                CharacterVisualAnimator existingAnim = existing.GetComponent<CharacterVisualAnimator>();
                if (existingAnim != null)
                {
                    EnsureCapeBadgeExists(controller, badgeGoldMat);
                    return existingAnim;
                }
            }

            if (darkMat == null) darkMat = CreateRuntimeMaterial(new Color(0.14f, 0.15f, 0.19f), 0.2f, 0.45f, false);
            if (crimsonMat == null) crimsonMat = CreateRuntimeMaterial(new Color(0.85f, 0.14f, 0.22f), 0.25f, 0.55f, false);
            if (lightMat == null) lightMat = CreateRuntimeMaterial(new Color(0.94f, 0.90f, 0.88f), 0.05f, 0.35f, false);
            if (visorMat == null) visorMat = CreateRuntimeMaterial(new Color(0.20f, 0.82f, 0.98f), 0.4f, 0.8f, true);
            if (badgeGoldMat == null) badgeGoldMat = CreateRuntimeMaterial(new Color(1.0f, 0.92f, 0.36f), 0.15f, 0.85f, true);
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

            GameObject cape = CreatePart(PrimitiveType.Cube, "CrimsonScarf", scarfPivot.transform,
                new Vector3(0f, -0.36f, -0.08f), new Vector3(0.44f, 0.74f, 0.036f), crimsonMat);

            // Glowing numeral "1" & "2" emblems mounted on the back of the cape (hidden by default)
            GameObject capeBadge1 = BuildCapeNumber1Badge(cape.transform, darkMat, badgeGoldMat);
            capeBadge1.SetActive(false);

            Material badgeDragonMat = CreateRuntimeMaterial(new Color(1.0f, 0.42f, 0.96f), 0.15f, 0.9f, true);
            GameObject capeBadge2 = BuildCapeNumber2Badge(cape.transform, darkMat, badgeDragonMat);
            capeBadge2.SetActive(false);

            // Stylized pink-purple flame wings for Full Dragon Form (Enhanced 2)
            GameObject dragonWings = BuildDragonWings(visualRoot.transform, badgeDragonMat);
            dragonWings.SetActive(false);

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
            anim.capeBadge1 = capeBadge1;
            anim.capeBadge2 = capeBadge2;
            anim.dragonWingsRoot = dragonWings;
            anim.dashTrails = new[] { trailCenter, trailLeft, trailRight };

            return anim;
        }

        /// <summary>
        /// Ensures an existing VisualRoot hierarchy in the scene has the wider cape and the "1" emblem wired up.
        /// </summary>
        public static void EnsureCapeBadgeExists(ActionCharacterController controller, Material badgeGoldMat)
        {
            if (controller == null) return;
            Transform visualRoot = controller.transform.Find("VisualRoot");
            if (visualRoot == null) return;

            CharacterVisualAnimator anim = visualRoot.GetComponent<CharacterVisualAnimator>();
            Transform cape = visualRoot.Find("ScarfPivot/CrimsonScarf");
            if (cape == null) return;

            // Ensure cape is wide enough for a clear readable emblem
            if (cape.localScale.x < 0.40f)
            {
                cape.localScale = new Vector3(0.44f, 0.74f, 0.036f);
            }

            Transform badge = cape.Find("CapeBadge1");
            if (badge == null)
            {
                Material darkMat = CreateRuntimeMaterial(new Color(0.12f, 0.13f, 0.17f), 0.2f, 0.45f, false);
                if (badgeGoldMat == null)
                {
                    badgeGoldMat = CreateRuntimeMaterial(new Color(1.0f, 0.92f, 0.36f), 0.15f, 0.85f, true);
                }
                GameObject created = BuildCapeNumber1Badge(cape, darkMat, badgeGoldMat);
                created.SetActive(controller.IsEnhanced1);
                badge = created.transform;
            }

            if (anim != null && anim.capeBadge1 == null)
            {
                anim.capeBadge1 = badge.gameObject;
            }

            // Ensure CapeBadge2 ("2") and DragonWingsRoot exist for Full Dragon Form (Enhanced 2)
            Transform badge2 = cape.Find("CapeBadge2");
            if (badge2 == null)
            {
                Material darkMat2 = CreateRuntimeMaterial(new Color(0.12f, 0.10f, 0.17f), 0.2f, 0.45f, false);
                Material dragonGlowMat = CreateRuntimeMaterial(new Color(1.0f, 0.42f, 0.96f), 0.15f, 0.9f, true);
                GameObject created2 = BuildCapeNumber2Badge(cape, darkMat2, dragonGlowMat);
                created2.SetActive(controller.IsInDragonForm || controller.IsInDragonIntro3s);
                badge2 = created2.transform;
            }
            if (anim != null && anim.capeBadge2 == null)
            {
                anim.capeBadge2 = badge2.gameObject;
            }

            Transform wings = visualRoot.Find("DragonWingsRoot");
            if (wings == null)
            {
                Material wingMat = CreateRuntimeMaterial(new Color(1.0f, 0.36f, 0.92f), 0.1f, 0.9f, true);
                GameObject createdWings = BuildDragonWings(visualRoot, wingMat);
                createdWings.SetActive(controller.IsInDragonForm || controller.IsInDragonIntro3s);
                wings = createdWings.transform;
            }
            if (anim != null && anim.dragonWingsRoot == null)
            {
                anim.dragonWingsRoot = wings.gameObject;
            }
        }

        /// <summary>
        /// Builds a crisp glowing numeral "2" emblem on the back of the cape for Full Dragon Form (Enhanced 2).
        /// Viewed from behind (-Z -> +Z): -X is left, +X is right, +Y is up.
        /// </summary>
        private static GameObject BuildCapeNumber2Badge(Transform capeTransform, Material darkPlateMat, Material glowDigitMat)
        {
            GameObject badgeRoot = new GameObject("CapeBadge2");
            badgeRoot.transform.SetParent(capeTransform, false);
            badgeRoot.transform.localPosition = new Vector3(0f, 0.04f, -0.56f);

            Vector3 cs = capeTransform.localScale;
            badgeRoot.transform.localScale = new Vector3(
                1f / Mathf.Max(0.01f, cs.x),
                1f / Mathf.Max(0.01f, cs.y),
                1f / Mathf.Max(0.01f, cs.z));

            CreatePart(PrimitiveType.Cube, "BadgePlate2", badgeRoot.transform,
                Vector3.zero, new Vector3(0.26f, 0.38f, 0.008f), darkPlateMat);

            // Numeral "2" segments (top bar, upper-right vertical, middle bar, lower-left vertical, bottom bar)
            CreatePart(PrimitiveType.Cube, "Digit2_Top", badgeRoot.transform,
                new Vector3(0f, 0.115f, -0.008f), new Vector3(0.165f, 0.042f, 0.012f), glowDigitMat);
            CreatePart(PrimitiveType.Cube, "Digit2_UpperRight", badgeRoot.transform,
                new Vector3(0.062f, 0.060f, -0.008f), new Vector3(0.042f, 0.115f, 0.012f), glowDigitMat);
            CreatePart(PrimitiveType.Cube, "Digit2_Mid", badgeRoot.transform,
                new Vector3(0f, 0.002f, -0.008f), new Vector3(0.165f, 0.042f, 0.012f), glowDigitMat);
            CreatePart(PrimitiveType.Cube, "Digit2_LowerLeft", badgeRoot.transform,
                new Vector3(-0.062f, -0.056f, -0.008f), new Vector3(0.042f, 0.115f, 0.012f), glowDigitMat);
            CreatePart(PrimitiveType.Cube, "Digit2_Bottom", badgeRoot.transform,
                new Vector3(0f, -0.115f, -0.008f), new Vector3(0.165f, 0.042f, 0.012f), glowDigitMat);

            return badgeRoot;
        }

        private static GameObject BuildDragonWings(Transform visualRoot, Material flameWingMat)
        {
            GameObject wingsRoot = new GameObject("DragonWingsRoot");
            wingsRoot.transform.SetParent(visualRoot, false);
            wingsRoot.transform.localPosition = new Vector3(0f, 1.32f, -0.16f);

            // Left & right stylized swept flame wings
            GameObject leftWing = CreatePart(PrimitiveType.Cube, "LeftFlameWing", wingsRoot.transform,
                new Vector3(-0.56f, 0.24f, -0.18f), new Vector3(0.95f, 0.26f, 0.04f), flameWingMat);
            leftWing.transform.localRotation = Quaternion.Euler(14f, 26f, -24f);

            GameObject leftWingTip = CreatePart(PrimitiveType.Cube, "LeftFlameWingTip", wingsRoot.transform,
                new Vector3(-0.78f, -0.04f, -0.24f), new Vector3(0.68f, 0.14f, 0.03f), flameWingMat);
            leftWingTip.transform.localRotation = Quaternion.Euler(10f, 30f, -8f);

            GameObject rightWing = CreatePart(PrimitiveType.Cube, "RightFlameWing", wingsRoot.transform,
                new Vector3(0.56f, 0.24f, -0.18f), new Vector3(0.95f, 0.26f, 0.04f), flameWingMat);
            rightWing.transform.localRotation = Quaternion.Euler(14f, -26f, 24f);

            GameObject rightWingTip = CreatePart(PrimitiveType.Cube, "RightFlameWingTip", wingsRoot.transform,
                new Vector3(0.78f, -0.04f, -0.24f), new Vector3(0.68f, 0.14f, 0.03f), flameWingMat);
            rightWingTip.transform.localRotation = Quaternion.Euler(10f, -30f, 8f);

            return wingsRoot;
        }

        /// <summary>
        /// Builds a crisp, high-contrast glowing numeral "1" emblem on the back surface of the cape.
        /// Uses unscaled world-proportioned root so parent cape non-uniform scale never distorts the digit.
        /// </summary>
        private static GameObject BuildCapeNumber1Badge(Transform capeTransform, Material darkPlateMat, Material goldDigitMat)
        {
            GameObject badgeRoot = new GameObject("CapeBadge1");
            badgeRoot.transform.SetParent(capeTransform, false);
            // Position slightly behind the back face of CrimsonScarf (-Z faces the third-person camera behind character)
            badgeRoot.transform.localPosition = new Vector3(0f, 0.04f, -0.56f);

            // Counteract non-uniform scale of CrimsonScarf (0.44, 0.74, 0.036) so digit proportions & diagonal angles are exact 1:1
            Vector3 cs = capeTransform.localScale;
            badgeRoot.transform.localScale = new Vector3(
                1f / Mathf.Max(0.01f, cs.x),
                1f / Mathf.Max(0.01f, cs.y),
                1f / Mathf.Max(0.01f, cs.z));

            // Subtle dark emblem crest plate for sharp contrast against the crimson cape
            CreatePart(PrimitiveType.Cube, "BadgePlate", badgeRoot.transform,
                new Vector3(0f, 0f, 0f), new Vector3(0.24f, 0.38f, 0.008f), darkPlateMat);

            // Numeral "1":
            // Viewed from behind (-Z looking toward +Z): -X is viewer's left, +X is viewer's right, +Y is up.
            // 1) Main vertical stem
            CreatePart(PrimitiveType.Cube, "Digit1_Stem", badgeRoot.transform,
                new Vector3(0.012f, 0.005f, -0.008f), new Vector3(0.052f, 0.26f, 0.012f), goldDigitMat);

            // 2) Top-left diagonal beak pointing from (-X, +Y) up-right to the stem top
            GameObject topBeak = CreatePart(PrimitiveType.Cube, "Digit1_TopSerif", badgeRoot.transform,
                new Vector3(-0.026f, 0.092f, -0.008f), new Vector3(0.044f, 0.105f, 0.012f), goldDigitMat);
            topBeak.transform.localRotation = Quaternion.Euler(0f, 0f, -42f);

            // 3) Bottom horizontal base serif
            CreatePart(PrimitiveType.Cube, "Digit1_Base", badgeRoot.transform,
                new Vector3(0.008f, -0.115f, -0.008f), new Vector3(0.155f, 0.044f, 0.012f), goldDigitMat);

            return badgeRoot;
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
