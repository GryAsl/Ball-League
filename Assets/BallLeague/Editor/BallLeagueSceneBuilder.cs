using BallLeague.Camera;
using BallLeague.Match;
using BallLeague.Networking;
using BallLeague.UI;
using Photon.Pun;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem.UI;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

public static class BallLeagueSceneBuilder
{
    private const string ScenesPath = "Assets/Scenes";
    private const string LobbyScenePath = ScenesPath + "/LobbyScene.unity";
    private const string GameScenePath = ScenesPath + "/GameScene.unity";

    [MenuItem("Tools/Ball League/Create Prototype Scenes")]
    public static void BuildScenes()
    {
        EnsureFolder(ScenesPath);
        BallLeaguePrefabBuilder.BuildPrefabs();

        CreateLobbyScene();
        CreateGameScene();
        AddScenesToBuildSettings();

        AssetDatabase.SaveAssets();
        AssetDatabase.Refresh();
        Debug.Log("[BallLeagueSceneBuilder] Prototype scenes created.");
    }

    [MenuItem("Tools/Ball League/Fix Lobby Button References")]
    public static void FixLobbyButtonReferences()
    {
        Scene currentScene = EditorSceneManager.GetActiveScene();
        bool restoreCurrentScene = currentScene.IsValid() && currentScene.path != LobbyScenePath;

        Scene lobbyScene = EditorSceneManager.OpenScene(LobbyScenePath, OpenSceneMode.Single);

        BallLeagueLauncher launcher = Object.FindObjectOfType<BallLeagueLauncher>();
        Button playButton = FindObjectByName<Button>("PlayButton");
        Button hostButton = FindObjectByName<Button>("HostButton");
        Button joinButton = FindObjectByName<Button>("JoinButton");
        Text statusText = FindObjectByName<Text>("StatusText");
        EventSystem eventSystem = Object.FindObjectOfType<EventSystem>();

        if (launcher == null)
        {
            Debug.LogError("[BallLeagueSceneBuilder] Could not find Launcher in LobbyScene.");
            return;
        }

        if (eventSystem == null)
        {
            GameObject eventSystemObject = new GameObject("EventSystem");
            eventSystem = eventSystemObject.AddComponent<EventSystem>();
        }

        EnsureInputSystemUiModule(eventSystem.gameObject);

        Transform buttonParent = GetLobbyButtonParent(playButton, hostButton, joinButton);
        if (hostButton == null)
        {
            hostButton = CreateButton(buttonParent, "HostButton", "HOST", new Vector2(-70f, -12f), new Vector2(130f, 58f));
        }

        if (joinButton == null)
        {
            joinButton = CreateButton(buttonParent, "JoinButton", "JOIN", new Vector2(70f, -12f), new Vector2(130f, 58f));
        }

        if (playButton != null)
        {
            Object.DestroyImmediate(playButton.gameObject);
        }

        SerializedObject launcherSerialized = new SerializedObject(launcher);
        launcherSerialized.FindProperty("playButton").objectReferenceValue = null;
        launcherSerialized.FindProperty("hostButton").objectReferenceValue = hostButton;
        launcherSerialized.FindProperty("joinButton").objectReferenceValue = joinButton;
        launcherSerialized.FindProperty("statusText").objectReferenceValue = statusText;
        launcherSerialized.ApplyModifiedPropertiesWithoutUndo();

        ConfigureLobbyButton(hostButton, launcher, true);
        ConfigureLobbyButton(joinButton, launcher, false);

        Text[] texts = Object.FindObjectsOfType<Text>();
        foreach (Text text in texts)
        {
            text.raycastTarget = false;
            EditorUtility.SetDirty(text);
        }

        EditorUtility.SetDirty(hostButton);
        EditorUtility.SetDirty(joinButton);
        EditorUtility.SetDirty(launcher);

        EditorSceneManager.MarkSceneDirty(lobbyScene);
        EditorSceneManager.SaveScene(lobbyScene);

        Debug.Log("[BallLeagueSceneBuilder] Lobby Host/Join buttons are linked.");

        if (restoreCurrentScene && !string.IsNullOrEmpty(currentScene.path))
        {
            EditorSceneManager.OpenScene(currentScene.path, OpenSceneMode.Single);
        }
    }

