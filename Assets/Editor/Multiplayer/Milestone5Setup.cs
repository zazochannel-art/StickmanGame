using EchoRun.Gameplay;
using EchoRun.Levels;
using EchoRun.Multiplayer;
using EchoRun.Player;
using EchoRun.UI;
using TMPro;
using Unity.Netcode;
using Unity.Netcode.Components;
using Unity.Netcode.Transports.UTP;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.UI;
using Object = UnityEngine.Object;

namespace EchoRun.EditorTools
{
    /// <summary>
    /// Milestone 5: online co-op. Builds the two network avatar prefabs and their prefab list, then
    /// rebuilds the Milestone 4 scenes with the network pieces added:
    ///  - MainMenu: NetworkManager (Unity Transport, kept across scenes), "Co-op online" button and panel.
    ///  - Tutorial: CoopLevelManager (in-scene network object: plates, spawn points, finish/restart), co-op HUD.
    /// Menu: Echo Run > Milestone 5 > Build Online Co-op. Replaces what the Milestone 4 menu built.
    ///
    /// Requires the packages com.unity.netcode.gameobjects (2.x) and com.unity.services.multiplayer;
    /// this assembly does not compile (and the menu does not appear) without them.
    /// </summary>
    public static class Milestone5Setup
    {
        private const string MenuPath = "Echo Run/Milestone 5/Build Online Co-op";
        private const string NetworkFolder = "Assets/Settings/Network";
        private const string PrefabListPath = NetworkFolder + "/EchoNetworkPrefabs.asset";
        private const string PlayerAvatarPath = Milestone1Setup.PrefabsFolder + "/NetworkPlayerAvatar.prefab";
        private const string EchoAvatarPath = Milestone1Setup.PrefabsFolder + "/NetworkEchoAvatar.prefab";
        private const int UiLayer = 5;

        /// <summary>Co-op spawn points, left to right, relative to the level's single-player spawn (slot 0 = host).</summary>
        private static readonly Vector3[] SpawnOffsets =
        {
            new Vector3(-1.5f, 0f, 0f),
            new Vector3(-0.5f, 0f, 0f),
            new Vector3(0.5f, 0f, 0f),
            new Vector3(1.5f, 0f, 0f),
        };

        [MenuItem(MenuPath)]
        public static void BuildAll()
        {
            if (!Milestone4Setup.CheckPrerequisites(MenuPath)) return;

            // Slot colours: slot 0 keeps the normal player material, the others get their own.
            Material[] slotMaterials =
            {
                Milestone1Setup.LoadOrCreateMaterial("M_Stickman", new Color(0.06f, 0.06f, 0.08f), 0.35f),
                Milestone1Setup.LoadOrCreateMaterial("M_Player2", new Color(0.9f, 0.3f, 0.2f), 0.35f),
                Milestone1Setup.LoadOrCreateMaterial("M_Player3", new Color(0.2f, 0.7f, 0.3f), 0.35f),
                Milestone1Setup.LoadOrCreateMaterial("M_Player4", new Color(0.6f, 0.3f, 0.85f), 0.35f),
            };
            Material echoMaterial = Milestone2Setup.LoadOrCreateEchoMaterial();

            NetworkObject playerAvatar = LoadOrCreateAvatar(PlayerAvatarPath, slotMaterials, echoMaterial, isEcho: false);
            if (playerAvatar == null) return;
            NetworkObject echoAvatar = LoadOrCreateAvatar(EchoAvatarPath, slotMaterials, echoMaterial, isEcho: true);
            if (echoAvatar == null) return;
            NetworkPrefabsList prefabList = LoadOrCreatePrefabList(playerAvatar.gameObject, echoAvatar.gameObject);

            Milestone4Setup.BuildScenes(
                (level, safeArea) => AddCoopToLevel(level, safeArea, playerAvatar, echoAvatar),
                menu => AddCoopToMenu(menu, prefabList));

            Debug.Log("[Echo Run] Milestone 5 built. Link the project to Unity Cloud (Edit > Project Settings > Services) " +
                      "before hosting. Test with a second instance: Window > Multiplayer > Multiplayer Play Mode, " +
                      "or a development build. Docs/Milestone5.md has the full checklist.");
        }

