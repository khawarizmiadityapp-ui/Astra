using System.Collections.Generic;
using System.IO;
using System.Linq;
using Astra.Animation;
using Astra.Camera;
using Astra.Core;
using Astra.Dialogue;
using Astra.Input;
using Astra.Player;
using Astra.UI;
using UnityEditor;
using UnityEditor.Animations;
using UnityEditor.Build;
using UnityEditor.Events;
using UnityEditor.SceneManagement;
using UnityEditor.U2D.Sprites;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem.UI;
using UnityEngine.Rendering.Universal;
using UnityEngine.Tilemaps;
using UnityEngine.UI;

namespace Astra.EditorTools
{
    /// <summary>
    /// One-click Unity Editor builder for Project ASTRA.
    /// Slices all sprites, builds 8-direction animations for Female & Male MC,
    /// creates Dual ProtagonistData & DialogueData assets, enables 2D Y-sorting,
    /// builds MainMenu (Title + Character Select) and Luminara Village PrototypeWorld
    /// (56x40 modular Tilemap + Y-sorted buildings/props + Player + Camera + VirtualJoystick
    /// + Opening Dialogue + First Interactable NPC), and configures Android settings.
    /// </summary>
    public static class AstraFoundationSetup
    {
        private const string FemaleSheetPath = "Assets/_Project/Art/Characters/FemaleMC_WalkSheet.png";
        private const string MaleSheetPath = "Assets/_Project/Art/Characters/MaleMC_WalkSheet.png";
        private const string FemalePortraitPath = "Assets/_Project/Art/Portraits/astra_female_mc_reference_crop.png";
        private const string MalePortraitPath = "Assets/_Project/Art/Portraits/astra_male_mc_reference_crop.png";
        private const string MenuBgPath = "Assets/_Project/Art/Environments/LuminaraVillage_Map.png";

        private const string GroundTilesetPath = "Assets/_Project/Art/Environments/LuminaraVillage_GroundTileset.png";
        private const string PropsSheetPath = "Assets/_Project/Art/Environments/LuminaraVillage_PropsSheet.png";
        private const string BuildingsSheetPath = "Assets/_Project/Art/Environments/LuminaraVillage_BuildingsSheet.png";

        private const string Renderer2DPath = "Assets/Settings/Renderer2D.asset";
        private const string PrototypeScenePath = "Assets/_Project/Scenes/World/PrototypeWorld.unity";
        private const string BootScenePath = "Assets/_Project/Scenes/Bootstrap/Boot.unity";
        private const string MainMenuScenePath = "Assets/_Project/Scenes/MainMenu/MainMenu.unity";

        private const string PlayerPrefabPath = "Assets/_Project/Prefabs/Characters/Player.prefab";
        private const string JoystickPrefabPath = "Assets/_Project/Prefabs/UI/VirtualJoystick.prefab";

        private const string FemaleDataPath = "Assets/_Project/Data/Characters/Protagonist_Female.asset";
        private const string MaleDataPath = "Assets/_Project/Data/Characters/Protagonist_Male.asset";
        private const string IntroDialoguePath = "Assets/_Project/Stories/Dialogue_Intro_Luminara.asset";
        private const string NpcGuideDialoguePath = "Assets/_Project/Stories/Dialogue_NPC_Guide.asset";

        [MenuItem("Tools/Astra/Auto-Setup Everything (PrototypeWorld)")]
        public static void RunFullSetup()
        {
            if (EditorApplication.isPlaying)
            {
                EditorUtility.DisplayDialog(
                    "Exit Play Mode First",
                    "Matikan Play Mode dulu (klik tombol Stop biru di atas), lalu jalankan lagi Tools > Astra > Auto-Setup Everything.",
                    "OK");
                return;
            }

            try
            {
                EditorUtility.DisplayProgressBar("Project ASTRA Setup", "Configuring & slicing sprites...", 0.1f);
                ConfigureAllSprites();
                AssetDatabase.SaveAssets();
                AssetDatabase.Refresh();

                EditorUtility.DisplayProgressBar("Project ASTRA Setup", "Building 8-state animations & Animator Controllers...", 0.25f);
                var femaleController = BuildProtagonistAnimations("FemaleMC", FemaleSheetPath, "Assets/_Project/Animations/FemaleMC");
                var maleController = BuildProtagonistAnimations("MaleMC", MaleSheetPath, "Assets/_Project/Animations/MaleMC");

                EditorUtility.DisplayProgressBar("Project ASTRA Setup", "Creating Dual Protagonist & Dialogue assets...", 0.4f);
                var femaleSprite = LoadNamedSprite(FemaleSheetPath, "Down_0");
                var maleSprite = LoadNamedSprite(MaleSheetPath, "Down_0");
                var femalePortrait = AssetDatabase.LoadAssetAtPath<Sprite>(FemalePortraitPath);
                var malePortrait = AssetDatabase.LoadAssetAtPath<Sprite>(MalePortraitPath);

                CreateOrUpdateProtagonistData(
                    FemaleDataPath, PlayerCharacter.Female, "protagonist_female", "Auren", "female",
                    femaleSprite, femalePortrait, femaleController);

                CreateOrUpdateProtagonistData(
                    MaleDataPath, PlayerCharacter.Male, "protagonist_male", "Mika", "male",
                    maleSprite, malePortrait, maleController);

                var (introDialogue, npcDialogue) = CreateOpeningAndNpcDialogues(malePortrait);

                EditorUtility.DisplayProgressBar("Project ASTRA Setup", "Creating Ground Tilemap assets...", 0.55f);
                var tiles = CreateGroundTileAssets();

                // Persist all ScriptableObjects, Tiles, and AnimatorControllers BEFORE building scenes
                AssetDatabase.SaveAssets();
                AssetDatabase.Refresh();

                var femaleData = AssetDatabase.LoadAssetAtPath<ProtagonistData>(FemaleDataPath);
                var maleData = AssetDatabase.LoadAssetAtPath<ProtagonistData>(MaleDataPath);
                if (introDialogue == null) introDialogue = AssetDatabase.LoadAssetAtPath<DialogueData>(IntroDialoguePath);
                if (npcDialogue == null) npcDialogue = AssetDatabase.LoadAssetAtPath<DialogueData>(NpcGuideDialoguePath);

                EditorUtility.DisplayProgressBar("Project ASTRA Setup", "Configuring URP 2D Y-Sorting...", 0.65f);
                ConfigureRenderer2DYSorting();

                EditorUtility.DisplayProgressBar("Project ASTRA Setup", "Building MainMenu & PrototypeWorld scenes...", 0.8f);
                EnsureEmptySceneExists(BootScenePath);
                BuildMainMenuScene(femalePortrait, malePortrait);
                BuildPrototypeWorldScene(femaleData, maleData, femaleSprite, femaleController, introDialogue, npcDialogue, tiles);

                EditorUtility.DisplayProgressBar("Project ASTRA Setup", "Configuring Android Player Settings...", 0.95f);
                ConfigureAndroidPlayerSettings();

                // Open MainMenu so the user can test the complete flow from start to Luminara Village!
                EditorSceneManager.OpenScene(MainMenuScenePath, OpenSceneMode.Single);

                AssetDatabase.SaveAssets();
                AssetDatabase.Refresh();

                EditorUtility.ClearProgressBar();
                EditorUtility.DisplayDialog(
                    "Project ASTRA Setup Complete!",
                    "Semua sudah beres bro!\n\n" +
                    "1. Map modular 56x40 Luminara Village + Tilemap + Y-Sorting + Camera Bounds sudah terpasang.\n" +
                    "2. Karakter Female (Auren) & Male (Mika) + animasi 8 arah sudah terpasang.\n" +
                    "3. Alur lengkap siap dimainkan: MainMenu → Pilih MC → Luminara Village → Dialog Pembuka → NPC Pertama di dekat Air Mancur!\n\n" +
                    "Langsung klik Play (▶) sekarang!",
                    "Gas Main!");
            }
            catch (System.Exception ex)
            {
                EditorUtility.ClearProgressBar();
                Debug.LogException(ex);
                EditorUtility.DisplayDialog("Setup Error", ex.Message, "OK");
            }
        }