    [MenuItem("Tools/Ball League/Fix GameScene")]
    public static void FixGameScene()
    {
        Scene currentScene = EditorSceneManager.GetActiveScene();
        bool restoreCurrentScene = currentScene.IsValid() && currentScene.path != GameScenePath;

        BallLeaguePrefabBuilder.BuildPrefabs();

        Scene gameScene = EditorSceneManager.OpenScene(GameScenePath, OpenSceneMode.Single);

        EnsureBasicArena();
        EnsureSceneCamera();
        EnsureSceneEventSystem();

        Transform playerOneSpawn = FindOrCreateMarker("PlayerOneSpawn", new Vector3(0f, 1f, -13f), Quaternion.LookRotation(Vector3.forward));
        Transform playerTwoSpawn = FindOrCreateMarker("PlayerTwoSpawn", new Vector3(0f, 1f, 13f), Quaternion.LookRotation(Vector3.back));
        Transform matchBallSpawn = FindOrCreateMarker("MatchBallSpawn", new Vector3(0f, 1.25f, 0f), Quaternion.identity);

        BallLeagueGameManager gameManager = EnsureComponentOnObject<BallLeagueGameManager>("GameManager");
        SerializedObject gameManagerSerialized = new SerializedObject(gameManager);
        gameManagerSerialized.FindProperty("playerOneSpawn").objectReferenceValue = playerOneSpawn;
        gameManagerSerialized.FindProperty("playerTwoSpawn").objectReferenceValue = playerTwoSpawn;
        gameManagerSerialized.ApplyModifiedPropertiesWithoutUndo();
        EditorUtility.SetDirty(gameManager);

        GameObject matchManagerObject = FindOrCreateObject("MatchManager");
        if (matchManagerObject.GetComponent<PhotonView>() == null)
        {
            matchManagerObject.AddComponent<PhotonView>();
        }

        BallLeagueMatchManager matchManager = matchManagerObject.GetComponent<BallLeagueMatchManager>();
        if (matchManager == null)
        {
            matchManager = matchManagerObject.AddComponent<BallLeagueMatchManager>();
        }

        Text timerText = FindObjectByName<Text>("TimerText");
        Text scoreText = FindObjectByName<Text>("ScoreText");
        GameObject winPanel = GameObject.Find("WinPanel");
        GameObject losePanel = GameObject.Find("LosePanel");

        if (timerText == null || scoreText == null)
        {
            GameObject canvasObject = GameObject.Find("GameCanvas");
            if (canvasObject == null)
            {
                canvasObject = CreateCanvas("GameCanvas");
            }

            if (timerText == null)
            {
                timerText = CreateText(canvasObject.transform, "TimerText", "05:00", 28, TextAnchor.MiddleCenter);
                AnchorTop(timerText.rectTransform, new Vector2(0f, -28f), new Vector2(180f, 42f));
            }

            if (scoreText == null)
            {
                scoreText = CreateText(canvasObject.transform, "ScoreText", "0 - 0", 34, TextAnchor.MiddleCenter);
                AnchorTop(scoreText.rectTransform, new Vector2(0f, -74f), new Vector2(180f, 48f));
            }
        }

        SerializedObject matchManagerSerialized = new SerializedObject(matchManager);
        matchManagerSerialized.FindProperty("matchBallSpawn").objectReferenceValue = matchBallSpawn;
        matchManagerSerialized.FindProperty("playerOneSpawn").objectReferenceValue = playerOneSpawn;
        matchManagerSerialized.FindProperty("playerTwoSpawn").objectReferenceValue = playerTwoSpawn;
        matchManagerSerialized.FindProperty("timerText").objectReferenceValue = timerText;
        matchManagerSerialized.FindProperty("scoreText").objectReferenceValue = scoreText;
        matchManagerSerialized.FindProperty("winPanel").objectReferenceValue = winPanel;
        matchManagerSerialized.FindProperty("losePanel").objectReferenceValue = losePanel;
        matchManagerSerialized.ApplyModifiedPropertiesWithoutUndo();
        EditorUtility.SetDirty(matchManager);

        EnsureGoalTrigger("BlueGoalTrigger_PlayerTwoScores", new Vector3(0f, 2f, -17.8f), new Vector3(8f, 4f, 1f), 1, matchManager);
        EnsureGoalTrigger("RedGoalTrigger_PlayerOneScores", new Vector3(0f, 2f, 17.8f), new Vector3(8f, 4f, 1f), 0, matchManager);

        AddScenesToBuildSettings();
        EditorSceneManager.MarkSceneDirty(gameScene);
        EditorSceneManager.SaveScene(gameScene);

        Debug.Log("[BallLeagueSceneBuilder] GameScene fixed.");

        if (restoreCurrentScene && !string.IsNullOrEmpty(currentScene.path))
        {
            EditorSceneManager.OpenScene(currentScene.path, OpenSceneMode.Single);
        }
    }

