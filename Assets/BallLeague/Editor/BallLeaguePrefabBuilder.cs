using System.Collections.Generic;
using BallLeague.Match;
using BallLeague.Player;
using Photon.Pun;
using UnityEditor;
using UnityEngine;

public static class BallLeaguePrefabBuilder
{
    private const string ResourcesPath = "Assets/Resources";
    private const string MaterialsPath = "Assets/BallLeague/Materials";

    [MenuItem("Tools/Ball League/Create Prototype Prefabs")]
    public static void BuildPrefabs()
    {
        EnsureFolder("Assets/BallLeague");
        EnsureFolder(ResourcesPath);
        EnsureFolder(MaterialsPath);

        Material playerMaterial = CreateMaterial("BallPlayer_Blue", new Color(0.1f, 0.45f, 1f));
        Material ballMaterial = CreateMaterial("MatchBall_White", new Color(0.92f, 0.92f, 0.86f));
        Material nitroMaterial = CreateMaterial("NitroPickup_Yellow", new Color(1f, 0.75f, 0.08f));

        CreateBallPlayerPrefab(playerMaterial);
        CreateMatchBallPrefab(ballMaterial);
        CreateNitroPickupPrefab(nitroMaterial);

        AssetDatabase.SaveAssets();
        AssetDatabase.Refresh();
        Debug.Log("[BallLeaguePrefabBuilder] Prefabs created.");
    }

    private static void CreateBallPlayerPrefab(Material material)
    {
        GameObject root = GameObject.CreatePrimitive(PrimitiveType.Sphere);
        root.name = "BallPlayer";
        root.transform.localScale = Vector3.one * 1.6f;

        Renderer renderer = root.GetComponent<Renderer>();
        renderer.sharedMaterial = material;

        Rigidbody body = root.AddComponent<Rigidbody>();
        body.mass = 2f;
        body.linearDamping = 0.15f;
        body.angularDamping = 0.05f;
        body.collisionDetectionMode = CollisionDetectionMode.ContinuousDynamic;
        body.interpolation = RigidbodyInterpolation.Interpolate;

        SphereCollider collider = root.GetComponent<SphereCollider>();
        collider.sharedMaterial = CreatePhysicsMaterial("BallPlayer_Physics", 0.15f, 0.8f);

        PhotonView photonView = root.AddComponent<PhotonView>();
        BallPlayerController controller = root.AddComponent<BallPlayerController>();
        root.AddComponent<PlayerCollisionExplosion>();

        photonView.Synchronization = ViewSynchronization.UnreliableOnChange;
        photonView.observableSearch = PhotonView.ObservableSearch.Manual;
        photonView.ObservedComponents = new List<Component> { controller };

        SavePrefab(root, ResourcesPath + "/BallPlayer.prefab");
    }

    private static void CreateMatchBallPrefab(Material material)
    {
        GameObject root = GameObject.CreatePrimitive(PrimitiveType.Sphere);
        root.name = "MatchBall";
        root.transform.localScale = Vector3.one * 2.25f;

        Renderer renderer = root.GetComponent<Renderer>();
        renderer.sharedMaterial = material;

        Rigidbody body = root.AddComponent<Rigidbody>();
        body.mass = 5f;
        body.linearDamping = 0.08f;
        body.angularDamping = 0.03f;
        body.collisionDetectionMode = CollisionDetectionMode.ContinuousDynamic;
        body.interpolation = RigidbodyInterpolation.Interpolate;

        SphereCollider collider = root.GetComponent<SphereCollider>();
        collider.sharedMaterial = CreatePhysicsMaterial("MatchBall_Physics", 0.1f, 0.65f);

        PhotonView photonView = root.AddComponent<PhotonView>();
        MatchBallController controller = root.AddComponent<MatchBallController>();

        photonView.Synchronization = ViewSynchronization.UnreliableOnChange;
        photonView.observableSearch = PhotonView.ObservableSearch.Manual;
        photonView.ObservedComponents = new List<Component> { controller };

        SavePrefab(root, ResourcesPath + "/MatchBall.prefab");
    }

    private static void CreateNitroPickupPrefab(Material material)
    {
        GameObject root = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
        root.name = "NitroPickup";
        root.transform.localScale = new Vector3(1.25f, 0.2f, 1.25f);

        Renderer renderer = root.GetComponent<Renderer>();
        renderer.sharedMaterial = material;

        Collider pickupCollider = root.GetComponent<Collider>();
        pickupCollider.isTrigger = true;

        PhotonView photonView = root.AddComponent<PhotonView>();
        root.AddComponent<NitroPickup>();

        photonView.Synchronization = ViewSynchronization.Off;
        photonView.observableSearch = PhotonView.ObservableSearch.Manual;
        photonView.ObservedComponents = new List<Component>();

        SavePrefab(root, ResourcesPath + "/NitroPickup.prefab");
    }

    private static Material CreateMaterial(string name, Color color)
    {
        string path = MaterialsPath + "/" + name + ".mat";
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

    private static PhysicsMaterial CreatePhysicsMaterial(string name, float dynamicFriction, float bounciness)
    {
        string path = MaterialsPath + "/" + name + ".physicMaterial";
        PhysicsMaterial material = AssetDatabase.LoadAssetAtPath<PhysicsMaterial>(path);

        if (material == null)
        {
            material = new PhysicsMaterial(name);
            AssetDatabase.CreateAsset(material, path);
        }

        material.dynamicFriction = dynamicFriction;
        material.staticFriction = dynamicFriction;
        material.bounciness = bounciness;
        material.frictionCombine = PhysicsMaterialCombine.Minimum;
        material.bounceCombine = PhysicsMaterialCombine.Average;
        EditorUtility.SetDirty(material);
        return material;
    }

    private static void SavePrefab(GameObject root, string path)
    {
        PrefabUtility.SaveAsPrefabAsset(root, path);
        Object.DestroyImmediate(root);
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