        private static void ConfigureAllSprites()
        {
            var charNames = new[]
            {
                "Down_0", "Down_1", "Down_2", "Down_3",
                "Left_0", "Left_1", "Left_2", "Left_3",
                "Right_0", "Right_1", "Right_2", "Right_3",
                "Up_0", "Up_1", "Up_2", "Up_3"
            };

            SliceGridSpriteSheet(FemaleSheetPath, 4, 4, 160f, new Vector2(0.5f, 0.08f), charNames);
            SliceGridSpriteSheet(MaleSheetPath, 4, 4, 160f, new Vector2(0.5f, 0.08f), charNames);

            var groundNames = new[]
            {
                "Grass", "GrassFlowers", "GrassPebbles", "GrassDark",
                "Cobble", "CobbleMoss", "Dirt", "DirtGrassEdge",
                "Water", "WaterFoam", "StoneBridge", "WoodPlanks",
                "Cliff", "StoneWall", "Hedge", "GardenSoil"
            };
            SliceGridSpriteSheet(GroundTilesetPath, 4, 4, 256f, new Vector2(0.5f, 0.5f), groundNames);

            var propNames = new[]
            {
                "Fountain", "TreeOak", "TreeRound",
                "Flowerbed", "Streetlamp", "MarketStall",
                "Fence", "CratesBarrel", "BannerAstra"
            };
            SliceGridSpriteSheet(PropsSheetPath, 3, 3, 128f, new Vector2(0.5f, 0.1f), propNames);

            var buildingNames = new[]
            {
                "GuildHall", "Cottage",
                "BakeryShop", "InnTavern"
            };
            SliceGridSpriteSheet(BuildingsSheetPath, 2, 2, 128f, new Vector2(0.5f, 0.08f), buildingNames);

            ConfigureSingleSprite(FemalePortraitPath, 100f, FilterMode.Bilinear);
            ConfigureSingleSprite(MalePortraitPath, 100f, FilterMode.Bilinear);
            ConfigureSingleSprite(MenuBgPath, 56f, FilterMode.Point);
        }

        private static void ConfigureSingleSprite(string assetPath, float ppu, FilterMode filterMode)
        {
            var importer = AssetImporter.GetAtPath(assetPath) as TextureImporter;
            if (importer == null) return;

            importer.textureType = TextureImporterType.Sprite;
            importer.spriteImportMode = SpriteImportMode.Single;
            importer.spritePixelsPerUnit = ppu;
            importer.filterMode = filterMode;
            importer.textureCompression = TextureImporterCompression.Uncompressed;
            importer.mipmapEnabled = false;
            importer.SaveAndReimport();
        }

        private static void SliceGridSpriteSheet(
            string assetPath,
            int cols,
            int rows,
            float ppu,
            Vector2 pivot,
            string[] topToBottomNames)
        {
            var importer = AssetImporter.GetAtPath(assetPath) as TextureImporter;
            if (importer == null)
            {
                Debug.LogWarning($"[AstraSetup] Texture not found: {assetPath}");
                return;
            }

            importer.textureType = TextureImporterType.Sprite;
            importer.spriteImportMode = SpriteImportMode.Multiple;
            importer.spritePixelsPerUnit = ppu;
            importer.filterMode = FilterMode.Point;
            importer.textureCompression = TextureImporterCompression.Uncompressed;
            importer.mipmapEnabled = false;
            importer.alphaIsTransparency = true;
            importer.SaveAndReimport();

            var factory = new SpriteDataProviderFactories();
            factory.Init();
            var dataProvider = factory.GetSpriteEditorDataProviderFromObject(importer);
            dataProvider.InitSpriteEditorDataProvider();

            var texProvider = dataProvider.GetDataProvider<ITextureDataProvider>();
            texProvider.GetTextureActualWidthAndHeight(out int texW, out int texH);

            float cellW = (float)texW / cols;
            float cellH = (float)texH / rows;

            var rects = new List<SpriteRect>(cols * rows);
            int idx = 0;
            for (int r = 0; r < rows; r++)
            {
                float y = (rows - 1 - r) * cellH;
                for (int c = 0; c < cols; c++)
                {
                    float x = c * cellW;
                    string spriteName = (topToBottomNames != null && idx < topToBottomNames.Length)
                        ? topToBottomNames[idx]
                        : $"{Path.GetFileNameWithoutExtension(assetPath)}_{idx}";

                    rects.Add(new SpriteRect
                    {
                        name = spriteName,
                        rect = new Rect(x, y, cellW, cellH),
                        alignment = SpriteAlignment.Custom,
                        pivot = pivot,
                        spriteID = GUID.Generate()
                    });
                    idx++;
                }
            }

            dataProvider.SetSpriteRects(rects.ToArray());
            dataProvider.Apply();
            importer.SaveAndReimport();
        }

        private static AnimatorController BuildProtagonistAnimations(string prefix, string sheetPath, string outputFolder)
        {
            EnsureFolder(outputFolder);

            var idleDown = CreateSpriteClip($"{outputFolder}/{prefix}_Idle_Down.anim", new[] { LoadNamedSprite(sheetPath, "Down_0") }, 6f);
            var idleUp = CreateSpriteClip($"{outputFolder}/{prefix}_Idle_Up.anim", new[] { LoadNamedSprite(sheetPath, "Up_0") }, 6f);
            var idleLeft = CreateSpriteClip($"{outputFolder}/{prefix}_Idle_Left.anim", new[] { LoadNamedSprite(sheetPath, "Left_0") }, 6f);
            var idleRight = CreateSpriteClip($"{outputFolder}/{prefix}_Idle_Right.anim", new[] { LoadNamedSprite(sheetPath, "Right_0") }, 6f);

            var walkDown = CreateSpriteClip($"{outputFolder}/{prefix}_Walk_Down.anim", LoadDirectionFrames(sheetPath, "Down"), 8f);
            var walkUp = CreateSpriteClip($"{outputFolder}/{prefix}_Walk_Up.anim", LoadDirectionFrames(sheetPath, "Up"), 8f);
            var walkLeft = CreateSpriteClip($"{outputFolder}/{prefix}_Walk_Left.anim", LoadDirectionFrames(sheetPath, "Left"), 8f);
            var walkRight = CreateSpriteClip($"{outputFolder}/{prefix}_Walk_Right.anim", LoadDirectionFrames(sheetPath, "Right"), 8f);

            string controllerPath = $"{outputFolder}/AC_Protagonist_{prefix}.controller";
            if (AssetDatabase.LoadAssetAtPath<AnimatorController>(controllerPath) != null)
            {
                AssetDatabase.DeleteAsset(controllerPath);
            }

            var controller = AnimatorController.CreateAnimatorControllerAtPath(controllerPath);
            controller.AddParameter(PlayerAnimatorParameters.MoveXName, AnimatorControllerParameterType.Float);
            controller.AddParameter(PlayerAnimatorParameters.MoveYName, AnimatorControllerParameterType.Float);
            controller.AddParameter(PlayerAnimatorParameters.IsMovingName, AnimatorControllerParameterType.Bool);

            var stateMachine = controller.layers[0].stateMachine;

            var idleState = CreateDirectionalBlendTreeState(controller, stateMachine, "Idle",
                idleDown, idleUp, idleLeft, idleRight);
            var walkState = CreateDirectionalBlendTreeState(controller, stateMachine, "Walk",
                walkDown, walkUp, walkLeft, walkRight);

            stateMachine.defaultState = idleState;

            var toWalk = idleState.AddTransition(walkState);
            toWalk.hasExitTime = false;
            toWalk.duration = 0f;
            toWalk.AddCondition(AnimatorConditionMode.If, 0f, PlayerAnimatorParameters.IsMovingName);

            var toIdle = walkState.AddTransition(idleState);
            toIdle.hasExitTime = false;
            toIdle.duration = 0f;
            toIdle.AddCondition(AnimatorConditionMode.IfNot, 0f, PlayerAnimatorParameters.IsMovingName);

            EditorUtility.SetDirty(controller);
            return controller;
        }

        private static AnimatorState CreateDirectionalBlendTreeState(
            AnimatorController controller,
            AnimatorStateMachine stateMachine,
            string stateName,
            AnimationClip down,
            AnimationClip up,
            AnimationClip left,
            AnimationClip right)
        {
            var tree = new BlendTree
            {
                name = $"{stateName}_BlendTree",
                blendType = BlendTreeType.SimpleDirectional2D,
                blendParameter = PlayerAnimatorParameters.MoveXName,
                blendParameterY = PlayerAnimatorParameters.MoveYName,
                useAutomaticThresholds = false
            };

            AssetDatabase.AddObjectToAsset(tree, controller);

            tree.AddChild(down, new Vector2(0f, -1f));
            tree.AddChild(up, new Vector2(0f, 1f));
            tree.AddChild(left, new Vector2(-1f, 0f));
            tree.AddChild(right, new Vector2(1f, 0f));

            var state = stateMachine.AddState(stateName);
            state.motion = tree;
            return state;
        }