    private static void CreateLobbyScene()
    {
        Scene scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);

        GameObject camera = new GameObject("Main Camera");
        camera.tag = "MainCamera";
        UnityEngine.Camera cameraComponent = camera.AddComponent<UnityEngine.Camera>();
        cameraComponent.clearFlags = CameraClearFlags.SolidColor;
        cameraComponent.backgroundColor = new Color(0.05f, 0.07f, 0.1f);
        camera.AddComponent<AudioListener>();
        camera.transform.position = new Vector3(0f, 1f, -10f);
        camera.transform.rotation = Quaternion.identity;

        GameObject launcherObject = new GameObject("Launcher");
        BallLeagueLauncher launcher = launcherObject.AddComponent<BallLeagueLauncher>();

        GameObject canvasObject = CreateCanvas("LobbyCanvas");
        GameObject panel = CreatePanel(canvasObject.transform, "Panel", new Color(0.06f, 0.08f, 0.12f, 0.9f));
        SetRect(panel.GetComponent<RectTransform>(), Vector2.zero, new Vector2(420f, 240f), new Vector2(0.5f, 0.5f));

        Text title = CreateText(panel.transform, "TitleText", "BALL LEAGUE", 38, TextAnchor.MiddleCenter);
        SetRect(title.rectTransform, new Vector2(0f, 62f), new Vector2(360f, 64f), new Vector2(0.5f, 0.5f));

        Button hostButton = CreateButton(panel.transform, "HostButton", "HOST", new Vector2(-70f, -12f), new Vector2(130f, 58f));
        Button joinButton = CreateButton(panel.transform, "JoinButton", "JOIN", new Vector2(70f, -12f), new Vector2(130f, 58f));

        Text statusText = CreateText(panel.transform, "StatusText", "Ready", 20, TextAnchor.MiddleCenter);
        SetRect(statusText.rectTransform, new Vector2(0f, -82f), new Vector2(360f, 36f), new Vector2(0.5f, 0.5f));

        SerializedObject launcherSerialized = new SerializedObject(launcher);
        launcherSerialized.FindProperty("hostButton").objectReferenceValue = hostButton;
        launcherSerialized.FindProperty("joinButton").objectReferenceValue = joinButton;
        launcherSerialized.FindProperty("statusText").objectReferenceValue = statusText;
        launcherSerialized.ApplyModifiedPropertiesWithoutUndo();

        ConfigureLobbyButton(hostButton, launcher, true);
        ConfigureLobbyButton(joinButton, launcher, false);

        CreateEventSystem();