        // ------------------------------------------------------------------ avatars

        /// <summary>
        /// Network stand-in for another device's player (or its Echo). The owner moves it by copying its
        /// local player every frame; NetworkTransform sends position and yaw only. Remote copies show
        /// the stickman and carry a trigger capsule so the host's pressure plates detect them.
        /// </summary>
        private static NetworkObject LoadOrCreateAvatar(string path, Material[] slotMaterials, Material echoMaterial, bool isEcho)
        {
            var existing = AssetDatabase.LoadAssetAtPath<NetworkObject>(path);
            if (existing != null)
            {
                int choice = EditorUtility.DisplayDialogComplex("Echo Run setup", $"{path} already exists.", "Keep existing", "Cancel", "Replace it");
                if (choice == 0) return existing;
                if (choice == 1) return null;
            }

            Milestone1Setup.EnsureFolder(Milestone1Setup.PrefabsFolder);
            var root = new GameObject(System.IO.Path.GetFileNameWithoutExtension(path));
            NetworkObject networkObject = root.AddComponent<NetworkObject>();

            var networkTransform = root.AddComponent<NetworkTransform>();
            networkTransform.AuthorityMode = NetworkTransform.AuthorityModes.Owner;
            networkTransform.SyncRotAngleX = false;
            networkTransform.SyncRotAngleZ = false;
            networkTransform.SyncScaleX = false;
            networkTransform.SyncScaleY = false;
            networkTransform.SyncScaleZ = false;
            networkTransform.Interpolate = true;

            // Kinematic body: needed so the trigger capsule reports to the plates' triggers.
            var body = root.AddComponent<Rigidbody>();
            body.isKinematic = true;
            body.useGravity = false;
            body.interpolation = RigidbodyInterpolation.None;

            var capsule = root.AddComponent<CapsuleCollider>();
            capsule.isTrigger = true;
            capsule.height = 1.8f;
            capsule.radius = 0.35f;
            capsule.center = new Vector3(0f, 0.9f, 0f);
            capsule.enabled = false; // the avatar enables it on remote copies only

            MonoBehaviour avatar;
            if (isEcho)
            {
                avatar = root.AddComponent<NetworkEchoAvatar>();
            }
            else
            {
                avatar = root.AddComponent<NetworkPlayerAvatar>();
            }

            StickmanProceduralAnimator animator = Milestone1Setup.BuildStickmanVisual(root.transform, isEcho ? echoMaterial : slotMaterials[0], avatar);
            GameObject visual = animator.gameObject;
            if (isEcho)
            {
                // Same look as the local Echo clone: translucent, no shadow.
                foreach (Renderer r in visual.GetComponentsInChildren<Renderer>(true)) r.shadowCastingMode = ShadowCastingMode.Off;
            }
            visual.SetActive(false); // shown on remote copies only

            if (isEcho)
            {
                Milestone1Setup.SetFields(avatar, ("visualRoot", visual), ("plateCollider", capsule));
            }
            else
            {
                Milestone1Setup.SetFields(avatar, ("visualRoot", visual), ("plateCollider", capsule), ("slotMaterials", (Object[])slotMaterials));
            }

            GameObject saved = PrefabUtility.SaveAsPrefabAsset(root, path, out bool success);
            Object.DestroyImmediate(root);
            if (!success || saved == null)
            {
                EditorUtility.DisplayDialog("Echo Run setup", $"Saving {path} failed. See the Console.", "OK");
                return null;
            }
            return saved.GetComponent<NetworkObject>();
        }