        private static Sprite[] LoadDirectionFrames(string sheetPath, string dir)
        {
            return new[]
            {
                LoadNamedSprite(sheetPath, $"{dir}_0"),
                LoadNamedSprite(sheetPath, $"{dir}_1"),
                LoadNamedSprite(sheetPath, $"{dir}_2"),
                LoadNamedSprite(sheetPath, $"{dir}_3")
            };
        }

        private static AnimationClip CreateSpriteClip(string clipPath, Sprite[] frames, float frameRate)
        {
            var clip = new AnimationClip { frameRate = frameRate };

            var settings = AnimationUtility.GetAnimationClipSettings(clip);
            settings.loopTime = true;
            AnimationUtility.SetAnimationClipSettings(clip, settings);

            var validFrames = frames.Where(f => f != null).ToArray();
            if (validFrames.Length > 0)
            {
                var binding = EditorCurveBinding.PPtrCurve(string.Empty, typeof(SpriteRenderer), "m_Sprite");
                var keyframes = new ObjectReferenceKeyframe[validFrames.Length];
                float step = 1f / frameRate;
                for (int i = 0; i < validFrames.Length; i++)
                {
                    keyframes[i] = new ObjectReferenceKeyframe
                    {
                        time = i * step,
                        value = validFrames[i]
                    };
                }

                AnimationUtility.SetObjectReferenceCurve(clip, binding, keyframes);
            }

            if (AssetDatabase.LoadAssetAtPath<AnimationClip>(clipPath) != null)
            {
                AssetDatabase.DeleteAsset(clipPath);
            }

            AssetDatabase.CreateAsset(clip, clipPath);
            return clip;
        }

        private static void CreateOrUpdateProtagonistData(
            string assetPath,
            PlayerCharacter characterType,
            string characterId,
            string displayName,
            string dialogueVariantKey,
            Sprite defaultSprite,
            Sprite portraitSprite,
            RuntimeAnimatorController animatorController)
        {
            var data = AssetDatabase.LoadAssetAtPath<ProtagonistData>(assetPath);
            if (data == null)
            {
                data = ScriptableObject.CreateInstance<ProtagonistData>();
                AssetDatabase.CreateAsset(data, assetPath);
            }

            var so = new SerializedObject(data);
            so.FindProperty("characterType").enumValueIndex = (int)characterType;
            so.FindProperty("characterId").stringValue = characterId;
            so.FindProperty("displayName").stringValue = displayName;
            so.FindProperty("defaultSprite").objectReferenceValue = defaultSprite;
            so.FindProperty("portraitSprite").objectReferenceValue = portraitSprite;
            so.FindProperty("animatorController").objectReferenceValue = animatorController;
            so.FindProperty("dialogueVariantKey").stringValue = dialogueVariantKey;
            so.ApplyModifiedPropertiesWithoutUndo();
            EditorUtility.SetDirty(data);
        }

        private static (DialogueData intro, DialogueData npc) CreateOpeningAndNpcDialogues(Sprite npcPortrait)
        {
            EnsureFolder("Assets/_Project/Stories");

            var intro = CreateOrUpdateDialogue(IntroDialoguePath, new[]
            {
                new DialogueLine
                {
                    speakerName = "{MC}",
                    useProtagonistPortrait = true,
                    text = "Ah... ini dia Luminara Village."
                },
                new DialogueLine
                {
                    speakerName = "{MC}",
                    useProtagonistPortrait = true,
                    text = "Air mancur kristalnya benar-benar bersinar seperti di cerita. Coba aku temui pemandu desa di sebelah sana dulu."
                }
            });

            var npc = CreateOrUpdateDialogue(NpcGuideDialoguePath, new[]
            {
                new DialogueLine
                {
                    speakerName = "Pemandu Desa",
                    useProtagonistPortrait = false,
                    customPortrait = npcPortrait,
                    text = "Selamat datang di Luminara Village, {MC}! Baru pertama kali berkunjung ke sini?"
                },
                new DialogueLine
                {
                    speakerName = "{MC}",
                    useProtagonistPortrait = true,
                    text = "Iya, aku baru tiba melewati jembatan selatan. Suasana desanya tenang sekali."
                },
                new DialogueLine
                {
                    speakerName = "Pemandu Desa",
                    useProtagonistPortrait = false,
                    customPortrait = npcPortrait,
                    text = "Silakan berkeliling dulu! Di utara alun-alun ada Aula Guild, di barat ada penginapan, dan di timur ada toko roti."
                }
            });

            return (intro, npc);
        }

        private static DialogueData CreateOrUpdateDialogue(string assetPath, DialogueLine[] lines)
        {
            var asset = AssetDatabase.LoadAssetAtPath<DialogueData>(assetPath);
            if (asset == null)
            {
                asset = ScriptableObject.CreateInstance<DialogueData>();
                AssetDatabase.CreateAsset(asset, assetPath);
            }

            var so = new SerializedObject(asset);
            var linesProp = so.FindProperty("lines");
            linesProp.ClearArray();
            for (int i = 0; i < lines.Length; i++)
            {
                linesProp.InsertArrayElementAtIndex(i);
                var elem = linesProp.GetArrayElementAtIndex(i);
                elem.FindPropertyRelative("speakerName").stringValue = lines[i].speakerName;
                elem.FindPropertyRelative("useProtagonistPortrait").boolValue = lines[i].useProtagonistPortrait;
                elem.FindPropertyRelative("customPortrait").objectReferenceValue = lines[i].customPortrait;
                elem.FindPropertyRelative("text").stringValue = lines[i].text;
            }

            so.ApplyModifiedPropertiesWithoutUndo();
            EditorUtility.SetDirty(asset);
            return asset;
        }

        private static Dictionary<string, Tile> CreateGroundTileAssets()
        {
            const string tileFolder = "Assets/_Project/Tilemaps/Tiles";
            EnsureFolder(tileFolder);

            var result = new Dictionary<string, Tile>();
            var sprites = AssetDatabase.LoadAllAssetsAtPath(GroundTilesetPath).OfType<Sprite>();
            foreach (var sprite in sprites)
            {
                string tilePath = $"{tileFolder}/Tile_{sprite.name}.asset";
                var tile = AssetDatabase.LoadAssetAtPath<Tile>(tilePath);
                if (tile == null)
                {
                    tile = ScriptableObject.CreateInstance<Tile>();
                    AssetDatabase.CreateAsset(tile, tilePath);
                }

                tile.sprite = sprite;
                tile.colliderType = (sprite.name == "Water" || sprite.name == "WaterFoam" || sprite.name == "Cliff")
                    ? Tile.ColliderType.Grid
                    : Tile.ColliderType.None;
                EditorUtility.SetDirty(tile);
                result[sprite.name] = tile;
            }

            return result;
        }

        private static void ConfigureRenderer2DYSorting()
        {
            var rendererAsset = AssetDatabase.LoadAssetAtPath<ScriptableObject>(Renderer2DPath);
            if (rendererAsset == null) return;

            var so = new SerializedObject(rendererAsset);
            var sortModeProp = so.FindProperty("m_TransparencySortMode");
            var sortAxisProp = so.FindProperty("m_TransparencySortAxis");

            if (sortModeProp != null) sortModeProp.enumValueIndex = (int)TransparencySortMode.CustomAxis;
            if (sortAxisProp != null) sortAxisProp.vector3Value = new Vector3(0f, 1f, 0f);

            so.ApplyModifiedPropertiesWithoutUndo();
            EditorUtility.SetDirty(rendererAsset);
        }

        private static void EnsureEmptySceneExists(string scenePath)
        {
            if (File.Exists(scenePath)) return;
            var scene = EditorSceneManager.NewScene(NewSceneSetup.DefaultGameObjects, NewSceneMode.Single);
            EditorSceneManager.SaveScene(scene, scenePath);
        }

        private static void BuildMainMenuScene(Sprite femalePortrait, Sprite malePortrait)
        {
            var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);

            var camGo = new GameObject("Main Camera") { tag = "MainCamera" };
            camGo.transform.position = new Vector3(0f, 0f, -10f);
            var cam = camGo.AddComponent<UnityEngine.Camera>();
            cam.orthographic = true;
            cam.backgroundColor = new Color(0.08f, 0.1f, 0.18f, 1f);
            camGo.AddComponent<AudioListener>();
            camGo.AddComponent<UniversalAdditionalCameraData>();

            var canvasGo = CreateOverlayCanvas("MainMenu_Canvas");
            var menuCtrl = canvasGo.AddComponent<MainMenuController>();

            Font uiFont = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");

            // Subtle Luminara Village Backdrop
            var bgGo = CreateUIImage(canvasGo.transform, "Backdrop", AssetDatabase.LoadAssetAtPath<Sprite>(MenuBgPath), new Color(0.35f, 0.4f, 0.55f, 1f));
            StretchFull(bgGo.GetComponent<RectTransform>());
            bgGo.GetComponent<Image>().preserveAspect = false;

