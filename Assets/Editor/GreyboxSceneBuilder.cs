using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace KurirKepulauan.Editor
{
    /// <summary>
    /// Editor utility untuk membangun prototipe greybox (Airship, Player, dan dua pulau uji coba)
    /// di scene aktif sesuai struktur folder Antigravity.
    /// </summary>
    public static class GreyboxSceneBuilder
    {
        private const string MaterialsFolder = "Assets/Art/Materials";

        [MenuItem("Tools/Build Greybox Prototype")]
        public static void BuildGreyboxPrototype()
        {
            EnsureMaterialsFolderExists();

            Material deckMaterial = GetOrCreateMaterial("Mat_Airship_Deck", new Color(0.55f, 0.42f, 0.30f));
            Material railingMaterial = GetOrCreateMaterial("Mat_Airship_Railing", new Color(0.38f, 0.28f, 0.20f));
            Material playerMaterial = GetOrCreateMaterial("Mat_Player_Greybox", new Color(0.25f, 0.65f, 0.90f));
            Material islandAMaterial = GetOrCreateMaterial("Mat_Island_A", new Color(0.42f, 0.78f, 0.48f));
            Material islandBMaterial = GetOrCreateMaterial("Mat_Island_B", new Color(0.92f, 0.62f, 0.36f));

            AssetDatabase.SaveAssets();

            Undo.IncrementCurrentGroup();
            Undo.SetCurrentGroupName("Build Greybox Prototype");
            int undoGroup = Undo.GetCurrentGroup();

            GameObject airship = CreateAirship(deckMaterial, railingMaterial);
            CreatePlayer(playerMaterial);
            CreateIsland("Island_A", new Vector3(-35f, 8f, 60f), islandAMaterial);
            CreateIsland("Island_B", new Vector3(45f, 12f, 140f), islandBMaterial);

            Undo.CollapseUndoOperations(undoGroup);

            EditorSceneManager.MarkSceneDirty(EditorSceneManager.GetActiveScene());
            Selection.activeGameObject = airship;

            Debug.Log("[GreyboxSceneBuilder] Prototipe greybox berhasil dibuat di scene aktif.");
        }

        private static GameObject CreateAirship(Material deckMaterial, Material railingMaterial)
        {
            DestroyExistingIfPresent("Airship");

            var airship = new GameObject("Airship");
            Undo.RegisterCreatedObjectUndo(airship, "Create Airship");
            airship.transform.position = new Vector3(0f, 10f, 0f);
            airship.transform.rotation = Quaternion.identity;

            Rigidbody rb = airship.AddComponent<Rigidbody>();
            rb.useGravity = false;
#if UNITY_6000_0_OR_NEWER
            rb.linearDamping = 1.5f;
            rb.angularDamping = 3f;
#else
            rb.drag = 1.5f;
            rb.angularDrag = 3f;
#endif
            rb.constraints = RigidbodyConstraints.FreezeRotationX | RigidbodyConstraints.FreezeRotationZ;

            // Deck ukuran (6, 0.3, 10)
            GameObject deck = CreatePrimitiveChild(
                "Deck",
                PrimitiveType.Cube,
                airship.transform,
                Vector3.zero,
                new Vector3(6f, 0.3f, 10f),
                deckMaterial
            );
            deck.transform.localRotation = Quaternion.identity;

            // 4 pagar pinggir tipis di atas tepi deck (top deck = +0.15, tinggi pagar = 0.8 -> center Y = 0.55)
            const float railHeight = 0.8f;
            const float railThickness = 0.15f;
            const float railCenterY = 0.15f + (railHeight * 0.5f);

            CreatePrimitiveChild(
                "Railing_Front",
                PrimitiveType.Cube,
                airship.transform,
                new Vector3(0f, railCenterY, 5f - (railThickness * 0.5f)),
                new Vector3(6f, railHeight, railThickness),
                railingMaterial
            );

            CreatePrimitiveChild(
                "Railing_Back",
                PrimitiveType.Cube,
                airship.transform,
                new Vector3(0f, railCenterY, -5f + (railThickness * 0.5f)),
                new Vector3(6f, railHeight, railThickness),
                railingMaterial
            );

            CreatePrimitiveChild(
                "Railing_Left",
                PrimitiveType.Cube,
                airship.transform,
                new Vector3(-3f + (railThickness * 0.5f), railCenterY, 0f),
                new Vector3(railThickness, railHeight, 10f - (railThickness * 2f)),
                railingMaterial
            );

            CreatePrimitiveChild(
                "Railing_Right",
                PrimitiveType.Cube,
                airship.transform,
                new Vector3(3f - (railThickness * 0.5f), railCenterY, 0f),
                new Vector3(railThickness, railHeight, 10f - (railThickness * 2f)),
                railingMaterial
            );

            return airship;
        }

        private static GameObject CreatePlayer(Material playerMaterial)
        {
            DestroyExistingIfPresent("Player");

            GameObject player = GameObject.CreatePrimitive(PrimitiveType.Capsule);
            player.name = "Player";
            Undo.RegisterCreatedObjectUndo(player, "Create Player");
            player.transform.position = new Vector3(0f, 11.5f, 0f);
            player.transform.rotation = Quaternion.identity;

            // Hapus CapsuleCollider bawaan primitive agar tidak bentrok dengan CharacterController
            if (player.TryGetComponent<CapsuleCollider>(out var capsuleCollider))
            {
                Object.DestroyImmediate(capsuleCollider);
            }

            player.AddComponent<CharacterController>();
            ApplyMaterial(player, playerMaterial);

            return player;
        }

        private static GameObject CreateIsland(string islandName, Vector3 position, Material material)
        {
            DestroyExistingIfPresent(islandName);

            GameObject island = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            island.name = islandName;
            Undo.RegisterCreatedObjectUndo(island, $"Create {islandName}");
            island.transform.position = position;
            island.transform.rotation = Quaternion.identity;
            island.transform.localScale = new Vector3(25f, 2f, 25f);

            ApplyMaterial(island, material);

            return island;
        }

        private static GameObject CreatePrimitiveChild(
            string childName,
            PrimitiveType primitiveType,
            Transform parent,
            Vector3 localPosition,
            Vector3 localScale,
            Material material)
        {
            GameObject child = GameObject.CreatePrimitive(primitiveType);
            child.name = childName;
            child.transform.SetParent(parent, false);
            child.transform.localPosition = localPosition;
            child.transform.localRotation = Quaternion.identity;
            child.transform.localScale = localScale;

            ApplyMaterial(child, material);

            return child;
        }

        private static void ApplyMaterial(GameObject target, Material material)
        {
            if (material == null)
            {
                return;
            }

            if (target.TryGetComponent<Renderer>(out var renderer))
            {
                renderer.sharedMaterial = material;
            }
        }

        private static void DestroyExistingIfPresent(string objectName)
        {
            GameObject existing = GameObject.Find(objectName);
            if (existing != null)
            {
                Undo.DestroyObjectImmediate(existing);
            }
        }

        private static void EnsureMaterialsFolderExists()
        {
            if (!Directory.Exists(MaterialsFolder))
            {
                Directory.CreateDirectory(MaterialsFolder);
                AssetDatabase.Refresh();
            }
        }

        private static Material GetOrCreateMaterial(string materialName, Color color)
        {
            string assetPath = $"{MaterialsFolder}/{materialName}.mat";
            Material existing = AssetDatabase.LoadAssetAtPath<Material>(assetPath);
            if (existing != null)
            {
                return existing;
            }

            Shader shader = Shader.Find("Universal Render Pipeline/Lit");
            if (shader == null)
            {
                shader = Shader.Find("Standard");
            }

            var material = new Material(shader);
            if (material.HasProperty("_BaseColor"))
            {
                material.SetColor("_BaseColor", color);
            }
            if (material.HasProperty("_Color"))
            {
                material.SetColor("_Color", color);
            }

            AssetDatabase.CreateAsset(material, assetPath);
            return material;
        }
    }
}