        EditorSceneManager.SaveScene(scene, LobbyScenePath);
    }

    private static void CreateGameScene()
    {
        Scene scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);

        Material floorMaterial = CreateMaterial("Arena_Floor", new Color(0.12f, 0.14f, 0.16f));
        Material wallMaterial = CreateMaterial("Arena_Walls", new Color(0.18f, 0.22f, 0.28f));
        Material goalOneMaterial = CreateMaterial("Goal_Blue", new Color(0.05f, 0.35f, 1f));
        Material goalTwoMaterial = CreateMaterial("Goal_Red", new Color(1f, 0.12f, 0.08f));

        CreateDirectionalLight();
        CreateGameCamera();
        CreateArena(floorMaterial, wallMaterial, goalOneMaterial, goalTwoMaterial);

        Transform playerOneSpawn = CreateMarker("PlayerOneSpawn", new Vector3(0f, 1f, -13f), Quaternion.LookRotation(Vector3.forward));
        Transform playerTwoSpawn = CreateMarker("PlayerTwoSpawn", new Vector3(0f, 1f, 13f), Quaternion.LookRotation(Vector3.back));
        Transform matchBallSpawn = CreateMarker("MatchBallSpawn", new Vector3(0f, 1.25f, 0f), Quaternion.identity);

        GameObject gameManagerObject = new GameObject("GameManager");
        BallLeagueGameManager gameManager = gameManagerObject.AddComponent<BallLeagueGameManager>();
        SerializedObject gameManagerSerialized = new SerializedObject(gameManager);
        gameManagerSerialized.FindProperty("playerOneSpawn").objectReferenceValue = playerOneSpawn;
        gameManagerSerialized.FindProperty("playerTwoSpawn").objectReferenceValue = playerTwoSpawn;
        gameManagerSerialized.ApplyModifiedPropertiesWithoutUndo();

        GameObject matchManagerObject = new GameObject("MatchManager");
        matchManagerObject.AddComponent<PhotonView>();
        BallLeagueMatchManager matchManager = matchManagerObject.AddComponent<BallLeagueMatchManager>();

        GameObject canvasObject = CreateCanvas("GameCanvas");
        Text timerText = CreateText(canvasObject.transform, "TimerText", "05:00", 28, TextAnchor.MiddleCenter);
        AnchorTop(timerText.rectTransform, new Vector2(0f, -28f), new Vector2(180f, 42f));

        Text scoreText = CreateText(canvasObject.transform, "ScoreText", "0 - 0", 34, TextAnchor.MiddleCenter);
        AnchorTop(scoreText.rectTransform, new Vector2(0f, -74f), new Vector2(180f, 48f));

        GameObject winPanel = CreateResultPanel(canvasObject.transform, "WinPanel", "YOU WIN");
        GameObject losePanel = CreateResultPanel(canvasObject.transform, "LosePanel", "YOU LOSE");
        winPanel.SetActive(false);
        losePanel.SetActive(false);

        SerializedObject matchManagerSerialized = new SerializedObject(matchManager);
        matchManagerSerialized.FindProperty("matchBallSpawn").objectReferenceValue = matchBallSpawn;
        matchManagerSerialized.FindProperty("playerOneSpawn").objectReferenceValue = playerOneSpawn;
        matchManagerSerialized.FindProperty("playerTwoSpawn").objectReferenceValue = playerTwoSpawn;
        matchManagerSerialized.FindProperty("timerText").objectReferenceValue = timerText;
        matchManagerSerialized.FindProperty("scoreText").objectReferenceValue = scoreText;
        matchManagerSerialized.FindProperty("winPanel").objectReferenceValue = winPanel;
        matchManagerSerialized.FindProperty("losePanel").objectReferenceValue = losePanel;
        matchManagerSerialized.ApplyModifiedPropertiesWithoutUndo();

        CreateGoalTrigger("BlueGoalTrigger_PlayerTwoScores", new Vector3(0f, 2f, -17.8f), new Vector3(8f, 4f, 1f), 1, matchManager);
        CreateGoalTrigger("RedGoalTrigger_PlayerOneScores", new Vector3(0f, 2f, 17.8f), new Vector3(8f, 4f, 1f), 0, matchManager);

        CreateNitroPickupInstance(new Vector3(-8f, 0.35f, 0f));
        CreateNitroPickupInstance(new Vector3(8f, 0.35f, 0f));

        CreateEventSystem();

        EditorSceneManager.SaveScene(scene, GameScenePath);
    }

    private static void CreateArena(Material floorMaterial, Material wallMaterial, Material goalOneMaterial, Material goalTwoMaterial)
    {
        GameObject floor = GameObject.CreatePrimitive(PrimitiveType.Cube);
        floor.name = "ArenaFloor";
        floor.transform.position = Vector3.zero;
        floor.transform.localScale = new Vector3(24f, 0.4f, 36f);
        floor.GetComponent<Renderer>().sharedMaterial = floorMaterial;

        CreateWall("LeftWall", new Vector3(-12.25f, 2f, 0f), new Vector3(0.5f, 4f, 36f), wallMaterial);
        CreateWall("RightWall", new Vector3(12.25f, 2f, 0f), new Vector3(0.5f, 4f, 36f), wallMaterial);
        CreateWall("BlueBackWall", new Vector3(0f, 2f, -18.25f), new Vector3(24f, 4f, 0.5f), wallMaterial);
        CreateWall("RedBackWall", new Vector3(0f, 2f, 18.25f), new Vector3(24f, 4f, 0.5f), wallMaterial);

        CreateGoalFrame("BlueGoalFrame", new Vector3(0f, 1.5f, -17.65f), goalOneMaterial);
        CreateGoalFrame("RedGoalFrame", new Vector3(0f, 1.5f, 17.65f), goalTwoMaterial);
    }

    private static void CreateWall(string name, Vector3 position, Vector3 scale, Material material)
    {
        GameObject wall = GameObject.CreatePrimitive(PrimitiveType.Cube);
        wall.name = name;
        wall.transform.position = position;
        wall.transform.localScale = scale;
        wall.GetComponent<Renderer>().sharedMaterial = material;
    }

    private static void CreateGoalFrame(string name, Vector3 position, Material material)
    {
        GameObject frame = GameObject.CreatePrimitive(PrimitiveType.Cube);
        frame.name = name;
        frame.transform.position = position;
        frame.transform.localScale = new Vector3(8.5f, 3f, 0.15f);
        frame.GetComponent<Renderer>().sharedMaterial = material;
        Object.DestroyImmediate(frame.GetComponent<Collider>());
    }

    private static void CreateGoalTrigger(string name, Vector3 position, Vector3 scale, int scoringPlayerIndex, BallLeagueMatchManager matchManager)
    {
        GameObject trigger = new GameObject(name);
        trigger.transform.position = position;
        BoxCollider collider = trigger.AddComponent<BoxCollider>();
        collider.isTrigger = true;
        collider.size = scale;

        GoalTrigger goalTrigger = trigger.AddComponent<GoalTrigger>();
        SerializedObject serialized = new SerializedObject(goalTrigger);
        serialized.FindProperty("matchManager").objectReferenceValue = matchManager;
        serialized.FindProperty("scoringPlayerIndex").intValue = scoringPlayerIndex;
        serialized.ApplyModifiedPropertiesWithoutUndo();
    }

    private static void EnsureGoalTrigger(string name, Vector3 position, Vector3 scale, int scoringPlayerIndex, BallLeagueMatchManager matchManager)
    {
        GameObject trigger = FindOrCreateObject(name);
        trigger.transform.position = position;

        BoxCollider collider = trigger.GetComponent<BoxCollider>();
        if (collider == null)
        {
            collider = trigger.AddComponent<BoxCollider>();
        }

        collider.isTrigger = true;
        collider.size = scale;

        GoalTrigger goalTrigger = trigger.GetComponent<GoalTrigger>();
        if (goalTrigger == null)
        {
            goalTrigger = trigger.AddComponent<GoalTrigger>();
        }

        SerializedObject serialized = new SerializedObject(goalTrigger);
        serialized.FindProperty("matchManager").objectReferenceValue = matchManager;
        serialized.FindProperty("scoringPlayerIndex").intValue = scoringPlayerIndex;
        serialized.ApplyModifiedPropertiesWithoutUndo();
        EditorUtility.SetDirty(goalTrigger);
    }

    private static Transform CreateMarker(string name, Vector3 position, Quaternion rotation)
    {
        GameObject marker = new GameObject(name);
        marker.transform.position = position;
        marker.transform.rotation = rotation;
        return marker.transform;
    }

    private static Transform FindOrCreateMarker(string name, Vector3 position, Quaternion rotation)
    {
        GameObject marker = GameObject.Find(name);
        if (marker == null)
        {
            marker = new GameObject(name);
        }

        marker.transform.position = position;
        marker.transform.rotation = rotation;
        return marker.transform;
    }

    private static GameObject FindOrCreateObject(string name)
    {
        GameObject gameObject = GameObject.Find(name);
        return gameObject != null ? gameObject : new GameObject(name);
    }

    private static T EnsureComponentOnObject<T>(string objectName) where T : Component
    {
        GameObject gameObject = FindOrCreateObject(objectName);
        T component = gameObject.GetComponent<T>();
        return component != null ? component : gameObject.AddComponent<T>();
    }

    private static void EnsureSceneCamera()
    {
        UnityEngine.Camera camera = UnityEngine.Camera.main;
        GameObject cameraObject;

        if (camera == null)
        {
            cameraObject = new GameObject("Main Camera");
            cameraObject.tag = "MainCamera";
            camera = cameraObject.AddComponent<UnityEngine.Camera>();
            cameraObject.AddComponent<AudioListener>();
        }
        else
        {
            cameraObject = camera.gameObject;
        }

        camera.fieldOfView = 65f;
        if (cameraObject.GetComponent<ThirdPersonBallCamera>() == null)
        {
            cameraObject.AddComponent<ThirdPersonBallCamera>();
        }

        cameraObject.transform.position = new Vector3(0f, 7f, -12f);
        cameraObject.transform.rotation = Quaternion.Euler(28f, 0f, 0f);
        EditorUtility.SetDirty(cameraObject);
    }

    private static void EnsureSceneEventSystem()
    {
        EventSystem eventSystem = Object.FindObjectOfType<EventSystem>();
        if (eventSystem == null)
        {
            GameObject eventSystemObject = new GameObject("EventSystem");
            eventSystem = eventSystemObject.AddComponent<EventSystem>();
        }

        EnsureInputSystemUiModule(eventSystem.gameObject);
    }

    private static void EnsureBasicArena()
    {
        Material floorMaterial = CreateMaterial("Arena_Floor", new Color(0.12f, 0.14f, 0.16f));
        Material wallMaterial = CreateMaterial("Arena_Walls", new Color(0.18f, 0.22f, 0.28f));

        EnsureCube("ArenaFloor", Vector3.zero, new Vector3(24f, 0.4f, 36f), floorMaterial, true);
        EnsureCube("LeftWall", new Vector3(-12.25f, 2f, 0f), new Vector3(0.5f, 4f, 36f), wallMaterial, true);
        EnsureCube("RightWall", new Vector3(12.25f, 2f, 0f), new Vector3(0.5f, 4f, 36f), wallMaterial, true);
        EnsureCube("BlueBackWall", new Vector3(0f, 2f, -18.25f), new Vector3(24f, 4f, 0.5f), wallMaterial, true);
        EnsureCube("RedBackWall", new Vector3(0f, 2f, 18.25f), new Vector3(24f, 4f, 0.5f), wallMaterial, true);

        if (Object.FindObjectOfType<Light>() == null)
        {
            CreateDirectionalLight();
        }
    }

    private static void EnsureCube(string name, Vector3 position, Vector3 scale, Material material, bool solidCollider)
    {
        GameObject cube = GameObject.Find(name);
        if (cube == null)
        {
            cube = GameObject.CreatePrimitive(PrimitiveType.Cube);
            cube.name = name;
        }

        cube.transform.position = position;
        cube.transform.localScale = scale;

        Renderer renderer = cube.GetComponent<Renderer>();
        if (renderer != null)
        {
            renderer.sharedMaterial = material;
        }

        Collider collider = cube.GetComponent<Collider>();
        if (solidCollider && collider == null)
        {
            cube.AddComponent<BoxCollider>();
        }
        else if (!solidCollider && collider != null)
        {
            Object.DestroyImmediate(collider);
        }

        EditorUtility.SetDirty(cube);
    }

    private static void CreateDirectionalLight()
    {
        GameObject lightObject = new GameObject("Directional Light");
        Light light = lightObject.AddComponent<Light>();
        light.type = LightType.Directional;
        light.intensity = 1.2f;
        lightObject.transform.rotation = Quaternion.Euler(50f, -30f, 0f);
    }

    private static void CreateGameCamera()
    {
        GameObject camera = new GameObject("Main Camera");
        camera.tag = "MainCamera";
        UnityEngine.Camera cameraComponent = camera.AddComponent<UnityEngine.Camera>();
        cameraComponent.fieldOfView = 65f;
        camera.AddComponent<AudioListener>();
        camera.AddComponent<ThirdPersonBallCamera>();
        camera.transform.position = new Vector3(0f, 7f, -12f);
        camera.transform.rotation = Quaternion.Euler(28f, 0f, 0f);
    }

    private static GameObject CreateCanvas(string name)
    {
        GameObject canvasObject = new GameObject(name);
        Canvas canvas = canvasObject.AddComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        CanvasScaler scaler = canvasObject.AddComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1920f, 1080f);
        canvasObject.AddComponent<GraphicRaycaster>();
        return canvasObject;
    }

    private static GameObject CreatePanel(Transform parent, string name, Color color)
    {
        GameObject panel = new GameObject(name);
        panel.transform.SetParent(parent, false);
        Image image = panel.AddComponent<Image>();
        image.color = color;
        return panel;
    }

    private static Text CreateText(Transform parent, string name, string value, int fontSize, TextAnchor alignment)
    {
        GameObject textObject = new GameObject(name);
        textObject.transform.SetParent(parent, false);
        Text text = textObject.AddComponent<Text>();
        text.text = value;
        text.font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
        text.fontSize = fontSize;
        text.alignment = alignment;
        text.color = Color.white;
        return text;
    }

    private static Button CreateButton(Transform parent, string name, string label, Vector2 position, Vector2 size)
    {
        GameObject buttonObject = new GameObject(name);
        buttonObject.transform.SetParent(parent, false);
        Image image = buttonObject.AddComponent<Image>();
        image.color = new Color(0.08f, 0.45f, 1f);
        Button button = buttonObject.AddComponent<Button>();
        SetRect(buttonObject.GetComponent<RectTransform>(), position, size, new Vector2(0.5f, 0.5f));

        Text text = CreateText(buttonObject.transform, "Text", label, 24, TextAnchor.MiddleCenter);
        text.raycastTarget = false;
        Stretch(text.rectTransform);
        buttonObject.AddComponent<LobbyPlayButtonRelay>();
        return button;
    }

    private static Transform GetLobbyButtonParent(Button playButton, Button hostButton, Button joinButton)
    {
        if (hostButton != null)
        {
            return hostButton.transform.parent;
        }

        if (joinButton != null)
        {
            return joinButton.transform.parent;
        }

        if (playButton != null)
        {
            return playButton.transform.parent;
        }

        GameObject panel = GameObject.Find("Panel");
        return panel != null ? panel.transform : Object.FindObjectOfType<Canvas>().transform;
    }

    private static void ConfigureLobbyButton(Button button, BallLeagueLauncher launcher, bool isHost)
    {
        button.onClick.RemoveAllListeners();

        if (isHost)
        {
            UnityEditor.Events.UnityEventTools.AddPersistentListener(button.onClick, launcher.Host);
        }
        else
        {
            UnityEditor.Events.UnityEventTools.AddPersistentListener(button.onClick, launcher.Join);
        }

        Image buttonImage = button.GetComponent<Image>();
        if (buttonImage != null)
        {
            buttonImage.raycastTarget = true;
            button.targetGraphic = buttonImage;
            EditorUtility.SetDirty(buttonImage);
        }

        LobbyPlayButtonRelay relay = button.GetComponent<LobbyPlayButtonRelay>();
        if (relay == null)
        {
            relay = button.gameObject.AddComponent<LobbyPlayButtonRelay>();
        }

        SerializedObject relaySerialized = new SerializedObject(relay);
        relaySerialized.FindProperty("launcher").objectReferenceValue = launcher;
        relaySerialized.FindProperty("action").enumValueIndex = isHost ? 0 : 1;
        relaySerialized.ApplyModifiedPropertiesWithoutUndo();

        EditorUtility.SetDirty(relay);
        EditorUtility.SetDirty(button);
    }

    private static GameObject CreateResultPanel(Transform parent, string name, string label)
    {
        GameObject panel = CreatePanel(parent, name, new Color(0.02f, 0.03f, 0.04f, 0.88f));
        Stretch(panel.GetComponent<RectTransform>());
        Text text = CreateText(panel.transform, "Text", label, 64, TextAnchor.MiddleCenter);
        Stretch(text.rectTransform);
        return panel;
    }

    private static void CreateEventSystem()
    {
        GameObject eventSystem = new GameObject("EventSystem");
        eventSystem.AddComponent<EventSystem>();
        EnsureInputSystemUiModule(eventSystem);
    }

    private static void EnsureInputSystemUiModule(GameObject eventSystemObject)
    {
        StandaloneInputModule oldModule = eventSystemObject.GetComponent<StandaloneInputModule>();
        if (oldModule != null)
        {
            Object.DestroyImmediate(oldModule);
        }

        InputSystemUIInputModule inputModule = eventSystemObject.GetComponent<InputSystemUIInputModule>();
        if (inputModule == null)
        {
            inputModule = eventSystemObject.AddComponent<InputSystemUIInputModule>();
        }

        inputModule.AssignDefaultActions();
        EditorUtility.SetDirty(inputModule);
    }

    private static T FindObjectByName<T>(string objectName) where T : Component
    {
        GameObject gameObject = GameObject.Find(objectName);
        return gameObject != null ? gameObject.GetComponent<T>() : null;
    }

    private static void CreateNitroPickupInstance(Vector3 position)
    {
        GameObject prefab = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/Resources/NitroPickup.prefab");
        if (prefab == null)
        {
            return;
        }

        GameObject pickup = (GameObject)PrefabUtility.InstantiatePrefab(prefab);
        pickup.transform.position = position;
    }

    private static void AddScenesToBuildSettings()
    {
        EditorBuildSettings.scenes = new[]
        {
            new EditorBuildSettingsScene(LobbyScenePath, true),
            new EditorBuildSettingsScene(GameScenePath, true)
        };
    }

    private static Material CreateMaterial(string name, Color color)
    {
        const string materialsPath = "Assets/BallLeague/Materials";
        EnsureFolder(materialsPath);

        string path = materialsPath + "/" + name + ".mat";
        Material material = AssetDatabase.LoadAssetAtPath<Material>(path);
        if (material == null)
        {
            material = new Material(Shader.Find("Universal Render Pipeline/Lit"));
            if (material.shader == null)
            {
                material.shader = Shader.Find("Standard");
            }

            AssetDatabase.CreateAsset(material, path);
        }

        material.color = color;
        EditorUtility.SetDirty(material);
        return material;
    }

    private static void SetRect(RectTransform rect, Vector2 anchoredPosition, Vector2 size, Vector2 anchor)
    {
        rect.anchorMin = anchor;
        rect.anchorMax = anchor;
        rect.pivot = new Vector2(0.5f, 0.5f);
        rect.anchoredPosition = anchoredPosition;
        rect.sizeDelta = size;
    }

    private static void AnchorTop(RectTransform rect, Vector2 anchoredPosition, Vector2 size)
    {
        rect.anchorMin = new Vector2(0.5f, 1f);
        rect.anchorMax = new Vector2(0.5f, 1f);
        rect.pivot = new Vector2(0.5f, 1f);
        rect.anchoredPosition = anchoredPosition;
        rect.sizeDelta = size;
    }

    private static void Stretch(RectTransform rect)
    {
        rect.anchorMin = Vector2.zero;
        rect.anchorMax = Vector2.one;
        rect.offsetMin = Vector2.zero;
        rect.offsetMax = Vector2.zero;
    }

    private static void EnsureFolder(string path)
    {
        if (AssetDatabase.IsValidFolder(path))
        {
            return;
        }

        string parent = System.IO.Path.GetDirectoryName(path).Replace("\\", "/");
        string folder = System.IO.Path.GetFileName(path);
        AssetDatabase.CreateFolder(parent, folder);
    }
}