            // --- TITLE PANEL ---
            var titlePanel = CreatePanel(canvasGo.transform, "TitlePanel", new Color(0.05f, 0.07f, 0.14f, 0.55f));
            var titleText = CreateUIText(titlePanel.transform, "GameTitle", "PROJECT ASTRA", uiFont, 96, FontStyle.Bold, new Color(0.98f, 0.92f, 0.72f, 1f));
            SetRect(titleText.rectTransform, new Vector2(0.5f, 0.65f), new Vector2(0.5f, 0.65f), Vector2.zero, new Vector2(1200f, 160f));

            var subtitle = CreateUIText(titlePanel.transform, "Subtitle", "Luminara Village — 2D Anime JRPG Foundation", uiFont, 34, FontStyle.Normal, new Color(0.85f, 0.9f, 1f, 0.95f));
            SetRect(subtitle.rectTransform, new Vector2(0.5f, 0.54f), new Vector2(0.5f, 0.54f), Vector2.zero, new Vector2(1100f, 70f));

            var newGameBtn = CreateUIButton(titlePanel.transform, "Btn_NewGame", "MULAI BARU (NEW GAME)", uiFont, 36, new Color(0.18f, 0.32f, 0.62f, 0.95f));
            SetRect(newGameBtn.GetComponent<RectTransform>(), new Vector2(0.5f, 0.34f), new Vector2(0.5f, 0.34f), Vector2.zero, new Vector2(520f, 100f));
            UnityEventTools.AddPersistentListener(newGameBtn.onClick, menuCtrl.ShowCharacterSelect);

            // --- CHARACTER SELECT PANEL ---
            var selectPanel = CreatePanel(canvasGo.transform, "CharacterSelectPanel", new Color(0.05f, 0.07f, 0.14f, 0.82f));
            var selectHeader = CreateUIText(selectPanel.transform, "Header", "PILIH PROTAGONIS", uiFont, 58, FontStyle.Bold, new Color(0.98f, 0.92f, 0.72f, 1f));
            SetRect(selectHeader.rectTransform, new Vector2(0.5f, 0.88f), new Vector2(0.5f, 0.88f), Vector2.zero, new Vector2(900f, 90f));

            var femaleCardBorder = CreateCharacterCard(selectPanel.transform, "Card_Female", "AUREN (Female MC)", femalePortrait, uiFont, new Vector2(-320f, 40f), menuCtrl.SelectFemale);
            var maleCardBorder = CreateCharacterCard(selectPanel.transform, "Card_Male", "MIKA (Male MC)", malePortrait, uiFont, new Vector2(320f, 40f), menuCtrl.SelectMale);

            var descText = CreateUIText(selectPanel.transform, "SelectedDescription", "", uiFont, 30, FontStyle.Normal, Color.white);
            SetRect(descText.rectTransform, new Vector2(0.5f, 0.22f), new Vector2(0.5f, 0.22f), Vector2.zero, new Vector2(1300f, 90f));

            var backBtn = CreateUIButton(selectPanel.transform, "Btn_Back", "KEMBALI", uiFont, 30, new Color(0.28f, 0.3f, 0.4f, 0.95f));
            SetRect(backBtn.GetComponent<RectTransform>(), new Vector2(0.5f, 0.1f), new Vector2(0.5f, 0.1f), new Vector2(-260f, 0f), new Vector2(300f, 84f));
            UnityEventTools.AddPersistentListener(backBtn.onClick, menuCtrl.ShowTitle);

            var startBtn = CreateUIButton(selectPanel.transform, "Btn_StartAdventure", "MULAI PETUALANGAN", uiFont, 32, new Color(0.18f, 0.55f, 0.34f, 0.98f));
            SetRect(startBtn.GetComponent<RectTransform>(), new Vector2(0.5f, 0.1f), new Vector2(0.5f, 0.1f), new Vector2(180f, 0f), new Vector2(460f, 84f));
            UnityEventTools.AddPersistentListener(startBtn.onClick, menuCtrl.StartAdventure);

            var so = new SerializedObject(menuCtrl);
            so.FindProperty("titlePanel").objectReferenceValue = titlePanel;
            so.FindProperty("characterSelectPanel").objectReferenceValue = selectPanel;
            so.FindProperty("femaleCardBorder").objectReferenceValue = femaleCardBorder;
            so.FindProperty("maleCardBorder").objectReferenceValue = maleCardBorder;
            so.FindProperty("selectedDescriptionText").objectReferenceValue = descText;
            so.FindProperty("worldSceneName").stringValue = "PrototypeWorld";
            so.ApplyModifiedPropertiesWithoutUndo();

            selectPanel.SetActive(false);

            var esGo = new GameObject("EventSystem");
            esGo.AddComponent<EventSystem>();
            esGo.AddComponent<InputSystemUIInputModule>();

            EditorSceneManager.SaveScene(scene, MainMenuScenePath);
        }

        private static Image CreateCharacterCard(
            Transform parent,
            string name,
            string label,
            Sprite portrait,
            Font font,
            Vector2 anchoredPos,
            UnityEngine.Events.UnityAction onClickAction)
        {
            var cardGo = new GameObject(name);
            cardGo.transform.SetParent(parent, false);
            var rect = cardGo.AddComponent<RectTransform>();
            SetRect(rect, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), anchoredPos, new Vector2(460f, 500f));

            var borderImg = cardGo.AddComponent<Image>();
            borderImg.color = new Color(0.35f, 0.4f, 0.55f, 0.85f);

            var btn = cardGo.AddComponent<Button>();
            btn.targetGraphic = borderImg;
            UnityEventTools.AddPersistentListener(btn.onClick, onClickAction);

            var innerGo = new GameObject("InnerBg");
            innerGo.transform.SetParent(cardGo.transform, false);
            var innerRect = innerGo.AddComponent<RectTransform>();
            StretchFull(innerRect, 10f);
            innerGo.AddComponent<Image>().color = new Color(0.12f, 0.15f, 0.24f, 0.96f);

            var imgGo = CreateUIImage(innerGo.transform, "Portrait", portrait, Color.white);
            var imgRect = imgGo.GetComponent<RectTransform>();
            imgRect.anchorMin = new Vector2(0.08f, 0.18f);
            imgRect.anchorMax = new Vector2(0.92f, 0.95f);
            imgRect.offsetMin = Vector2.zero;
            imgRect.offsetMax = Vector2.zero;
            imgGo.GetComponent<Image>().preserveAspect = true;

            var lbl = CreateUIText(innerGo.transform, "Label", label, font, 32, FontStyle.Bold, Color.white);
            lbl.rectTransform.anchorMin = new Vector2(0f, 0f);
            lbl.rectTransform.anchorMax = new Vector2(1f, 0.18f);
            lbl.rectTransform.offsetMin = Vector2.zero;
            lbl.rectTransform.offsetMax = Vector2.zero;