        /// <summary>Every prefab spawned over the network must be registered, identically on all devices.</summary>
        private static NetworkPrefabsList LoadOrCreatePrefabList(params GameObject[] prefabs)
        {
            var list = AssetDatabase.LoadAssetAtPath<NetworkPrefabsList>(PrefabListPath);
            if (list == null)
            {
                Milestone1Setup.EnsureFolder(NetworkFolder);
                list = ScriptableObject.CreateInstance<NetworkPrefabsList>();
                AssetDatabase.CreateAsset(list, PrefabListPath);
            }
            foreach (GameObject prefab in prefabs)
            {
                if (!list.Contains(prefab)) list.Add(new NetworkPrefab { Prefab = prefab });
            }
            EditorUtility.SetDirty(list);
            AssetDatabase.SaveAssets();
            return list;
        }

        // ------------------------------------------------------------------ level

        private static void AddCoopToLevel(Milestone3Setup.TutorialScene t, RectTransform safeArea, NetworkObject playerAvatar, NetworkObject echoAvatar)
        {
            var spawnRoot = new GameObject("CoopSpawnPoints").transform;
            var spawns = new Transform[SpawnOffsets.Length];
            Vector3 origin = t.Player.transform.position;
            for (int i = 0; i < spawns.Length; i++)
            {
                spawns[i] = new GameObject($"CoopSpawn{i}").transform;
                spawns[i].SetParent(spawnRoot, false);
                spawns[i].position = origin + SpawnOffsets[i];
            }

            // Plate order is saved in the scene, so it is the same on every device (bit i = plates[i]).
            PressurePlate[] plates = t.Level.GetComponentsInChildren<PressurePlate>(true);

            var managerGo = new GameObject("CoopLevelManager");
            managerGo.AddComponent<NetworkObject>();
            var manager = managerGo.AddComponent<CoopLevelManager>();
            Milestone1Setup.SetFields(manager,
                ("level", t.LevelController),
                ("catalog", AssetDatabase.LoadAssetAtPath<LevelCatalog>(Milestone4Setup.CatalogPath)),
                ("plates", (Object[])plates),
                ("spawnPoints", (Object[])spawns),
                ("playerAvatarPrefab", playerAvatar),
                ("echoAvatarPrefab", echoAvatar));

            // CoopHud sits on an always-active parent: it shows/hides the label child, so it must not hide itself.
            RectTransform status = EchoUiBuilder.Place(EchoUiBuilder.Rect("CoopStatus", safeArea), new Vector2(0.5f, 1f), new Vector2(0f, -20f), new Vector2(900f, 56f));
            status.SetSiblingIndex(1); // above the touch controls, below the HUD and menus
            TextMeshProUGUI label = EchoUiBuilder.Text("Label", status, "CODE ------   1/4 players", 34f, TextAlignmentOptions.Center, new Color(0.75f, 0.9f, 1f));
            EchoUiBuilder.Stretch(label.rectTransform);
            label.gameObject.SetActive(false);
            var hud = status.gameObject.AddComponent<CoopHud>();
            Milestone1Setup.SetFields(hud, ("label", label));
        }

        // ------------------------------------------------------------------ main menu