            return borderImg;
        }

        private static void BuildPrototypeWorldScene(
            ProtagonistData femaleData,
            ProtagonistData maleData,
            Sprite defaultFemaleSprite,
            RuntimeAnimatorController defaultFemaleController,
            DialogueData introDialogue,
            DialogueData npcDialogue,
            Dictionary<string, Tile> tiles)
        {
            var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);

            // 1. Global Light 2D
            var lightGo = new GameObject("Global Light 2D");
            var light2D = lightGo.AddComponent<Light2D>();
            light2D.lightType = Light2D.LightType.Global;
            light2D.intensity = 1f;

            // 2. Modular 56x40 Tilemap Ground + River Colliders
            BuildLuminaraTilemap(tiles);

            // 3. Modular Y-Sorted Village Buildings & Props + Boundaries
            BuildLuminaraPropsAndBuildings();

            // 4. Mobile HUD Canvas (VirtualJoystick + Talk Button + Anime Dialogue Box) + EventSystem
            BuildWorldHud(out VirtualJoystick joystick, out Button talkButton, out DialogueManager dialogueManager, out GameObject mobileControlsRoot);

            // 5. Player (visible, animated 8-dir, reads GameSession)
            var playerGo = BuildPlayer(femaleData, maleData, defaultFemaleSprite, defaultFemaleController, joystick);

            // Wire DialogueManager to Player & Intro Dialogue
            var dlgSo = new SerializedObject(dialogueManager);
            dlgSo.FindProperty("playerMovement").objectReferenceValue = playerGo.GetComponent<PlayerMovement2D>();
            dlgSo.FindProperty("protagonistPresenter").objectReferenceValue = playerGo.GetComponent<ProtagonistPresenter>();
            dlgSo.FindProperty("mobileControlsRoot").objectReferenceValue = mobileControlsRoot;
            dlgSo.FindProperty("openingDialogue").objectReferenceValue = introDialogue;
            dlgSo.ApplyModifiedPropertiesWithoutUndo();

            // 6. First Interactable NPC (Village Guide beside the Crystal Fountain)
            BuildFirstNpc(playerGo.transform, dialogueManager, npcDialogue, talkButton);

            // 7. Main Camera with Bounds Clamping
            var camGo = new GameObject("Main Camera") { tag = "MainCamera" };
            camGo.transform.position = new Vector3(0f, -2f, -10f);
            var cam = camGo.AddComponent<UnityEngine.Camera>();
            cam.orthographic = true;
            cam.orthographicSize = 5.5f;
            cam.backgroundColor = new Color(0.18f, 0.35f, 0.24f, 1f);
            camGo.AddComponent<AudioListener>();
            camGo.AddComponent<UniversalAdditionalCameraData>();

            var camFollow = camGo.AddComponent<CameraFollow2D>();
            var camSo = new SerializedObject(camFollow);
            camSo.FindProperty("target").objectReferenceValue = playerGo.transform;
            camSo.FindProperty("offset").vector3Value = new Vector3(0f, 0f, -10f);
            camSo.FindProperty("smoothTime").floatValue = 0.15f;
            camSo.FindProperty("snapOnStart").boolValue = true;
            camSo.FindProperty("useBounds").boolValue = true;
            camSo.FindProperty("minBounds").vector2Value = new Vector2(-28f, -20f);
            camSo.FindProperty("maxBounds").vector2Value = new Vector2(28f, 20f);
            camSo.ApplyModifiedPropertiesWithoutUndo();

            EditorSceneManager.SaveScene(scene, PrototypeScenePath);
        }

        private static void BuildFirstNpc(
            Transform playerTransform,
            DialogueManager dialogueManager,
            DialogueData npcDialogue,
            Button talkButton)
        {
            var npcGo = new GameObject("NPC_PemanduDesa");
            npcGo.transform.position = new Vector3(2.2f, -0.8f, 0f);

            var sr = npcGo.AddComponent<SpriteRenderer>();
            sr.sprite = LoadNamedSprite(MaleSheetPath, "Down_0");
            sr.sortingOrder = 0;
            sr.spriteSortPoint = SpriteSortPoint.Pivot;

            var col = npcGo.AddComponent<BoxCollider2D>();
            col.size = new Vector2(0.6f, 0.4f);
            col.offset = new Vector2(0f, 0.25f);

            // Floating gold indicator above NPC head when in range
            var markerGo = new GameObject("TalkPromptMarker");
            markerGo.transform.SetParent(npcGo.transform, false);
            markerGo.transform.localPosition = new Vector3(0f, 1.55f, 0f);
            markerGo.transform.localScale = Vector3.one * 0.22f;
            var markerSr = markerGo.AddComponent<SpriteRenderer>();
            markerSr.sprite = AssetDatabase.GetBuiltinExtraResource<Sprite>("UI/Skin/Knob.psd");
            markerSr.color = new Color(1f, 0.85f, 0.2f, 1f);
            markerSr.sortingOrder = 20;

            var npc = npcGo.AddComponent<NpcInteractable>();
            var so = new SerializedObject(npc);
            so.FindProperty("dialogueManager").objectReferenceValue = dialogueManager;
            so.FindProperty("dialogueData").objectReferenceValue = npcDialogue;
            so.FindProperty("playerTransform").objectReferenceValue = playerTransform;
            so.FindProperty("interactRadius").floatValue = 2.4f;
            so.FindProperty("worldPromptMarker").objectReferenceValue = markerGo;
            so.FindProperty("mobileInteractButton").objectReferenceValue = talkButton;
            so.ApplyModifiedPropertiesWithoutUndo();
        }

        private static void BuildLuminaraTilemap(Dictionary<string, Tile> tiles)
        {
            var gridGo = new GameObject("World_Grid");
            gridGo.AddComponent<Grid>();

            var groundGo = new GameObject("Ground_Tilemap");
            groundGo.transform.SetParent(gridGo.transform, false);
            var groundTilemap = groundGo.AddComponent<Tilemap>();
            var groundRenderer = groundGo.AddComponent<TilemapRenderer>();
            groundRenderer.sortingOrder = -10;

            var waterGo = new GameObject("Water_Collision_Tilemap");
            waterGo.transform.SetParent(gridGo.transform, false);
            var waterTilemap = waterGo.AddComponent<Tilemap>();
            var waterRenderer = waterGo.AddComponent<TilemapRenderer>();
            waterRenderer.sortingOrder = -9;
            waterGo.AddComponent<TilemapCollider2D>();

            Tile grass = GetTile(tiles, "Grass");
            Tile grassFlowers = GetTile(tiles, "GrassFlowers");
            Tile grassPebbles = GetTile(tiles, "GrassPebbles");
            Tile grassDark = GetTile(tiles, "GrassDark");
            Tile cobble = GetTile(tiles, "Cobble");
            Tile cobbleMoss = GetTile(tiles, "CobbleMoss");
            Tile dirt = GetTile(tiles, "Dirt");
            Tile water = GetTile(tiles, "Water");
            Tile waterFoam = GetTile(tiles, "WaterFoam");
            Tile bridge = GetTile(tiles, "StoneBridge");
            Tile cliff = GetTile(tiles, "Cliff");

            for (int y = -20; y <= 19; y++)
            {
                for (int x = -28; x <= 27; x++)
                {
                    var pos = new Vector3Int(x, y, 0);

                    if (y >= -8 && y <= -6)
                    {
                        if (x >= -2 && x <= 1)
                        {
                            groundTilemap.SetTile(pos, bridge);
                        }
                        else
                        {
                            Tile w = ((x + y) % 3 == 0) ? waterFoam : water;
                            waterTilemap.SetTile(pos, w);
                        }
                        continue;
                    }

                    if (y == -5 && (x < -2 || x > 1))
                    {
                        waterTilemap.SetTile(pos, cliff);
                        continue;
                    }

                    bool inPlaza = (x >= -9 && x <= 8 && y >= -4 && y <= 5)
                                   || (x >= -3 && x <= 2 && y >= 6 && y <= 9)
                                   || (x >= -2 && x <= 1 && y >= -5 && y <= -4);
                    if (inPlaza)
                    {
                        Tile c = ((x * 7 + y * 13) % 9 == 0) ? cobbleMoss : cobble;
                        groundTilemap.SetTile(pos, c);
                        continue;
                    }

                    bool onRoad = (y >= -1 && y <= 1 && (x < -9 || x > 8))
                                  || (x >= -1 && x <= 0 && y <= -9 && y >= -18)
                                  || (x >= -18 && x <= -15 && y >= -3 && y <= 8)
                                  || (x >= 14 && x <= 16 && y >= -3 && y <= 8);
                    if (onRoad)
                    {
                        groundTilemap.SetTile(pos, dirt);
                        continue;
                    }

                    if (x <= -24 || x >= 23 || y >= 16 || y <= -18)
                    {
                        groundTilemap.SetTile(pos, grassDark);
                    }
                    else if ((x * 3 + y * 5) % 7 == 0)
                    {
                        groundTilemap.SetTile(pos, grassFlowers);
                    }
                    else if ((x * 5 + y * 11) % 11 == 0)
                    {
                        groundTilemap.SetTile(pos, grassPebbles);
                    }
                    else
                    {
                        groundTilemap.SetTile(pos, grass);
                    }
                }
            }

            groundTilemap.RefreshAllTiles();
            waterTilemap.RefreshAllTiles();
            EditorUtility.SetDirty(groundTilemap);
            EditorUtility.SetDirty(waterTilemap);
            Debug.Log($"[AstraSetup] Painted Ground tiles={groundTilemap.GetUsedTilesCount()}, Water/Cliff tiles={waterTilemap.GetUsedTilesCount()} (loaded tile palette count={tiles.Count})");
        }

        private static void BuildLuminaraPropsAndBuildings()
        {
            var envRoot = new GameObject("Village_Environment");

            PlaceWorldObject(envRoot.transform, "GuildHall", BuildingsSheetPath, "GuildHall",
                new Vector3(0f, 5.2f, 0f), new Vector2(3.2f, 1.8f), new Vector2(0f, 0.9f), 1.35f);
            PlaceWorldObject(envRoot.transform, "Cottage_NW", BuildingsSheetPath, "Cottage",
                new Vector3(-7.5f, 4.0f, 0f), new Vector2(2.6f, 1.5f), new Vector2(0f, 0.75f), 1.15f);
            PlaceWorldObject(envRoot.transform, "BakeryShop_NE", BuildingsSheetPath, "BakeryShop",
                new Vector3(7.5f, 3.8f, 0f), new Vector2(2.8f, 1.4f), new Vector2(0f, 0.7f), 1.15f);
            PlaceWorldObject(envRoot.transform, "InnTavern_W", BuildingsSheetPath, "InnTavern",
                new Vector3(-9.5f, -1.8f, 0f), new Vector2(2.6f, 1.5f), new Vector2(0f, 0.75f), 1.1f);

            PlaceWorldObject(envRoot.transform, "Crystal_Fountain", PropsSheetPath, "Fountain",
                new Vector3(0f, 0.2f, 0f), new Vector2(1.9f, 1.1f), new Vector2(0f, 0.65f), 1.1f);

            PlaceWorldObject(envRoot.transform, "Market_Stall", PropsSheetPath, "MarketStall",
                new Vector3(-5.2f, 2.2f, 0f), new Vector2(2.0f, 0.9f), new Vector2(0f, 0.5f), 1.0f);
            PlaceWorldObject(envRoot.transform, "Flowerbed_Left", PropsSheetPath, "Flowerbed",
                new Vector3(-3.3f, -1.5f, 0f), new Vector2(1.4f, 0.9f), new Vector2(0f, 0.55f), 0.9f);
            PlaceWorldObject(envRoot.transform, "Flowerbed_Right", PropsSheetPath, "Flowerbed",
                new Vector3(3.8f, -1.5f, 0f), new Vector2(1.4f, 0.9f), new Vector2(0f, 0.55f), 0.9f);

            PlaceWorldObject(envRoot.transform, "Streetlamp_SW", PropsSheetPath, "Streetlamp",
                new Vector3(-5.5f, -3.6f, 0f), new Vector2(0.35f, 0.3f), new Vector2(0f, 0.2f), 0.95f);
            PlaceWorldObject(envRoot.transform, "Streetlamp_SE", PropsSheetPath, "Streetlamp",
                new Vector3(5.5f, -3.6f, 0f), new Vector2(0.35f, 0.3f), new Vector2(0f, 0.2f), 0.95f);
            PlaceWorldObject(envRoot.transform, "Banner_Left", PropsSheetPath, "BannerAstra",
                new Vector3(-3.2f, 4.8f, 0f), new Vector2(0.35f, 0.3f), new Vector2(0f, 0.2f), 0.85f);
            PlaceWorldObject(envRoot.transform, "Banner_Right", PropsSheetPath, "BannerAstra",
                new Vector3(3.2f, 4.8f, 0f), new Vector2(0.35f, 0.3f), new Vector2(0f, 0.2f), 0.85f);

            PlaceWorldObject(envRoot.transform, "Crates_East", PropsSheetPath, "CratesBarrel",
                new Vector3(7.6f, 1.4f, 0f), new Vector2(1.2f, 0.7f), new Vector2(0f, 0.4f), 0.85f);
            PlaceWorldObject(envRoot.transform, "Fence_SW_1", PropsSheetPath, "Fence",
                new Vector3(-7.0f, -4.1f, 0f), new Vector2(2.0f, 0.35f), new Vector2(0f, 0.25f), 0.9f);
            PlaceWorldObject(envRoot.transform, "Fence_SW_2", PropsSheetPath, "Fence",
                new Vector3(-9.2f, -4.1f, 0f), new Vector2(2.0f, 0.35f), new Vector2(0f, 0.25f), 0.9f);
            PlaceWorldObject(envRoot.transform, "Fence_SE_1", PropsSheetPath, "Fence",
                new Vector3(7.5f, -4.1f, 0f), new Vector2(2.0f, 0.35f), new Vector2(0f, 0.25f), 0.9f);

            PlaceWorldObject(envRoot.transform, "TreeOak_NW1", PropsSheetPath, "TreeOak",
                new Vector3(-12.5f, 6.5f, 0f), new Vector2(0.9f, 0.6f), new Vector2(0f, 0.35f), 1.25f);
            PlaceWorldObject(envRoot.transform, "TreeOak_NW2", PropsSheetPath, "TreeOak",
                new Vector3(-21.0f, 10.0f, 0f), new Vector2(0.9f, 0.6f), new Vector2(0f, 0.35f), 1.3f);
            PlaceWorldObject(envRoot.transform, "TreeOak_NE1", PropsSheetPath, "TreeOak",
                new Vector3(12.0f, 6.5f, 0f), new Vector2(0.9f, 0.6f), new Vector2(0f, 0.35f), 1.25f);
            PlaceWorldObject(envRoot.transform, "TreeOak_NE2", PropsSheetPath, "TreeOak",
                new Vector3(20.5f, 9.5f, 0f), new Vector2(0.9f, 0.6f), new Vector2(0f, 0.35f), 1.3f);
            PlaceWorldObject(envRoot.transform, "TreeRound_E1", PropsSheetPath, "TreeRound",
                new Vector3(12.5f, -2.5f, 0f), new Vector2(0.7f, 0.5f), new Vector2(0f, 0.3f), 1.05f);
            PlaceWorldObject(envRoot.transform, "TreeRound_W1", PropsSheetPath, "TreeRound",
                new Vector3(-13.5f, 2.5f, 0f), new Vector2(0.7f, 0.5f), new Vector2(0f, 0.3f), 1.05f);
            PlaceWorldObject(envRoot.transform, "TreeOak_SouthW", PropsSheetPath, "TreeOak",
                new Vector3(-7.5f, -12.5f, 0f), new Vector2(0.9f, 0.6f), new Vector2(0f, 0.35f), 1.25f);
            PlaceWorldObject(envRoot.transform, "TreeOak_SouthE", PropsSheetPath, "TreeOak",
                new Vector3(7.5f, -12.0f, 0f), new Vector2(0.9f, 0.6f), new Vector2(0f, 0.35f), 1.25f);
            PlaceWorldObject(envRoot.transform, "TreeRound_SouthW2", PropsSheetPath, "TreeRound",
                new Vector3(-14.0f, -14.5f, 0f), new Vector2(0.7f, 0.5f), new Vector2(0f, 0.3f), 1.15f);
            PlaceWorldObject(envRoot.transform, "TreeRound_SouthE2", PropsSheetPath, "TreeRound",
                new Vector3(14.5f, -14.0f, 0f), new Vector2(0.7f, 0.5f), new Vector2(0f, 0.3f), 1.15f);

            PlaceWorldObject(envRoot.transform, "Cottage_WestQuarter", BuildingsSheetPath, "Cottage",
                new Vector3(-19.5f, 3.5f, 0f), new Vector2(2.6f, 1.5f), new Vector2(0f, 0.75f), 1.15f);
            PlaceWorldObject(envRoot.transform, "Bakery_EastQuarter", BuildingsSheetPath, "BakeryShop",
                new Vector3(18.5f, 3.2f, 0f), new Vector2(2.8f, 1.4f), new Vector2(0f, 0.7f), 1.15f);
            PlaceWorldObject(envRoot.transform, "Inn_SouthMeadow", BuildingsSheetPath, "InnTavern",
                new Vector3(10.5f, -13.5f, 0f), new Vector2(2.6f, 1.5f), new Vector2(0f, 0.75f), 1.15f);
            PlaceWorldObject(envRoot.transform, "Streetlamp_SouthBridgeL", PropsSheetPath, "Streetlamp",
                new Vector3(-2.6f, -9.5f, 0f), new Vector2(0.35f, 0.3f), new Vector2(0f, 0.2f), 0.95f);
            PlaceWorldObject(envRoot.transform, "Streetlamp_SouthBridgeR", PropsSheetPath, "Streetlamp",
                new Vector3(2.6f, -9.5f, 0f), new Vector2(0.35f, 0.3f), new Vector2(0f, 0.2f), 0.95f);

            var boundsRoot = new GameObject("Boundaries");
            boundsRoot.transform.SetParent(envRoot.transform, false);
            CreateBoundaryWall(boundsRoot.transform, "Wall_North", new Vector2(0f, 19.5f), new Vector2(58f, 1f));
            CreateBoundaryWall(boundsRoot.transform, "Wall_South", new Vector2(0f, -20.5f), new Vector2(58f, 1f));
            CreateBoundaryWall(boundsRoot.transform, "Wall_West", new Vector2(-28.5f, -0.5f), new Vector2(1f, 42f));
            CreateBoundaryWall(boundsRoot.transform, "Wall_East", new Vector2(27.5f, -0.5f), new Vector2(1f, 42f));
        }

        private static void PlaceWorldObject(
            Transform parent,
            string objectName,
            string sheetPath,
            string spriteName,
            Vector3 position,
            Vector2 colliderSize,
            Vector2 colliderOffset,
            float uniformScale)
        {
            var sprite = LoadNamedSprite(sheetPath, spriteName);
            if (sprite == null) return;

            var go = new GameObject(objectName);
            go.transform.SetParent(parent, false);
            go.transform.position = position;
            go.transform.localScale = Vector3.one * uniformScale;

            var sr = go.AddComponent<SpriteRenderer>();
            sr.sprite = sprite;
            sr.sortingOrder = 0;
            sr.spriteSortPoint = SpriteSortPoint.Pivot;

            var col = go.AddComponent<BoxCollider2D>();
            col.size = colliderSize / uniformScale;
            col.offset = colliderOffset / uniformScale;
        }

        private static void CreateBoundaryWall(Transform parent, string wallName, Vector2 position, Vector2 size)
        {
            var go = new GameObject(wallName);
            go.transform.SetParent(parent, false);
            go.transform.position = position;
            var col = go.AddComponent<BoxCollider2D>();
            col.size = size;
        }

        private static void BuildWorldHud(
            out VirtualJoystick joystick,
            out Button talkButton,
            out DialogueManager dialogueManager,
            out GameObject mobileControlsRoot)
        {
            var canvasGo = CreateOverlayCanvas("HUD_Canvas");
            Font uiFont = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            Sprite knobSprite = AssetDatabase.GetBuiltinExtraResource<Sprite>("UI/Skin/Knob.psd");

            // Container for Mobile Controls (hidden while dialogue is open)
            mobileControlsRoot = new GameObject("MobileControls");
            mobileControlsRoot.transform.SetParent(canvasGo.transform, false);
            StretchFull(mobileControlsRoot.AddComponent<RectTransform>());

            // Virtual Joystick (Bottom-Left)
            var joyGo = new GameObject("VirtualJoystick");
            joyGo.transform.SetParent(mobileControlsRoot.transform, false);
            var joyRect = joyGo.AddComponent<RectTransform>();
            joyRect.anchorMin = Vector2.zero;
            joyRect.anchorMax = Vector2.zero;
            joyRect.pivot = new Vector2(0.5f, 0.5f);
            joyRect.anchoredPosition = new Vector2(200f, 200f);
            joyRect.sizeDelta = new Vector2(220f, 220f);

            var bgImg = joyGo.AddComponent<Image>();
            bgImg.sprite = knobSprite;
            bgImg.color = new Color(1f, 1f, 1f, 0.35f);
            bgImg.raycastTarget = true;

            var handleGo = new GameObject("Handle");
            handleGo.transform.SetParent(joyGo.transform, false);
            var handleRect = handleGo.AddComponent<RectTransform>();
            handleRect.anchorMin = new Vector2(0.5f, 0.5f);
            handleRect.anchorMax = new Vector2(0.5f, 0.5f);
            handleRect.pivot = new Vector2(0.5f, 0.5f);
            handleRect.anchoredPosition = Vector2.zero;
            handleRect.sizeDelta = new Vector2(96f, 96f);

            var handleImg = handleGo.AddComponent<Image>();
            handleImg.sprite = knobSprite;
            handleImg.color = new Color(1f, 1f, 1f, 0.8f);
            handleImg.raycastTarget = false;

            joystick = joyGo.AddComponent<VirtualJoystick>();
            var joySo = new SerializedObject(joystick);
            joySo.FindProperty("background").objectReferenceValue = joyRect;
            joySo.FindProperty("handle").objectReferenceValue = handleRect;
            joySo.FindProperty("deadZone").floatValue = 0.1f;
            joySo.FindProperty("handleRange").floatValue = 1f;
            joySo.ApplyModifiedPropertiesWithoutUndo();

            PrefabUtility.SaveAsPrefabAssetAndConnect(joyGo, JoystickPrefabPath, InteractionMode.AutomatedAction);

            // Mobile Talk Button (Bottom-Right)
            talkButton = CreateUIButton(mobileControlsRoot.transform, "Btn_Talk", "BICARA [E]", uiFont, 32, new Color(0.18f, 0.45f, 0.78f, 0.92f));
            var talkRect = talkButton.GetComponent<RectTransform>();
            talkRect.anchorMin = new Vector2(1f, 0f);
            talkRect.anchorMax = new Vector2(1f, 0f);
            talkRect.pivot = new Vector2(0.5f, 0.5f);
            talkRect.anchoredPosition = new Vector2(-210f, 180f);
            talkRect.sizeDelta = new Vector2(260f, 100f);

            // Anime JRPG Dialogue Box Panel
            dialogueManager = canvasGo.AddComponent<DialogueManager>();

            var dlgPanel = new GameObject("DialoguePanel");
            dlgPanel.transform.SetParent(canvasGo.transform, false);
            StretchFull(dlgPanel.AddComponent<RectTransform>());
            var panelTapBtn = dlgPanel.AddComponent<Button>();
            var panelClearImg = dlgPanel.AddComponent<Image>();
            panelClearImg.color = new Color(0f, 0f, 0f, 0.15f);
            panelTapBtn.targetGraphic = panelClearImg;
            UnityEventTools.AddPersistentListener(panelTapBtn.onClick, dialogueManager.AdvanceDialogue);

            // Portrait on Left
            var portraitGo = CreateUIImage(dlgPanel.transform, "Portrait", null, Color.white);
            var pRect = portraitGo.GetComponent<RectTransform>();
            pRect.anchorMin = new Vector2(0.03f, 0.24f);
            pRect.anchorMax = new Vector2(0.28f, 0.88f);
            pRect.offsetMin = Vector2.zero;
            pRect.offsetMax = Vector2.zero;
            var portraitImg = portraitGo.GetComponent<Image>();
            portraitImg.preserveAspect = true;
            portraitImg.raycastTarget = false;

            // Dialogue Box at Bottom
            var boxGo = new GameObject("DialogueBox");
            boxGo.transform.SetParent(dlgPanel.transform, false);
            var boxRect = boxGo.AddComponent<RectTransform>();
            boxRect.anchorMin = new Vector2(0.04f, 0.04f);
            boxRect.anchorMax = new Vector2(0.96f, 0.30f);
            boxRect.offsetMin = Vector2.zero;
            boxRect.offsetMax = Vector2.zero;
            var boxImg = boxGo.AddComponent<Image>();
            boxImg.color = new Color(0.09f, 0.12f, 0.22f, 0.94f);
            boxImg.raycastTarget = false;

            // Speaker Name Badge
            var badgeGo = new GameObject("SpeakerBadge");
            badgeGo.transform.SetParent(boxGo.transform, false);
            var badgeRect = badgeGo.AddComponent<RectTransform>();
            badgeRect.anchorMin = new Vector2(0.02f, 0.88f);
            badgeRect.anchorMax = new Vector2(0.26f, 1.18f);
            badgeRect.offsetMin = Vector2.zero;
            badgeRect.offsetMax = Vector2.zero;
            badgeGo.AddComponent<Image>().color = new Color(0.18f, 0.28f, 0.54f, 0.98f);

            var speakerTxt = CreateUIText(badgeGo.transform, "SpeakerName", "Auren", uiFont, 32, FontStyle.Bold, new Color(1f, 0.93f, 0.72f, 1f));
            StretchFull(speakerTxt.rectTransform);
            speakerTxt.raycastTarget = false;

            // Dialogue Body Text
            var bodyTxt = CreateUIText(boxGo.transform, "BodyText", "", uiFont, 34, FontStyle.Normal, Color.white);
            bodyTxt.alignment = TextAnchor.UpperLeft;
            bodyTxt.rectTransform.anchorMin = new Vector2(0.04f, 0.14f);
            bodyTxt.rectTransform.anchorMax = new Vector2(0.94f, 0.82f);
            bodyTxt.rectTransform.offsetMin = Vector2.zero;
            bodyTxt.rectTransform.offsetMax = Vector2.zero;
            bodyTxt.raycastTarget = false;

            // Continue Indicator
            var contTxt = CreateUIText(boxGo.transform, "ContinueIndicator", "▼ Ketuk / Space", uiFont, 24, FontStyle.Italic, new Color(0.85f, 0.9f, 1f, 0.9f));
            contTxt.alignment = TextAnchor.LowerRight;
            contTxt.rectTransform.anchorMin = new Vector2(0.7f, 0.05f);
            contTxt.rectTransform.anchorMax = new Vector2(0.97f, 0.28f);
            contTxt.rectTransform.offsetMin = Vector2.zero;
            contTxt.rectTransform.offsetMax = Vector2.zero;
            contTxt.raycastTarget = false;

            var dlgSo = new SerializedObject(dialogueManager);
            dlgSo.FindProperty("dialoguePanel").objectReferenceValue = dlgPanel;
            dlgSo.FindProperty("portraitImage").objectReferenceValue = portraitImg;
            dlgSo.FindProperty("speakerNameText").objectReferenceValue = speakerTxt;
            dlgSo.FindProperty("bodyText").objectReferenceValue = bodyTxt;
            dlgSo.FindProperty("continueIndicator").objectReferenceValue = contTxt.gameObject;
            dlgSo.ApplyModifiedPropertiesWithoutUndo();

            var esGo = new GameObject("EventSystem");
            esGo.AddComponent<EventSystem>();
            esGo.AddComponent<InputSystemUIInputModule>();
        }

        private static GameObject BuildPlayer(
            ProtagonistData femaleData,
            ProtagonistData maleData,
            Sprite defaultSprite,
            RuntimeAnimatorController defaultController,
            VirtualJoystick joystick)
        {
            var playerGo = new GameObject("Player");
            playerGo.transform.position = new Vector3(0f, -2.0f, 0f);

            var rb = playerGo.AddComponent<Rigidbody2D>();
            rb.bodyType = RigidbodyType2D.Dynamic;
            rb.gravityScale = 0f;
            rb.constraints = RigidbodyConstraints2D.FreezeRotation;
            rb.interpolation = RigidbodyInterpolation2D.Interpolate;

            var col = playerGo.AddComponent<BoxCollider2D>();
            col.size = new Vector2(0.55f, 0.35f);
            col.offset = new Vector2(0f, 0.2f);

            var inputReader = playerGo.AddComponent<PlayerInputReader>();
            var movement = playerGo.AddComponent<PlayerMovement2D>();
            var presenter = playerGo.AddComponent<ProtagonistPresenter>();

            var visualGo = new GameObject("Visual");
            visualGo.transform.SetParent(playerGo.transform, false);
            visualGo.transform.localPosition = Vector3.zero;

            var sr = visualGo.AddComponent<SpriteRenderer>();
            sr.sprite = defaultSprite != null ? defaultSprite : (femaleData != null ? femaleData.DefaultSprite : null);
            sr.sortingOrder = 0;
            sr.spriteSortPoint = SpriteSortPoint.Pivot;

            var anim = visualGo.AddComponent<Animator>();
            anim.runtimeAnimatorController = defaultController != null
                ? defaultController
                : (femaleData != null ? femaleData.AnimatorController : null);

            var moveSo = new SerializedObject(movement);
            moveSo.FindProperty("inputReader").objectReferenceValue = inputReader;
            moveSo.FindProperty("animator").objectReferenceValue = anim;
            moveSo.FindProperty("moveSpeed").floatValue = 5f;
            moveSo.FindProperty("allowDiagonalMovement").boolValue = true;
            moveSo.FindProperty("acceleration").floatValue = 40f;
            moveSo.ApplyModifiedPropertiesWithoutUndo();

            var presSo = new SerializedObject(presenter);
            presSo.FindProperty("selectedCharacter").enumValueIndex = (int)PlayerCharacter.Female;
            presSo.FindProperty("femaleProtagonistData").objectReferenceValue = femaleData;
            presSo.FindProperty("maleProtagonistData").objectReferenceValue = maleData;
            presSo.FindProperty("spriteRenderer").objectReferenceValue = sr;
            presSo.FindProperty("animator").objectReferenceValue = anim;
            presSo.ApplyModifiedPropertiesWithoutUndo();

            PrefabUtility.SaveAsPrefabAssetAndConnect(playerGo, PlayerPrefabPath, InteractionMode.AutomatedAction);

            var inputSo = new SerializedObject(inputReader);
            inputSo.FindProperty("virtualJoystick").objectReferenceValue = joystick;
            inputSo.ApplyModifiedPropertiesWithoutUndo();

            return playerGo;
        }

        private static void ConfigureAndroidPlayerSettings()
        {
            PlayerSettings.companyName = "AstraStudio";
            PlayerSettings.productName = "Project ASTRA";
            PlayerSettings.SetApplicationIdentifier(NamedBuildTarget.Android, "com.astrastudio.projectastra");

            PlayerSettings.defaultInterfaceOrientation = UIOrientation.AutoRotation;
            PlayerSettings.allowedAutorotateToPortrait = false;
            PlayerSettings.allowedAutorotateToPortraitUpsideDown = false;
            PlayerSettings.allowedAutorotateToLandscapeLeft = true;
            PlayerSettings.allowedAutorotateToLandscapeRight = true;

            PlayerSettings.SetScriptingBackend(NamedBuildTarget.Android, ScriptingImplementation.IL2CPP);
            PlayerSettings.Android.targetArchitectures = AndroidArchitecture.ARM64;

            EditorBuildSettings.scenes = new[]
            {
                new EditorBuildSettingsScene(MainMenuScenePath, true),
                new EditorBuildSettingsScene(PrototypeScenePath, true),
                new EditorBuildSettingsScene(BootScenePath, true)
            };
        }

        private static GameObject CreateOverlayCanvas(string name)
        {
            var canvasGo = new GameObject(name);
            var canvas = canvasGo.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = 100;

            var scaler = canvasGo.AddComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920f, 1080f);
            scaler.screenMatchMode = CanvasScaler.ScreenMatchMode.MatchWidthOrHeight;
            scaler.matchWidthOrHeight = 0.5f;

            canvasGo.AddComponent<GraphicRaycaster>();
            return canvasGo;
        }

        private static GameObject CreatePanel(Transform parent, string name, Color bgColor)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            StretchFull(go.AddComponent<RectTransform>());
            go.AddComponent<Image>().color = bgColor;
            return go;
        }

        private static GameObject CreateUIImage(Transform parent, string name, Sprite sprite, Color color)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            go.AddComponent<RectTransform>();
            var img = go.AddComponent<Image>();
            img.sprite = sprite;
            img.color = color;
            return go;
        }

        private static Text CreateUIText(Transform parent, string name, string content, Font font, int fontSize, FontStyle style, Color color)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            go.AddComponent<RectTransform>();
            var txt = go.AddComponent<Text>();
            txt.text = content;
            txt.font = font;
            txt.fontSize = fontSize;
            txt.fontStyle = style;
            txt.color = color;
            txt.alignment = TextAnchor.MiddleCenter;
            txt.horizontalOverflow = HorizontalWrapMode.Wrap;
            txt.verticalOverflow = VerticalWrapMode.Overflow;
            return txt;
        }

        private static Button CreateUIButton(Transform parent, string name, string label, Font font, int fontSize, Color bgColor)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            go.AddComponent<RectTransform>();
            var img = go.AddComponent<Image>();
            img.color = bgColor;
            var btn = go.AddComponent<Button>();
            btn.targetGraphic = img;

            var txt = CreateUIText(go.transform, "Text", label, font, fontSize, FontStyle.Bold, Color.white);
            StretchFull(txt.rectTransform);
            txt.raycastTarget = false;
            return btn;
        }

        private static void StretchFull(RectTransform rect, float padding = 0f)
        {
            rect.anchorMin = Vector2.zero;
            rect.anchorMax = Vector2.one;
            rect.offsetMin = new Vector2(padding, padding);
            rect.offsetMax = new Vector2(-padding, -padding);
        }

        private static void SetRect(RectTransform rect, Vector2 anchorMin, Vector2 anchorMax, Vector2 anchoredPos, Vector2 sizeDelta)
        {
            rect.anchorMin = anchorMin;
            rect.anchorMax = anchorMax;
            rect.pivot = new Vector2(0.5f, 0.5f);
            rect.anchoredPosition = anchoredPos;
            rect.sizeDelta = sizeDelta;
        }

        private static Sprite LoadNamedSprite(string sheetPath, string spriteName)
        {
            return AssetDatabase.LoadAllAssetsAtPath(sheetPath)
                .OfType<Sprite>()
                .FirstOrDefault(s => s.name == spriteName);
        }

        private static Tile GetTile(Dictionary<string, Tile> tiles, string name)
        {
            return tiles.TryGetValue(name, out var t) ? t : null;
        }

        private static void EnsureFolder(string assetFolderPath)
        {
            string[] parts = assetFolderPath.Split('/');
            string current = parts[0];
            for (int i = 1; i < parts.Length; i++)
            {
                string next = $"{current}/{parts[i]}";
                if (!AssetDatabase.IsValidFolder(next))
                {
                    AssetDatabase.CreateFolder(current, parts[i]);
                }
                current = next;
            }
        }
    }
}