        private static void AddCoopToMenu(Milestone4Setup.MenuParts m, NetworkPrefabsList prefabList)
        {
            // ---- NetworkManager (moves itself to DontDestroyOnLoad; the guard removes copies made by returning to the menu)
            var networkGo = new GameObject("NetworkManager");
            networkGo.AddComponent<NetworkManagerGuard>();
            var transport = networkGo.AddComponent<UnityTransport>();
            var networkManager = networkGo.AddComponent<NetworkManager>();
            networkManager.NetworkConfig ??= new NetworkConfig();
            networkManager.NetworkConfig.NetworkTransport = transport;
            networkManager.NetworkConfig.PlayerPrefab = null; // avatars are spawned by CoopLevelManager
            networkManager.NetworkConfig.EnableSceneManagement = true;
            networkManager.NetworkConfig.Prefabs.NetworkPrefabsLists.Clear();
            networkManager.NetworkConfig.Prefabs.NetworkPrefabsLists.Add(prefabList);
            EditorUtility.SetDirty(networkManager);

            // ---- "Co-op online" button under Play; five buttons now share the column.
            Button coopButton = EchoUiBuilder.Button("Coop", m.ButtonColumn, "Co-op online", 48f, 96f);
            coopButton.transform.SetSiblingIndex(m.PlayButton.transform.GetSiblingIndex() + 1);
            foreach (Transform child in m.ButtonColumn)
            {
                if (child.TryGetComponent(out LayoutElement le)) le.preferredHeight = 96f;
            }
            if (m.ButtonColumn.TryGetComponent(out VerticalLayoutGroup column)) column.spacing = 18f;
            m.ButtonColumn.sizeDelta = new Vector2(m.ButtonColumn.sizeDelta.x, 5 * 96f + 4 * 18f);

            // ---- co-op panel
            RectTransform panel = EchoUiBuilder.Panel("CoopPanel", m.SafeArea, new Vector2(1000f, 960f), out RectTransform box);
            EchoUiBuilder.Prefer(EchoUiBuilder.Text("Title", box, "CO-OP ONLINE", 64f), 90f);
            TextMeshProUGUI status = EchoUiBuilder.Text("Status", box, "Play the levels together online (2-4 players).", 34f, TextAlignmentOptions.Center, new Color(0.8f, 0.85f, 0.9f));
            EchoUiBuilder.Prefer(status, 130f);
            Button host = EchoUiBuilder.Button("Host", box, "Host game");
            EchoUiBuilder.Prefer(EchoUiBuilder.Text("JoinLabel", box, "or join with a code:", 36f), 56f);
            TMP_InputField code = CreateCodeInput(box);
            Button join = EchoUiBuilder.Button("Join", box, "Join");
            Button back = EchoUiBuilder.Button("Back", box, "Back");
            panel.gameObject.SetActive(false);

            var coop = panel.gameObject.AddComponent<CoopMenuPanel>();
            Milestone1Setup.SetFields(coop,
                ("catalog", m.Catalog),
                ("hostButton", host),
                ("joinButton", join),
                ("codeInput", code),
                ("statusText", status),
                ("disableWhileBusy", new Object[] { back }));

            Milestone1Setup.SetFields(m.Menu,
                ("coopPanel", panel.gameObject),
                ("coopButton", coopButton),
                ("coopBackButton", back));
        }

        private static TMP_InputField CreateCodeInput(Transform parent)
        {
            var resources = new TMP_DefaultControls.Resources { standard = EchoUiBuilder.UISprite, inputField = EchoUiBuilder.UISprite, background = EchoUiBuilder.BackgroundSprite };
            GameObject go = TMP_DefaultControls.CreateInputField(resources);
            go.name = "CodeInput";
            SetLayerRecursively(go, UiLayer);
            go.transform.SetParent(parent, false);
            var input = go.GetComponent<TMP_InputField>();
            input.characterLimit = 12;
            input.contentType = TMP_InputField.ContentType.Alphanumeric;
            foreach (TextMeshProUGUI tmp in go.GetComponentsInChildren<TextMeshProUGUI>(true))
            {
                if (TMP_Settings.defaultFontAsset != null) tmp.font = TMP_Settings.defaultFontAsset;
                tmp.fontSize = 52f;
                tmp.alignment = TextAlignmentOptions.Center;
            }
            if (input.placeholder is TextMeshProUGUI placeholder) placeholder.text = "CODE";
            input.pointSize = 52f;
            EchoUiBuilder.Prefer(input, 110f);
            return input;
        }

        private static void SetLayerRecursively(GameObject go, int layer)
        {
            go.layer = layer;
            foreach (Transform child in go.transform) SetLayerRecursively(child.gameObject, layer);
        }
    }
}
