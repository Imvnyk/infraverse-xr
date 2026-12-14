using System.Collections.Generic;
using System.IO;
using InfraVerseXR.Gameplay;
using InfraVerseXR.Unity;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

// Construit la scène de démo : une salle de data center avec les deux scénarios et un technicien jouable.
// - Automatique à l'ouverture du projet (si la scène n'existe pas, ou date d'une version plus ancienne).
// - Menu InfraVerse > Reconstruire la scène de démo, pour la refaire à neuf.
//
// Disposition (vue de l'entrée, en regardant vers +Z) :
//   Salle 1 — MISSION 1 « Panne informatique »
//     z = -6.5  mur avant, poste de supervision à gauche, servante et cartons à droite, Sara vous accueille
//     z =  1.5  rangée du scénario 1 (panne)      : WEB, API, DB, BACKUP
//     z =  7    cloison + porte coulissante (verrouillée jusqu'à la réussite de la mission 1)
//   Salle 2 — MISSION 2 « Cybersécurité »
//     z = 13.5  rangée du scénario 2 (ransomware) : WEB, API, DB, BACKUP
//     z = 20.5  mur du fond : baies, climatiseurs, mur d'écrans de supervision
//
// Modèles 3D (Sketchfab, etc.) : déposez-les dans Assets/InfraVerse/Models puis reconstruisez la scène.
//   Serveur*.glb/.fbx  → remplace les baies   ·  Guide*  → remplace Sara  ·  Technicien*  → remplace le technicien
//   Suffixe _r90 / _r180 / _r270 dans le nom du fichier pour tourner le modèle (ex. Serveur_r180.glb).
[InitializeOnLoad]
public static class InfraVerseDemoSceneBuilder
{
    private const string ScenePath = "Assets/Scenes/InfraVerseDemo.unity";
    private const string MaterialFolder = "Assets/InfraVerse/Materials";
    private const string TextureFolder = "Assets/InfraVerse/Textures";
    private const string VersionKey = "InfraVerseDemoSceneVersion";
    private const int SceneVersion = 19;   // 17 : décor mural avec les modèles Models/Decor
   //   // 16 : technicien riggé (marche), Sara immobile   // 14 : lignes jaunes retirées, Sara = female-worker, technicien = worker
   //   // 11 : optimisations (décor léger, ombres, lumières)   // 8 : modèle de baie importé (Models/Serveur*)   // … 5 : enseignes · 6 : deux salles + narration + modèles

    private const float HalfX = 11f, ZMin = -6.5f, ZMax = 20.5f, Height = 4.8f, PartZ = 7f, DoorHalf = 1.3f;
    private const float CyberZ = 13.5f, InfraZ = 1.5f;
    private const string ModelFolder = "Assets/InfraVerse/Models";
    private const float RackW = 1.2f, RackH = 2.2f, RackD = 1.0f;
    private const float CableY = 2.45f;

    private static readonly string[] Ids = { "WEB", "API", "DB", "BACKUP" };
    private static readonly float[] Xs = { -5.25f, -1.75f, 1.75f, 5.25f };

    private class Mats
    {
        public Material floor = null!, wall = null!, ceiling = null!, lightPanel = null!, trim = null!, skirting = null!;
        public Material frame = null!, frameCyber = null!, frameBackup = null!, frameInfra = null!, door = null!;
        public Material status = null!, statusInfra = null!, beacon = null!, plate = null!, cable = null!, packet = null!;
        public Material cyanLine = null!, amberLine = null!, yellow = null!, dark = null!, metal = null!, crac = null!;
        public Material screen = null!, screenFrame = null!, desk = null!, red = null!, exitGreen = null!, cardboard = null!;
        public Material tray = null!, cableBundle = null!;
    }

    private static readonly List<Light> CeilingLights = new List<Light>();
    private static readonly List<Renderer> CeilingPanels = new List<Renderer>();

    private struct Rack
    {
        public GameObject root;
        public Renderer[] strips;
        public Renderer beacon;
        public Light alarm;
    }

    static InfraVerseDemoSceneBuilder()
    {
        EditorApplication.delayCall += () =>
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode) return;
            if (File.Exists(ScenePath) && EditorPrefs.GetInt(VersionKey, 1) >= SceneVersion) return;
            Build();
        };
    }

    [MenuItem("InfraVerse/Reconstruire la scène de démo")]
    public static void Build()
    {
        Directory.CreateDirectory("Assets/Scenes");
        var scene = EditorSceneManager.NewScene(NewSceneSetup.DefaultGameObjects, NewSceneMode.Single);
        Mats m = CreateMaterials();
        SetupLighting();
        CeilingLights.Clear();
        CeilingPanels.Clear();
        ModelCache.Clear();
        CombinedCache.Clear();
        EnsureModelFolder();

        var env = new GameObject("Environnement").transform;
        BuildRoom(env, m);
        BuildCeiling(env, m);
        BuildDecorRacks(env, m);
        BuildProps(env, m);

        // ---------- Scénario 2 : ransomware ----------
        var cyber = new GameObject("CyberScenario").AddComponent<CyberScenarioBehaviour>();
        Set(cyber, "tickSeconds", 5f);
        SetBool(cyber, "startOnPlay", false);   // démarré par la narration (MissionFlow)
        var cyberRoot = new GameObject("Scenario2_Ransomware").transform;
        ZoneOutline(cyberRoot, CyberZ, m.cyanLine);
        HangingSign(cyberRoot, "SCÉNARIO 2 · RANSOMWARE SIMULÉ", CyberZ - 1.5f, new Color(0.45f, 0.92f, 1f), m);
        Rack[] cyberRacks = new Rack[Ids.Length];
        for (int i = 0; i < Ids.Length; i++)
        {
            Material frame = Ids[i] == "BACKUP" ? m.frameBackup : m.frameCyber;
            cyberRacks[i] = InteractiveRack(cyberRoot, "S2_" + Ids[i], Ids[i], new Vector3(Xs[i], 0f, CyberZ), frame, m.status, m);
        }
        for (int i = 0; i < Ids.Length; i++)
        {
            Renderer? cableRenderer = i < Ids.Length - 1
                ? Cable(cyberRoot, "S2_Cable_" + Ids[i], CyberZ, Xs[i], Xs[i + 1], cyber, null, Ids[i], Ids[i + 1], m)
                : null;

            Renderer? backupIndicator = null;
            if (Ids[i] == "BACKUP")
            {
                GameObject vault = Prim(cyberRacks[i].root.transform, PrimitiveType.Sphere, "IndicateurSauvegarde",
                    new Vector3(-RackW / 2f + 0.22f, RackH + 0.2f, 0.15f), Vector3.one * 0.3f, m.beacon);
                NoCollider(vault);
                backupIndicator = vault.GetComponent<Renderer>();
            }

            var so = new SerializedObject(cyberRacks[i].root.AddComponent<CyberServerVisual>());
            so.FindProperty("serverId").stringValue = Ids[i];
            so.FindProperty("scenario").objectReferenceValue = cyber;
            SerializedProperty list = so.FindProperty("statusRenderers");
            list.arraySize = cyberRacks[i].strips.Length;
            for (int k = 0; k < cyberRacks[i].strips.Length; k++)
                list.GetArrayElementAtIndex(k).objectReferenceValue = cyberRacks[i].strips[k];
            so.FindProperty("cableRenderer").objectReferenceValue = cableRenderer;
            so.FindProperty("backupIndicator").objectReferenceValue = backupIndicator;
            so.FindProperty("offlineDimming").floatValue = 0.45f;
            so.ApplyModifiedPropertiesWithoutUndo();

            Alarm(cyberRacks[i], Ids[i], cyber, null);
        }

        // ---------- Scénario 1 : panne d'infrastructure ----------
        var infra = new GameObject("InfrastructureScenario").AddComponent<InfrastructureScenarioBehaviour>();
        SetBool(infra, "startOnPlay", false);
        var infraRoot = new GameObject("Scenario1_Panne").transform;
        HangingSign(infraRoot, "SCÉNARIO 1 · PANNE DE LA BASE DE DONNÉES", InfraZ - 1.5f, new Color(1f, 0.82f, 0.35f), m);
        for (int i = 0; i < Ids.Length; i++)
        {
            Rack rack = InteractiveRack(infraRoot, "S1_" + Ids[i], Ids[i], new Vector3(Xs[i], 0f, InfraZ), m.frameInfra, m.statusInfra, m);

            var so = new SerializedObject(rack.root.AddComponent<InfrastructureServerVisual>());
            so.FindProperty("serverId").stringValue = Ids[i];
            so.FindProperty("scenario").objectReferenceValue = infra;
            so.FindProperty("serverRenderer").objectReferenceValue = rack.strips[0];
            SerializedProperty extra = so.FindProperty("extraRenderers");
            extra.arraySize = rack.strips.Length - 1;
            for (int k = 1; k < rack.strips.Length; k++)
                extra.GetArrayElementAtIndex(k - 1).objectReferenceValue = rack.strips[k];
            so.FindProperty("runningColor").colorValue = new Color(0.2f, 0.9f, 0.35f);
            so.FindProperty("degradedColor").colorValue = new Color(1f, 0.82f, 0.1f);
            so.FindProperty("offlineColor").colorValue = new Color(0.95f, 0.1f, 0.08f);
            so.FindProperty("recoveringColor").colorValue = new Color(0.2f, 0.5f, 1f);
            so.ApplyModifiedPropertiesWithoutUndo();

            Alarm(rack, Ids[i], null, infra);
        }
        // Dépendances : WEB -> API -> DB (les paquets montrent qui répond à qui).
        Cable(infraRoot, "S1_Lien_WEB_API", InfraZ, Xs[0], Xs[1], null, infra, "WEB", "API", m);
        Cable(infraRoot, "S1_Lien_API_DB", InfraZ, Xs[1], Xs[2], null, infra, "API", "DB", m);

        // ---------- Mur de supervision (salle 2) + porte entre les deux salles ----------
        SupervisionWall(env, cyber, infra, m);
        MissionDoor door = BuildDoor(env, m);

        // ---------- Technicien + caméra ----------
        TechnicianAvatar avatar = BuildTechnician(new Vector3(0f, 0.05f, -4.6f));
        Camera cam = Camera.main;
        if (cam != null)
        {
            cam.clearFlags = CameraClearFlags.SolidColor;
            cam.backgroundColor = new Color(0.02f, 0.025f, 0.035f);
            cam.fieldOfView = 60f;
            cam.nearClipPlane = 0.1f;
            var rig = cam.gameObject.AddComponent<ThirdPersonCamera>();
            rig.target = avatar.transform;
            rig.yaw = 0f;
            rig.pitch = 5f;
            rig.distance = 5.5f;
            rig.overviewCenter = new Vector3(0f, 0f, InfraZ);
            rig.overviewOffset = new Vector3(0f, 4.2f, -7.5f);
            cam.transform.position = avatar.transform.position + new Vector3(0f, 3.4f, -1.8f);
            cam.transform.LookAt(avatar.transform.position + Vector3.up * 1.5f);
            avatar.cameraRig = rig;
        }

        var interaction = new GameObject("TechnicianInteraction").AddComponent<TechnicianInteraction>();
        interaction.avatar = avatar;
        interaction.cyber = cyber;
        interaction.infrastructure = infra;
        interaction.infraZoneZ = PartZ;
        interaction.infraInFront = true;

        // ---------- Narration : Sara, dialogues, porte, ambiance ----------
        GuideNPC guide = BuildGuide(new Vector3(-1.5f, 0f, -1.7f), 150f);
        guide.lookTarget = cam != null ? cam.transform : null;
        var spot2 = new GameObject("Sara_Mission2").transform;
        spot2.position = new Vector3(-2.2f, 0f, PartZ + 2.2f);
        spot2.rotation = Quaternion.Euler(0f, 180f, 0f);
        door.player = avatar.transform;

        var flowGo = new GameObject("Narration");
        var ui = flowGo.AddComponent<DialogueUI>();
        ui.portraitCamera = guide.portraitCamera;
        guide.dialogue = ui;
        var flow = flowGo.AddComponent<MissionFlow>();
        flow.infrastructure = infra;
        flow.cyber = cyber;
        flow.avatar = avatar;
        flow.cameraRig = cam != null ? cam.GetComponent<ThirdPersonCamera>() : null;
        flow.ui = ui;
        flow.door = door;
        flow.guide = guide;
        flow.guideSpotMission2 = spot2;
        flow.mission2EnterZ = PartZ + 1.3f;
        flowGo.AddComponent<PerformanceHUD>();
        var atmosphere = flowGo.AddComponent<AmbientAtmosphere>();
        atmosphere.flickerLights = CeilingLights.Count >= 8
            ? new[] { CeilingLights[0], CeilingLights[5] }
            : CeilingLights.ToArray();
        atmosphere.flickerPanels = CeilingPanels.Count >= 12
            ? new[] { CeilingPanels[1], CeilingPanels[9] }
            : new Renderer[0];

        // ---------- Panneau de test (F1), masqué par défaut ----------
        var panelSo = new SerializedObject(new GameObject("PanneauDeTest").AddComponent<ScenarioDebugPanel>());
        panelSo.FindProperty("cyber").objectReferenceValue = cyber;
        panelSo.FindProperty("infrastructure").objectReferenceValue = infra;
        panelSo.FindProperty("visible").boolValue = false;
        panelSo.ApplyModifiedPropertiesWithoutUndo();

        EditorSceneManager.SaveScene(scene, ScenePath);
        EditorBuildSettings.scenes = new[] { new EditorBuildSettingsScene(ScenePath, true) };
        EditorPrefs.SetInt(VersionKey, SceneVersion);
        AssetDatabase.SaveAssets();
        Debug.Log("[InfraVerse] Data center prêt (2 salles + narration) : " + ScenePath + ". Appuie sur Play.");
    }

    // ================================================================ Lumière

    private static void SetupLighting()
    {
        RenderSettings.ambientMode = UnityEngine.Rendering.AmbientMode.Flat;
        RenderSettings.ambientLight = new Color(0.22f, 0.25f, 0.32f);
        RenderSettings.fog = true;
        RenderSettings.fogMode = FogMode.Linear;
        RenderSettings.fogColor = new Color(0.03f, 0.04f, 0.06f);
        RenderSettings.fogStartDistance = 18f;
        RenderSettings.fogEndDistance = 45f;
        // Performance : 4 lumières calculées par pixel au plus par objet (les autres par sommet), ombres courtes.
        QualitySettings.pixelLightCount = 4;
        QualitySettings.shadowDistance = 18f;
        QualitySettings.shadowCascades = 1;

        foreach (Light l in Object.FindObjectsByType<Light>())
        {
            if (l.type != LightType.Directional) continue;
            l.intensity = 0.35f;
            l.color = new Color(0.75f, 0.85f, 1f);
            l.shadows = LightShadows.Hard;
            l.transform.rotation = Quaternion.Euler(60f, -25f, 0f);
        }
    }

    // ================================================================ Salle

    private static void BuildRoom(Transform env, Mats m)
    {
        float w = HalfX * 2f, d = ZMax - ZMin, cz = (ZMax + ZMin) / 2f;
        var room = new GameObject("Salle").transform;
        room.SetParent(env, false);

        Material floor = Tiled(m.floor, "SolTechnique", new Vector2(w / 0.6f, d / 0.6f));
        Block(room, "Sol", new Vector3(0f, -0.1f, cz), new Vector3(w, 0.2f, d), floor);

        Material wallBack = Tiled(m.wall, "MurFond", new Vector2(w / 1.2f, Height / 1.2f));
        Material wallSide = Tiled(m.wall, "MurCote", new Vector2(d / 1.2f, Height / 1.2f));
        Block(room, "Mur_Fond", new Vector3(0f, Height / 2f, ZMax + 0.25f), new Vector3(w + 1f, Height, 0.5f), wallBack);
        Block(room, "Mur_Gauche", new Vector3(-HalfX - 0.25f, Height / 2f, cz), new Vector3(0.5f, Height, d), wallSide);
        Block(room, "Mur_Droit", new Vector3(HalfX + 0.25f, Height / 2f, cz), new Vector3(0.5f, Height, d), wallSide);

        // Mur avant avec porte (3 m) au centre.
        float seg = (w - 3f) / 2f;
        Block(room, "Mur_Avant_G", new Vector3(-1.5f - seg / 2f, Height / 2f, ZMin - 0.25f), new Vector3(seg + 0.5f, Height, 0.5f), wallBack);
        Block(room, "Mur_Avant_D", new Vector3(1.5f + seg / 2f, Height / 2f, ZMin - 0.25f), new Vector3(seg + 0.5f, Height, 0.5f), wallBack);
        Block(room, "Linteau", new Vector3(0f, 3.6f, ZMin - 0.25f), new Vector3(3f, 2.4f, 0.5f), wallBack);
        Block(room, "Porte", new Vector3(0f, 1.2f, ZMin - 0.45f), new Vector3(3f, 2.4f, 0.1f), m.metal);
        NoCollider(Block(room, "Cadre_G", new Vector3(-1.55f, 1.2f, ZMin + 0.02f), new Vector3(0.1f, 2.4f, 0.08f), m.dark));
        NoCollider(Block(room, "Cadre_D", new Vector3(1.55f, 1.2f, ZMin + 0.02f), new Vector3(0.1f, 2.4f, 0.08f), m.dark));
        NoCollider(Block(room, "Cadre_H", new Vector3(0f, 2.42f, ZMin + 0.02f), new Vector3(3.2f, 0.1f, 0.08f), m.dark));

        // Cloison entre les deux salles, avec l'ouverture de la porte de mission au centre.
        float half = (w - DoorHalf * 2f) / 2f;
        Block(room, "Cloison_G", new Vector3(-DoorHalf - half / 2f, Height / 2f, PartZ), new Vector3(half, Height, 0.4f), wallBack);
        Block(room, "Cloison_D", new Vector3(DoorHalf + half / 2f, Height / 2f, PartZ), new Vector3(half, Height, 0.4f), wallBack);
        Block(room, "Cloison_Linteau", new Vector3(0f, 2.55f + (Height - 2.55f) / 2f, PartZ), new Vector3(DoorHalf * 2f, Height - 2.55f, 0.4f), wallBack);
        NoCollider(Block(room, "Lisere_Cloison_A", new Vector3(0f, 4.4f, PartZ - 0.22f), new Vector3(w, 0.08f, 0.04f), m.trim));
        NoCollider(Block(room, "Lisere_Cloison_B", new Vector3(0f, 4.4f, PartZ + 0.22f), new Vector3(w, 0.08f, 0.04f), m.trim));

        // Liseré orange lumineux en haut des murs + plinthes sombres.
        NoCollider(Block(room, "Lisere_Fond", new Vector3(0f, 4.4f, ZMax - 0.02f), new Vector3(w, 0.08f, 0.04f), m.trim));
        NoCollider(Block(room, "Lisere_Avant", new Vector3(0f, 4.4f, ZMin + 0.02f), new Vector3(w, 0.08f, 0.04f), m.trim));
        NoCollider(Block(room, "Lisere_G", new Vector3(-HalfX + 0.02f, 4.4f, cz), new Vector3(0.04f, 0.08f, d), m.trim));
        NoCollider(Block(room, "Lisere_D", new Vector3(HalfX - 0.02f, 4.4f, cz), new Vector3(0.04f, 0.08f, d), m.trim));
        NoCollider(Block(room, "Plinthe_Fond", new Vector3(0f, 0.06f, ZMax - 0.02f), new Vector3(w, 0.12f, 0.05f), m.skirting));
        NoCollider(Block(room, "Plinthe_G", new Vector3(-HalfX + 0.02f, 0.06f, cz), new Vector3(0.05f, 0.12f, d), m.skirting));
        NoCollider(Block(room, "Plinthe_D", new Vector3(HalfX - 0.02f, 0.06f, cz), new Vector3(0.05f, 0.12f, d), m.skirting));

        // Allée balisée (bandes jaunes au sol) de la porte vers les rangées.
    }

    private static void BuildCeiling(Transform env, Mats m)
    {
        float w = HalfX * 2f, d = ZMax - ZMin, cz = (ZMax + ZMin) / 2f;
        var ceil = new GameObject("Plafond").transform;
        ceil.SetParent(env, false);

        DownQuad(ceil, "Plaque", new Vector3(0f, Height, cz), new Vector2(w, d), m.ceiling);

        // Collision invisible : la caméra ne sort jamais par le plafond.
        var stop = new GameObject("Plafond_Collision");
        stop.transform.SetParent(ceil, false);
        stop.transform.position = new Vector3(0f, Height + 0.1f, cz);
        stop.AddComponent<BoxCollider>().size = new Vector3(w, 0.2f, d);

        // Dalles lumineuses (grille de 3 m) + quelques vraies lumières.
        for (float x = -HalfX + 1.75f; x < HalfX - 1f; x += 3f)
            for (float z = ZMin + 1.5f; z < ZMax - 0.5f; z += 3f)
                if (Mathf.Abs(z - PartZ) > 0.6f)
                    CeilingPanels.Add(DownQuad(ceil, "Dalle", new Vector3(x, Height - 0.01f, z), new Vector2(1.9f, 0.9f), m.lightPanel));

        foreach (float z in new[] { -3f, 3.5f, 10.5f, 17f })
            foreach (float x in new[] { -5.5f, 5.5f })
                CeilingLights.Add(PointLight(ceil, new Vector3(x, 4.2f, z), 10f, 1.25f, new Color(0.85f, 0.92f, 1f)));

        // Chemins de câbles au-dessus des deux rangées (bacs + faisceaux jaunes) et descentes vers chaque baie.
        foreach (float z in new[] { CyberZ, InfraZ })
        {
            NoCollider(Block(ceil, "Chemin_Cables", new Vector3(0f, 4.05f, z), new Vector3(14f, 0.1f, 0.5f), m.tray));
            NoCollider(Block(ceil, "Faisceau", new Vector3(0f, 4.13f, z), new Vector3(13.6f, 0.07f, 0.3f), m.cableBundle));
            foreach (float x in Xs)
                NoCollider(Block(ceil, "Descente", new Vector3(x + 0.35f, (RackH + 4.05f) / 2f, z + 0.3f), new Vector3(0.06f, 4.05f - RackH, 0.06f), m.dark));
        }
    }

    // ================================================================ Baies du décor

    private static void BuildDecorRacks(Transform env, Mats m)
    {
        var decor = new GameObject("Baies_Decor").transform;
        decor.SetParent(env, false);

        if (!BuildDecorModels(decor))
        {
        // Rangée le long du mur du fond, portes vers l'entrée (sauf les coins : climatiseurs).
        for (float x = -7.8f; x <= 7.81f; x += 1.2f)
            DecorRack(decor, new Vector3(x, 0f, ZMax - 0.55f), 0f, m);

        // Rangées le long des murs latéraux (dans chaque salle), portes vers le centre.
        foreach (Vector2 range in new[] { new Vector2(-1.5f, 5.3f), new Vector2(8.6f, 18.2f) })
            for (float z = range.x; z <= range.y + 0.01f; z += 1.2f)
            {
                DecorRack(decor, new Vector3(-HalfX + 0.55f, 0f, z), -90f, m);
                DecorRack(decor, new Vector3(HalfX - 0.55f, 0f, z), 90f, m);
            }

        // Baies contre la cloison, côté salle 1, de part et d'autre de la porte.
        for (float x = 2.7f; x <= 8.75f; x += 1.2f)
        {
            DecorRack(decor, new Vector3(-x, 0f, PartZ - 0.7f), 0f, m);
            DecorRack(decor, new Vector3(x, 0f, PartZ - 0.7f), 0f, m);
        }
        }

        // Climatiseurs (CRAC) dans les coins du fond.
        foreach (float sx in new[] { -1f, 1f })
        {
            GameObject crac = Block(decor, "Climatiseur", new Vector3(sx * 9.6f, 1.25f, ZMax - 0.6f), new Vector3(1.8f, 2.5f, 1f), m.metal);
            NoCollider(Prim(crac.transform, PrimitiveType.Cube, "Grille", new Vector3(0f, 0.12f, -0.51f), new Vector3(0.85f, 0.6f, 0.02f), m.crac));
            NoCollider(Prim(crac.transform, PrimitiveType.Cube, "Ecran", new Vector3(0.25f, 0.4f, -0.51f), new Vector3(0.2f, 0.06f, 0.02f), m.screen));
            Label(decor, "CLIM", crac.transform.position + new Vector3(0f, 0.85f, -0.53f), 0.14f, new Color(0.6f, 0.9f, 1f), 0f);
        }
    }

    // ================================================================ Décor mural (modèles Models/Decor)

    // Quart de tour à ajouter pour que la face avant de chaque modèle regarde -Z (comme les baies en blocs).
    private static readonly Dictionary<string, float> DecorYaw = new Dictionary<string, float>
    {
        { "Decor_Rangee", 180f }, { "Decor_Baie", 180f }, { "Decor_BaieConsole", -90f }, { "Decor_ServeurUnite", 0f },
    };

    private static GameObject? DecorAsset(string name)
    {
        string folder = ModelFolder + "/Decor";
        if (!AssetDatabase.IsValidFolder(folder)) return null;
        foreach (string guid in AssetDatabase.FindAssets(name + " t:GameObject", new[] { folder }))
        {
            string path = AssetDatabase.GUIDToAssetPath(guid);
            if (Path.GetFileNameWithoutExtension(path) == name) return AssetDatabase.LoadAssetAtPath<GameObject>(path);
        }
        return null;
    }

    private static Texture2D? DecorTex(string file, bool linear, bool normal)
    {
        string path = ModelFolder + "/Decor/" + file;
        if (!File.Exists(path)) return null;
        if (AssetImporter.GetAtPath(path) is TextureImporter ti)
        {
            bool dirty = false;
            var want = normal ? TextureImporterType.NormalMap : TextureImporterType.Default;
            if (ti.textureType != want) { ti.textureType = want; dirty = true; }
            if (!normal && ti.sRGBTexture == linear) { ti.sRGBTexture = !linear; dirty = true; }
            if (dirty) ti.SaveAndReimport();
        }
        return AssetDatabase.LoadAssetAtPath<Texture2D>(path);
    }

    private static Material DecorMat(string name, string albedo, string? metalSmooth = null, string? normal = null, float gloss = 0.45f)
    {
        string dir = ModelFolder + "/Generated";
        if (!AssetDatabase.IsValidFolder(dir)) AssetDatabase.CreateFolder(ModelFolder, "Generated");
        string path = dir + "/" + name + ".mat";
        var m = AssetDatabase.LoadAssetAtPath<Material>(path);
        if (m == null) { m = new Material(Shader.Find("Standard")); AssetDatabase.CreateAsset(m, path); }
        m.SetColor("_Color", Color.white);
        m.SetTexture("_MainTex", DecorTex(albedo, false, false));
        Texture2D? ms = metalSmooth != null ? DecorTex(metalSmooth, true, false) : null;
        m.SetTexture("_MetallicGlossMap", ms);
        if (ms != null) m.EnableKeyword("_METALLICGLOSSMAP"); else m.DisableKeyword("_METALLICGLOSSMAP");
        m.SetFloat("_GlossMapScale", 0.8f);
        m.SetFloat("_Metallic", ms != null ? 0f : 0.3f);
        m.SetFloat("_Glossiness", gloss);
        Texture2D? n = normal != null ? DecorTex(normal, true, true) : null;
        m.SetTexture("_BumpMap", n);
        if (n != null) m.EnableKeyword("_NORMALMAP"); else m.DisableKeyword("_NORMALMAP");
        m.enableInstancing = true;
        EditorUtility.SetDirty(m);
        return m;
    }

    // Matériaux texturés des modèles de décor (les fichiers importés n'ont pas toujours leurs textures reliées).
    private static void ApplyDecorMaterials(GameObject inst, string name)
    {
        foreach (Renderer r in inst.GetComponentsInChildren<Renderer>())
        {
            Material[] mats = r.sharedMaterials;
            for (int i = 0; i < mats.Length; i++)
            {
                string mn = mats[i] != null ? mats[i].name.ToLowerInvariant() : "";
                if (name == "Decor_Baie") mats[i] = DecorMat("Deco_Baie", "textures/316.png", null, null, 0.5f);
                else if (name == "Decor_ServeurUnite") mats[i] = DecorMat("Deco_ServeurUnite", "textures/ServeurUnite_Albedo.png", "textures/ServeurUnite_MetalSmooth.png", "textures/ServeurUnite_Normal.png");
                else if (name == "Decor_BaieConsole")
                    mats[i] = mn.Contains("console") ? DecorMat("Deco_Console", "console.png")
                            : mn.Contains("cube12") ? DecorMat("Deco_Serveurs", "servers.png")
                            : DecorMat("Deco_Rack", "rack.png");
                else if (mats[i] != null) mats[i].enableInstancing = true;
            }
            r.sharedMaterials = mats;
        }
    }

    // Pose un modèle de décor : racine tournée de yRot (face avant vers -Z local), mise à l'échelle dans box.
    private static GameObject DecorModel(Transform parent, GameObject asset, Vector3 pos, float yRot, Vector3 box)
    {
        var root = new GameObject("Deco_" + asset.name);
        root.transform.SetParent(parent, false);
        root.transform.position = pos;
        root.transform.rotation = Quaternion.Euler(0f, yRot, 0f);
        GameObject inst = FitModel(asset, root.transform, box, false, DecorYaw.TryGetValue(asset.name, out float off) ? off : 0f);
        Bounds b;
        ApplyDecorMaterials(inst, asset.name);
        foreach (Transform t in root.GetComponentsInChildren<Transform>())
        {
            GameObjectUtility.SetStaticEditorFlags(t.gameObject, StaticEditorFlags.BatchingStatic);
            Renderer? r = t.GetComponent<Renderer>();
            if (r != null) r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        }
        b = WorldBounds(inst);
        var col = root.AddComponent<BoxCollider>();
        col.center = root.transform.InverseTransformPoint(b.center);
        Vector3 size = root.transform.InverseTransformVector(b.size);
        col.size = new Vector3(Mathf.Abs(size.x), Mathf.Abs(size.y), Mathf.Abs(size.z));
        return root;
    }

    // Largeur d'un objet de décor le long de son axe X local (le long du mur).
    private static Vector3 LocalSize(GameObject root)
    {
        var col = root.GetComponent<BoxCollider>();
        return col != null ? col.size : Vector3.one;
    }

    // Aligne des modèles le long d'un mur : de start vers start + dir * length, face avant vers « facing ».
    private static void DecorRow(Transform parent, GameObject?[] pattern, Vector3 start, Vector3 dir, float length, float yRot, Vector3 box)
    {
        float cursor = 0f;
        int k = 0, guard = 0;
        while (guard++ < 40)
        {
            GameObject? asset = pattern[k % pattern.Length];
            k++;
            if (asset == null) continue;
            Vector3 b = asset.name == "Decor_BaieConsole" ? new Vector3(box.x * 1.7f, box.y, box.z) : box;
            GameObject item = DecorModel(parent, asset, start, yRot, b);
            float w = LocalSize(item).x;
            if (cursor + w > length + 0.01f) { Object.DestroyImmediate(item); break; }
            item.transform.position = start + dir * (cursor + w / 2f);
            cursor += w + 0.04f;
        }
    }

    private static bool BuildDecorModels(Transform decor)
    {
        GameObject? rangee = DecorAsset("Decor_Rangee"), baie = DecorAsset("Decor_Baie"),
                    console = DecorAsset("Decor_BaieConsole"), unite = DecorAsset("Decor_ServeurUnite");
        if (baie == null && console == null && rangee == null) return false;
        GameObject? single = baie ?? console ?? rangee;
        var murs = new[] { baie ?? single, baie ?? single, console ?? baie ?? single };
        Vector3 slot = new Vector3(1.05f, 2.3f, 0.95f);

        // Mur du fond (salle 2) : rangées de baies à LED, sinon baies simples.
        if (rangee != null)
            foreach (float x in new[] { -4.8f, 0f, 4.8f })
            {
                GameObject r = DecorModel(decor, rangee, new Vector3(x, 0f, ZMax), 0f, new Vector3(4.6f, 2.4f, 2.4f));
                r.transform.position = new Vector3(x, 0f, ZMax - 0.15f - LocalSize(r).z / 2f);
            }
        else
            DecorRow(decor, murs, new Vector3(-8.4f, 0f, ZMax - 0.6f), Vector3.right, 16.8f, 0f, slot);

        // Murs latéraux de chaque salle : face avant vers le centre.
        foreach (Vector2 range in new[] { new Vector2(-2.1f, 5.9f), new Vector2(8.0f, 18.8f) })
        {
            float len = range.y - range.x;
            DecorRow(decor, murs, new Vector3(-HalfX + 0.6f, 0f, range.x), Vector3.forward, len, -90f, slot);
            DecorRow(decor, murs, new Vector3(HalfX - 0.6f, 0f, range.y), Vector3.back, len, 90f, slot);
        }

        // Contre la cloison, côté salle 1, de part et d'autre de la porte.
        var cloison = new[] { baie ?? single };
        DecorRow(decor, cloison, new Vector3(-9.4f, 0f, PartZ - 0.7f), Vector3.right, 7.1f, 0f, slot);
        DecorRow(decor, cloison, new Vector3(2.3f, 0f, PartZ - 0.7f), Vector3.right, 7.1f, 0f, slot);

        // Serveurs de rechange empilés, côté salle 2 de la cloison.
        if (unite != null)
            foreach (float x in new[] { -4.6f, 4.6f })
                for (int level = 0; level < 2; level++)
                {
                    GameObject u = DecorModel(decor, unite, new Vector3(x, 0f, PartZ + 0.75f), 180f, new Vector3(0.5f, 0.4f, 0.9f));
                    u.transform.position += Vector3.up * level * LocalSize(u).y;
                }
        return true;
    }

    // Baie vitrée à LED, tournée de yRot (0 = porte vers -Z, l'entrée).
    private static void DecorRack(Transform parent, Vector3 pos, float yRot, Mats m)
    {
        var root = new GameObject("Baie");
        root.transform.SetParent(parent, false);
        root.transform.position = pos;
        root.transform.rotation = Quaternion.Euler(0f, yRot, 0f);
        // Performance : le décor (~60 baies) reste en blocs légers avec porte à LED ; le modèle détaillé
        // (Models/Serveur*, ~37 000 triangles) est réservé aux 8 serveurs interactifs.
        RackShell(root.transform, 1.1f, 2.3f, 0.9f, m.frame, m.door);
        foreach (Transform t in root.GetComponentsInChildren<Transform>())
        {
            GameObjectUtility.SetStaticEditorFlags(t.gameObject, StaticEditorFlags.BatchingStatic);
            Renderer? r = t.GetComponent<Renderer>();
            if (r != null) r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        }
        var col = root.AddComponent<BoxCollider>();
        col.center = new Vector3(0f, 1.15f, 0f);
        col.size = new Vector3(1.1f, 2.3f, 0.9f);
    }

    private static void RackShell(Transform root, float w, float h, float d, Material frame, Material door)
    {
        NoCollider(Prim(root, PrimitiveType.Cube, "Chassis", new Vector3(0f, h / 2f, 0f), new Vector3(w, h, d), frame));
        NoCollider(Prim(root, PrimitiveType.Cube, "PorteVitree", new Vector3(0f, h / 2f, -d / 2f - 0.006f), new Vector3(w - 0.14f, h - 0.22f, 0.02f), door));
        NoCollider(Prim(root, PrimitiveType.Cube, "Separation", new Vector3(0f, h / 2f, -d / 2f - 0.02f), new Vector3(0.03f, h - 0.22f, 0.02f), frame));
        NoCollider(Prim(root, PrimitiveType.Cube, "Poignee", new Vector3(0.09f, h * 0.52f, -d / 2f - 0.035f), new Vector3(0.025f, 0.22f, 0.025f), frame));
        NoCollider(Prim(root, PrimitiveType.Cube, "Socle", new Vector3(0f, 0.05f, 0f), new Vector3(w + 0.04f, 0.1f, d + 0.04f), frame));
        NoCollider(Prim(root, PrimitiveType.Cube, "Toit", new Vector3(0f, h + 0.015f, 0f), new Vector3(w + 0.03f, 0.03f, d + 0.03f), frame));
    }

    // ================================================================ Baies interactives

    private static Rack InteractiveRack(Transform parent, string name, string id, Vector3 pos, Material frame, Material status, Mats m)
    {
        var root = new GameObject(name);
        root.transform.SetParent(parent, false);
        root.transform.position = pos;
        var strips = new List<Renderer>();
        GameObject? model = FindModel("Serveur");
        if (model != null)
        {
            // Baie importée : les voyants d'état passent sur les montants avant et en haut,
            // pour ne pas cacher les serveurs du modèle.
            GameObject inst = FitModel(model, root.transform, new Vector3(RackW, RackH, 1.3f));
            Bounds b = WorldBounds(inst);
            float halfW = b.size.x / 2f, front = b.min.z - pos.z - 0.025f;
            var col = root.AddComponent<BoxCollider>();
            col.center = new Vector3(0f, RackH / 2f, b.center.z - pos.z);
            col.size = new Vector3(b.size.x, RackH, b.size.z);
            foreach (float sx in new[] { -1f, 1f })
            {
                GameObject post = Prim(root.transform, PrimitiveType.Cube, "MontantLumineux", new Vector3(sx * (halfW + 0.015f), RackH / 2f, front), new Vector3(0.035f, RackH - 0.1f, 0.03f), status);
                NoCollider(post);
                strips.Add(post.GetComponent<Renderer>());
            }
            GameObject top = Prim(root.transform, PrimitiveType.Cube, "BandeauHaut", new Vector3(0f, RackH - 0.02f, front), new Vector3(b.size.x + 0.06f, 0.04f, 0.03f), status);
            NoCollider(top);
            strips.Add(top.GetComponent<Renderer>());
            GameObject bottom = Prim(root.transform, PrimitiveType.Cube, "BandeauBas", new Vector3(0f, 0.06f, front), new Vector3(b.size.x + 0.06f, 0.04f, 0.03f), status);
            NoCollider(bottom);
            strips.Add(bottom.GetComponent<Renderer>());
        }
        else
        {
            RackShell(root.transform, RackW, RackH, RackD, frame, m.door);
            var col = root.AddComponent<BoxCollider>();
            col.center = new Vector3(0f, RackH / 2f, 0f);
            col.size = new Vector3(RackW, RackH, RackD);

            // Barres d'état sur la porte (couleur pilotée par le moteur).
            foreach (float y in new[] { 0.45f, 0.95f, 1.45f, 1.95f })
            {
                GameObject s = Prim(root.transform, PrimitiveType.Cube, "BarreEtat", new Vector3(0f, y, -RackD / 2f - 0.04f), new Vector3(RackW - 0.3f, 0.05f, 0.02f), status);
                NoCollider(s);
                strips.Add(s.GetComponent<Renderer>());
            }
            // Bandeau vertical lumineux sur le montant gauche.
            GameObject side = Prim(root.transform, PrimitiveType.Cube, "Bandeau", new Vector3(-RackW / 2f + 0.035f, RackH / 2f, -RackD / 2f - 0.03f), new Vector3(0.03f, RackH - 0.3f, 0.02f), status);
            NoCollider(side);
            strips.Add(side.GetComponent<Renderer>());
        }

        // Plaque d'identification au-dessus de la porte.
        NoCollider(Prim(root.transform, PrimitiveType.Cube, "Plaque", new Vector3(0f, RackH + 0.2f, -RackD / 2f + 0.05f), new Vector3(RackW, 0.32f, 0.06f), m.plate));
        Label(root.transform, id, pos + new Vector3(0f, RackH + 0.2f, -RackD / 2f + 0.01f), 0.2f, Color.white, 0f);

        // Gyrophare d'alarme sur le toit.
        NoCollider(Prim(root.transform, PrimitiveType.Cylinder, "SocleGyro", new Vector3(RackW / 2f - 0.2f, RackH + 0.06f, 0.2f), new Vector3(0.16f, 0.04f, 0.16f), m.dark));
        GameObject dome = Prim(root.transform, PrimitiveType.Sphere, "Gyrophare", new Vector3(RackW / 2f - 0.2f, RackH + 0.16f, 0.2f), new Vector3(0.18f, 0.2f, 0.18f), m.beacon);
        NoCollider(dome);
        var lightGo = new GameObject("LumiereAlarme");
        lightGo.transform.SetParent(root.transform, false);
        lightGo.transform.localPosition = new Vector3(RackW / 2f - 0.2f, RackH + 0.45f, 0.2f);
        Light alarm = lightGo.AddComponent<Light>();
        alarm.type = LightType.Point;
        alarm.range = 4.5f;
        alarm.intensity = 0f;
        alarm.enabled = false;

        return new Rack { root = root, strips = strips.ToArray(), beacon = dome.GetComponent<Renderer>(), alarm = alarm };
    }

    private static void Alarm(Rack rack, string id, CyberScenarioBehaviour? cyber, InfrastructureScenarioBehaviour? infra)
    {
        var fx = rack.root.AddComponent<ServerAlarmFX>();
        fx.serverId = id;
        fx.cyber = cyber;
        fx.infrastructure = infra;
        fx.beacon = rack.beacon;
        fx.alarmLight = rack.alarm;
    }

    // Câble entre deux baies voisines (au-dessus des toits), avec des paquets de données animés.
    private static Renderer Cable(Transform parent, string name, float z, float xa, float xb,
        CyberScenarioBehaviour? cyber, InfrastructureScenarioBehaviour? infra, string fromId, string toId, Mats m)
    {
        float x0 = xa + RackW / 2f - 0.05f, x1 = xb - RackW / 2f + 0.05f;
        GameObject cable = Block(parent, name, new Vector3((x0 + x1) / 2f, CableY, z), new Vector3(x1 - x0, 0.07f, 0.07f), m.cable);
        NoCollider(cable);
        NoCollider(Block(parent, name + "_Pied_A", new Vector3(x0, (RackH + CableY) / 2f, z), new Vector3(0.07f, CableY - RackH, 0.07f), m.cable));
        NoCollider(Block(parent, name + "_Pied_B", new Vector3(x1, (RackH + CableY) / 2f, z), new Vector3(0.07f, CableY - RackH, 0.07f), m.cable));

        var flowGo = new GameObject(name + "_Flux");
        flowGo.transform.SetParent(parent, false);
        var flow = flowGo.AddComponent<DataFlowFX>();
        flow.cyber = cyber;
        flow.infrastructure = infra;
        flow.fromId = fromId;
        flow.toId = toId;
        flow.start = new Vector3(x0, CableY + 0.02f, z);
        flow.end = new Vector3(x1, CableY + 0.02f, z);
        var packets = new Renderer[4];
        for (int i = 0; i < packets.Length; i++)
        {
            GameObject p = Prim(flowGo.transform, PrimitiveType.Sphere, "Paquet", Vector3.zero, Vector3.one * 0.12f, m.packet);
            NoCollider(p);
            p.transform.position = Vector3.Lerp(flow.start, flow.end, (float)i / packets.Length);
            packets[i] = p.GetComponent<Renderer>();
        }
        flow.packets = packets;
        return cable.GetComponent<Renderer>();
    }

    // Contour lumineux au sol autour d'une rangée (zone du scénario).
    private static void ZoneOutline(Transform parent, float z, Material line)
    {
        float x0 = -7.3f, x1 = 7.3f, z0 = z - 1.6f, z1 = z + 1.2f;
        NoCollider(Block(parent, "Zone_Avant", new Vector3(0f, 0.008f, z0), new Vector3(x1 - x0, 0.01f, 0.07f), line));
        NoCollider(Block(parent, "Zone_Arriere", new Vector3(0f, 0.008f, z1), new Vector3(x1 - x0, 0.01f, 0.07f), line));
        NoCollider(Block(parent, "Zone_G", new Vector3(x0, 0.008f, (z0 + z1) / 2f), new Vector3(0.07f, 0.01f, z1 - z0), line));
        NoCollider(Block(parent, "Zone_D", new Vector3(x1, 0.008f, (z0 + z1) / 2f), new Vector3(0.07f, 0.01f, z1 - z0), line));
    }

    // Panneau suspendu au plafond, au-dessus d'une rangée.
    private static void HangingSign(Transform parent, string title, float z, Color color, Mats m)
    {
        // Haute et en avant de la rangée : ne cache pas la rangée suivante depuis l'entrée.
        float y = 3.95f;
        NoCollider(Block(parent, "Enseigne", new Vector3(0f, y, z), new Vector3(8f, 0.5f, 0.08f), m.plate));
        NoCollider(Block(parent, "Enseigne_Liseret", new Vector3(0f, y - 0.27f, z - 0.01f), new Vector3(8f, 0.03f, 0.09f), m.trim));
        foreach (float x in new[] { -4f, 4f })
            NoCollider(Block(parent, "Tige", new Vector3(x, (y + Height) / 2f, z), new Vector3(0.03f, Height - y, 0.03f), m.dark));
        Label(parent, title, new Vector3(0f, y + 0.02f, z - 0.05f), 0.26f, color, 0f);
    }

    // ================================================================ Mur de supervision

    private static void SupervisionWall(Transform env, CyberScenarioBehaviour cyber, InfrastructureScenarioBehaviour infra, Mats m)
    {
        var wall = new GameObject("MurSupervision").transform;
        wall.SetParent(env, false);
        float z = ZMax - 0.12f, cy = 3.35f;
        NoCollider(Block(wall, "Cadre", new Vector3(0f, cy, z), new Vector3(8.4f, 1.9f, 0.1f), m.screenFrame));
        NoCollider(Block(wall, "Dalle", new Vector3(0f, cy, z - 0.06f), new Vector3(8.2f, 1.75f, 0.02f), m.dark));
        foreach (float x in new[] { -2.05f, 0f, 2.05f })
            NoCollider(Block(wall, "Joint", new Vector3(x, cy, z - 0.075f), new Vector3(0.02f, 1.75f, 0.01f), m.screenFrame));

        var textGo = new GameObject("Texte_Supervision");
        textGo.transform.SetParent(wall, false);
        textGo.transform.position = new Vector3(-3.95f, cy + 0.8f, z - 0.09f);
        TextMesh tm = textGo.AddComponent<TextMesh>();
        Font font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
        tm.font = font;
        tm.fontSize = 64;
        tm.characterSize = 0.13f * 13f / 64f;
        tm.anchor = TextAnchor.UpperLeft;
        tm.alignment = TextAlignment.Left;
        tm.richText = true;
        tm.color = new Color(0.85f, 0.92f, 1f);
        tm.text = "SUPERVISION";
        textGo.GetComponent<MeshRenderer>().sharedMaterial = TextMaterial(font);

        var screen = wall.gameObject.AddComponent<SupervisionScreen>();
        screen.text = tm;
        screen.cyber = cyber;
        screen.infrastructure = infra;
    }

    // ================================================================ Accessoires

    private static void BuildProps(Transform env, Mats m)
    {
        var props = new GameObject("Accessoires").transform;
        props.SetParent(env, false);

        // Poste de supervision (NOC) près de l'entrée, à gauche.
        Vector3 deskPos = new Vector3(-7.2f, 0f, -4.6f);
        Block(props, "Bureau_NOC", deskPos + new Vector3(0f, 0.75f, 0f), new Vector3(3.2f, 0.08f, 1.1f), m.desk);
        foreach (float dx in new[] { -1.5f, 1.5f })
            Block(props, "Pied_Bureau", deskPos + new Vector3(dx, 0.37f, 0f), new Vector3(0.08f, 0.74f, 1f), m.dark);
        foreach (float dx in new[] { -1f, 0f, 1f })
        {
            var mon = new GameObject("Moniteur");
            mon.transform.SetParent(props, false);
            mon.transform.position = deskPos + new Vector3(dx, 1.12f, 0.25f - Mathf.Abs(dx) * 0.12f);
            mon.transform.rotation = Quaternion.Euler(0f, dx * -18f, 0f);
            NoCollider(Prim(mon.transform, PrimitiveType.Cube, "Cadre", Vector3.zero, new Vector3(0.95f, 0.58f, 0.05f), m.screenFrame));
            NoCollider(Prim(mon.transform, PrimitiveType.Cube, "Ecran", new Vector3(0f, 0f, -0.03f), new Vector3(0.88f, 0.5f, 0.01f), m.screen));
            NoCollider(Prim(mon.transform, PrimitiveType.Cube, "Pied", new Vector3(0f, -0.36f, 0.05f), new Vector3(0.08f, 0.22f, 0.08f), m.dark));
        }
        NoCollider(Block(props, "Clavier", deskPos + new Vector3(0f, 0.8f, -0.25f), new Vector3(0.6f, 0.02f, 0.2f), m.dark));
        Block(props, "Fauteuil", deskPos + new Vector3(0f, 0.5f, -1.0f), new Vector3(0.6f, 0.1f, 0.6f), m.dark);
        NoCollider(Block(props, "Dossier", deskPos + new Vector3(0f, 0.95f, -1.28f), new Vector3(0.6f, 0.8f, 0.08f), m.dark));
        NoCollider(Block(props, "PiedFauteuil", deskPos + new Vector3(0f, 0.25f, -1.0f), new Vector3(0.08f, 0.5f, 0.08f), m.metal));
        Label(props, "POSTE DE SUPERVISION", deskPos + new Vector3(0f, 1.62f, 0.3f), 0.13f, new Color(0.6f, 0.9f, 1f), 0f);

        // Servante d'outillage et cartons de pièces détachées, à droite.
        Vector3 cart = new Vector3(7.2f, 0f, -4.8f);
        Block(props, "Servante", cart + new Vector3(0f, 0.5f, 0f), new Vector3(1.0f, 1.0f, 0.6f), m.red);
        foreach (float y in new[] { 0.3f, 0.55f, 0.8f })
            NoCollider(Block(props, "Tiroir", cart + new Vector3(0f, y, -0.305f), new Vector3(0.9f, 0.02f, 0.01f), m.metal));
        Block(props, "Carton", cart + new Vector3(1.6f, 0.3f, 0.2f), new Vector3(0.7f, 0.6f, 0.6f), m.cardboard);
        Block(props, "Carton", cart + new Vector3(1.55f, 0.85f, 0.25f), new Vector3(0.6f, 0.5f, 0.5f), m.cardboard);
        Block(props, "Carton", cart + new Vector3(1.7f, 0.25f, -0.6f), new Vector3(0.5f, 0.5f, 0.5f), m.cardboard);
        Label(props, "PIÈCES DE RECHANGE", cart + new Vector3(1.6f, 1.3f, 0.2f), 0.1f, new Color(1f, 0.85f, 0.5f), 0f);

        // Extincteur et lecteur de badge à côté de la porte, panneau SORTIE au-dessus.
        Prim(props, PrimitiveType.Cylinder, "Extincteur", new Vector3(2.4f, 0.45f, ZMin + 0.2f), new Vector3(0.22f, 0.4f, 0.22f), m.red);
        NoCollider(Block(props, "LecteurBadge", new Vector3(-1.9f, 1.25f, ZMin + 0.03f), new Vector3(0.12f, 0.18f, 0.04f), m.dark));
        NoCollider(Block(props, "VoyantBadge", new Vector3(-1.9f, 1.3f, ZMin + 0.055f), new Vector3(0.05f, 0.03f, 0.01f), m.exitGreen));
        NoCollider(Block(props, "Sortie", new Vector3(0f, 2.85f, ZMin + 0.04f), new Vector3(0.9f, 0.28f, 0.04f), m.exitGreen));
        Label(props, "SORTIE", new Vector3(0f, 2.85f, ZMin + 0.07f), 0.17f, Color.white, 180f);
        Label(props, "SALLE SERVEURS · ACCÈS RÉSERVÉ", new Vector3(0f, 3.25f, ZMin + 0.04f), 0.16f, new Color(1f, 0.6f, 0.2f), 180f);
    }

    // ================================================================ Technicien

    // Technicien « blocs » (proportions Minecraft), plus détaillé : gants, bottes, ceinture à outils,
    // badge, bandes réfléchissantes, casque avec lampe frontale, tablette visible pendant les interventions.
    private static TechnicianAvatar BuildTechnician(Vector3 pos)
    {
        Material vest = GetMat("TechGilet", new Color(1.0f, 0.42f, 0.05f), 0f, 0.35f);
        Material shirt = GetMat("TechChemise", new Color(0.16f, 0.22f, 0.38f), 0f, 0.2f);
        Material pants = GetMat("TechPantalon", new Color(0.13f, 0.16f, 0.24f), 0f, 0.2f);
        Material skin = GetMat("TechPeau", new Color(0.85f, 0.65f, 0.50f), 0f, 0.25f);
        Material helmet = GetMat("TechCasque", new Color(1.0f, 0.82f, 0.08f), 0.1f, 0.7f);
        Material dark = GetMat("TechNoir", new Color(0.07f, 0.07f, 0.08f), 0f, 0.3f);
        Material glove = GetMat("TechGants", new Color(0.12f, 0.12f, 0.13f), 0f, 0.4f);
        Material boot = GetMat("TechBottes", new Color(0.18f, 0.12f, 0.08f), 0f, 0.3f);
        Material leather = GetMat("TechCuir", new Color(0.32f, 0.2f, 0.1f), 0f, 0.35f);
        Material metal = GetMat("TechMetal", new Color(0.7f, 0.72f, 0.75f), 0.8f, 0.7f);
        Material mouth = GetMat("TechBouche", new Color(0.55f, 0.3f, 0.25f), 0f, 0.2f);
        Material reflect = Emissive("TechReflechissant", new Color(0.85f, 0.88f, 0.9f), 0.35f);
        Material badge = GetMat("TechBadge", new Color(0.95f, 0.95f, 0.97f), 0f, 0.5f);
        Material badgeBlue = GetMat("TechBadgeBleu", new Color(0.15f, 0.4f, 0.95f), 0f, 0.5f);
        Material lamp = Emissive("TechLampe", new Color(1f, 0.95f, 0.8f), 2f);
        Material tabletScreen = Emissive("TechTablette", new Color(0.2f, 0.75f, 1f), 1.4f);

        var root = new GameObject("Technicien");
        root.transform.position = pos;
        var cc = root.AddComponent<CharacterController>();
        cc.height = 1.85f;
        cc.radius = 0.3f;
        cc.center = new Vector3(0f, 0.925f, 0f);
        cc.stepOffset = 0.3f;

        var av = root.AddComponent<TechnicianAvatar>();
        av.controller = cc;

        var body = new GameObject("Corps").transform;
        body.SetParent(root.transform, false);
        av.body = body;

        // Modèle importé (Sketchfab…) : il remplace le personnage en blocs (sans animation des membres).
        GameObject? techModel = FindModel("Technicien");
        if (techModel != null)
        {
            GameObject techInst = FitModel(techModel, body, new Vector3(0.7f, 1.85f, 0.5f), true);
            ApplyCharacterMaterials(techInst, "Technicien");
            AutoRig(techInst, body, av, 1.85f);
            return av;
        }

        // Torse : chemise + gilet + bandes réfléchissantes + badge + ceinture à outils + radio.
        Part(body, "Chemise", new Vector3(0f, 1.15f, 0f), new Vector3(0.48f, 0.7f, 0.24f), shirt);
        Part(body, "Gilet", new Vector3(0f, 1.17f, 0f), new Vector3(0.52f, 0.62f, 0.27f), vest);
        Part(body, "Bande1", new Vector3(0f, 1.05f, 0f), new Vector3(0.53f, 0.05f, 0.28f), reflect);
        Part(body, "Bande2", new Vector3(0f, 1.25f, 0f), new Vector3(0.53f, 0.05f, 0.28f), reflect);
        Part(body, "Badge", new Vector3(0.13f, 1.36f, 0.142f), new Vector3(0.1f, 0.13f, 0.01f), badge);
        Part(body, "BadgeBande", new Vector3(0.13f, 1.4f, 0.148f), new Vector3(0.1f, 0.03f, 0.005f), badgeBlue);
        Part(body, "Ceinture", new Vector3(0f, 0.84f, 0f), new Vector3(0.52f, 0.07f, 0.28f), leather);
        Part(body, "Boucle", new Vector3(0f, 0.84f, 0.145f), new Vector3(0.07f, 0.05f, 0.01f), metal);
        Part(body, "Poche_G", new Vector3(-0.22f, 0.76f, 0.08f), new Vector3(0.1f, 0.14f, 0.12f), leather);
        Part(body, "Poche_D", new Vector3(0.22f, 0.76f, 0.08f), new Vector3(0.1f, 0.14f, 0.12f), leather);
        Part(body, "Radio", new Vector3(-0.2f, 0.95f, -0.15f), new Vector3(0.08f, 0.16f, 0.05f), dark);
        Part(body, "Antenne", new Vector3(-0.18f, 1.08f, -0.15f), new Vector3(0.015f, 0.12f, 0.015f), dark);

        // Tête : visage, casque avec visière et lampe frontale (vraie lumière).
        Part(body, "Tete", new Vector3(0f, 1.72f, 0f), Vector3.one * 0.42f, skin);
        Part(body, "OeilG", new Vector3(-0.1f, 1.74f, 0.215f), new Vector3(0.07f, 0.07f, 0.02f), dark);
        Part(body, "OeilD", new Vector3(0.1f, 1.74f, 0.215f), new Vector3(0.07f, 0.07f, 0.02f), dark);
        Part(body, "Bouche", new Vector3(0f, 1.62f, 0.215f), new Vector3(0.12f, 0.025f, 0.02f), mouth);
        Part(body, "Casque", new Vector3(0f, 1.97f, 0f), new Vector3(0.47f, 0.13f, 0.47f), helmet);
        Part(body, "Calotte", new Vector3(0f, 2.06f, 0f), new Vector3(0.36f, 0.06f, 0.36f), helmet);
        Part(body, "Visiere", new Vector3(0f, 1.92f, 0.21f), new Vector3(0.47f, 0.04f, 0.14f), helmet);
        Part(body, "Lampe", new Vector3(0f, 1.98f, 0.24f), new Vector3(0.1f, 0.07f, 0.04f), lamp);
        var headLamp = new GameObject("LampeFrontale");
        headLamp.transform.SetParent(body, false);
        headLamp.transform.localPosition = new Vector3(0f, 1.98f, 0.27f);
        headLamp.transform.localRotation = Quaternion.Euler(18f, 0f, 0f);
        Light spot = headLamp.AddComponent<Light>();
        spot.type = LightType.Spot;
        spot.range = 7f;
        spot.spotAngle = 55f;
        spot.intensity = 1.6f;
        spot.color = new Color(1f, 0.95f, 0.85f);

        // Bras (manche + main gantée) ; tablette dans la main droite, visible pendant les interventions.
        av.armL = Limb(body, "BrasG", new Vector3(-0.37f, 1.47f, 0f), new Vector3(0.2f, 0.52f, 0.2f), 0.26f, vest, glove);
        av.armR = Limb(body, "BrasD", new Vector3(0.37f, 1.47f, 0f), new Vector3(0.2f, 0.52f, 0.2f), 0.26f, vest, glove);
        var tool = new GameObject("Tablette");
        tool.transform.SetParent(av.armR, false);
        tool.transform.localPosition = new Vector3(-0.12f, -0.66f, 0.12f);
        tool.transform.localRotation = Quaternion.Euler(-20f, 0f, 0f);
        Part(tool.transform, "Coque", Vector3.zero, new Vector3(0.3f, 0.02f, 0.22f), dark);
        Part(tool.transform, "EcranTablette", new Vector3(0f, 0.012f, 0f), new Vector3(0.26f, 0.005f, 0.18f), tabletScreen);
        tool.SetActive(false);
        av.tool = tool;

        // Jambes : pantalon, bande réfléchissante, bottes.
        av.legL = Leg(root.transform, "JambeG", new Vector3(-0.13f, 0.8f, 0f), pants, reflect, boot);
        av.legR = Leg(root.transform, "JambeD", new Vector3(0.13f, 0.8f, 0f), pants, reflect, boot);
        return av;
    }

    private static Transform Limb(Transform parent, string name, Vector3 pivotPos, Vector3 sleeve, float drop, Material sleeveMat, Material handMat)
    {
        var pivot = new GameObject(name).transform;
        pivot.SetParent(parent, false);
        pivot.localPosition = pivotPos;
        Part(pivot, name + "_Manche", new Vector3(0f, -drop, 0f), sleeve, sleeveMat);
        Part(pivot, name + "_Main", new Vector3(0f, -drop * 2f - 0.08f, 0f), new Vector3(0.18f, 0.17f, 0.18f), handMat);
        return pivot;
    }

    private static Transform Leg(Transform parent, string name, Vector3 pivotPos, Material pants, Material reflect, Material boot)
    {
        var pivot = new GameObject(name).transform;
        pivot.SetParent(parent, false);
        pivot.localPosition = pivotPos;
        Part(pivot, name + "_Pantalon", new Vector3(0f, -0.33f, 0f), new Vector3(0.24f, 0.66f, 0.24f), pants);
        Part(pivot, name + "_Bande", new Vector3(0f, -0.45f, 0f), new Vector3(0.25f, 0.04f, 0.25f), reflect);
        Part(pivot, name + "_Botte", new Vector3(0f, -0.72f, 0.03f), new Vector3(0.26f, 0.16f, 0.32f), boot);
        return pivot;
    }

    // ================================================================ Porte de mission

    private static MissionDoor BuildDoor(Transform env, Mats m)
    {
        var root = new GameObject("PorteMission2");
        root.transform.SetParent(env, false);
        root.transform.position = new Vector3(0f, 0f, PartZ);

        // Encadrement sombre + seuil lumineux.
        NoCollider(Prim(root.transform, PrimitiveType.Cube, "Montant_G", new Vector3(-DoorHalf - 0.06f, 1.28f, 0f), new Vector3(0.12f, 2.56f, 0.5f), m.screenFrame));
        NoCollider(Prim(root.transform, PrimitiveType.Cube, "Montant_D", new Vector3(DoorHalf + 0.06f, 1.28f, 0f), new Vector3(0.12f, 2.56f, 0.5f), m.screenFrame));
        NoCollider(Prim(root.transform, PrimitiveType.Cube, "Traverse", new Vector3(0f, 2.6f, 0f), new Vector3(DoorHalf * 2f + 0.24f, 0.12f, 0.5f), m.screenFrame));

        // Deux battants coulissants (solides) avec hublot et bande de sécurité.
        Transform left = DoorLeaf(root.transform, "Battant_G", -DoorHalf / 2f, m);
        Transform right = DoorLeaf(root.transform, "Battant_D", DoorHalf / 2f, m);

        // Voyant d'état au-dessus de la porte + vraie lumière + texte côté salle 1.
        GameObject lamp = Prim(root.transform, PrimitiveType.Cube, "Voyant", new Vector3(0f, 2.75f, -0.27f), new Vector3(0.9f, 0.1f, 0.05f), m.beacon);
        NoCollider(lamp);
        var lightGo = new GameObject("LumiereVoyant");
        lightGo.transform.SetParent(root.transform, false);
        lightGo.transform.localPosition = new Vector3(0f, 2.75f, -0.8f);
        Light l = lightGo.AddComponent<Light>();
        l.type = LightType.Point;
        l.range = 4f;
        l.intensity = 1.2f;

        var textGo = new GameObject("Texte_Porte");
        textGo.transform.SetParent(root.transform, false);
        textGo.transform.localPosition = new Vector3(0f, 3.12f, -0.23f);
        TextMesh tm = textGo.AddComponent<TextMesh>();
        Font font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
        tm.font = font;
        tm.fontSize = 64;
        tm.characterSize = 0.14f * 13f / 64f;
        tm.anchor = TextAnchor.MiddleCenter;
        tm.alignment = TextAlignment.Center;
        tm.color = new Color(1f, 0.85f, 0.6f);
        textGo.GetComponent<MeshRenderer>().sharedMaterial = TextMaterial(font);

        var door = root.AddComponent<MissionDoor>();
        door.leftPanel = left;
        door.rightPanel = right;
        door.statusLight = lamp.GetComponent<Renderer>();
        door.statusLamp = l;
        door.label = tm;
        door.slide = DoorHalf;
        return door;
    }

    private static Transform DoorLeaf(Transform parent, string name, float x, Mats m)
    {
        GameObject leaf = Prim(parent, PrimitiveType.Cube, name, new Vector3(x, 1.25f, 0f), new Vector3(DoorHalf, 2.5f, 0.12f), m.metal);
        NoCollider(Prim(leaf.transform, PrimitiveType.Cube, "Hublot", new Vector3(0f, 0.18f, -0.52f), new Vector3(0.45f, 0.18f, 0.05f), m.screen));
        NoCollider(Prim(leaf.transform, PrimitiveType.Cube, "Bande", new Vector3(0f, -0.3f, -0.52f), new Vector3(0.95f, 0.03f, 0.05f), m.trim));
        NoCollider(Prim(leaf.transform, PrimitiveType.Cube, "Hublot_B", new Vector3(0f, 0.18f, 0.52f), new Vector3(0.45f, 0.18f, 0.05f), m.screen));
        return leaf.transform;
    }

    // ================================================================ Sara (personnage guide)

    // Style « blocs » cohérent avec le technicien : blouse blanche, cheveux longs, badge, tablette.
    // Une caméra dédiée filme son visage pour le portrait des fenêtres de dialogue.
    private static GuideNPC BuildGuide(Vector3 pos, float yRot)
    {
        Material coat = GetMat("SaraBlouse", new Color(0.93f, 0.94f, 0.97f), 0f, 0.35f);
        Material shirt = GetMat("SaraChemise", new Color(0.35f, 0.5f, 0.75f), 0f, 0.3f);
        Material skin = GetMat("SaraPeau", new Color(0.93f, 0.76f, 0.62f), 0f, 0.3f);
        Material hair = GetMat("SaraCheveux", new Color(0.08f, 0.06f, 0.05f), 0f, 0.55f);
        Material pants = GetMat("SaraPantalon", new Color(0.12f, 0.13f, 0.17f), 0f, 0.25f);
        Material shoes = GetMat("SaraChaussures", new Color(0.1f, 0.1f, 0.11f), 0f, 0.5f);
        Material eyes = GetMat("SaraYeux", new Color(0.12f, 0.08f, 0.06f), 0f, 0.8f);
        Material lips = GetMat("SaraLevres", new Color(0.72f, 0.38f, 0.38f), 0f, 0.4f);
        Material badge = GetMat("TechBadge", new Color(0.95f, 0.95f, 0.97f), 0f, 0.5f);
        Material badgeBlue = GetMat("TechBadgeBleu", new Color(0.15f, 0.4f, 0.95f), 0f, 0.5f);
        Material tablet = Emissive("TechTablette", new Color(0.2f, 0.75f, 1f), 1.4f);
        Material dark = GetMat("TechNoir", new Color(0.07f, 0.07f, 0.08f), 0f, 0.3f);

        var root = new GameObject("Sara_Guide");
        root.transform.position = pos;
        root.transform.rotation = Quaternion.Euler(0f, yRot, 0f);
        var col = root.AddComponent<CapsuleCollider>();
        col.center = new Vector3(0f, 0.9f, 0f);
        col.height = 1.8f;
        col.radius = 0.3f;
        var npc = root.AddComponent<GuideNPC>();

        var body = new GameObject("Corps").transform;
        body.SetParent(root.transform, false);
        npc.body = body;

        GameObject? model = FindModel("Guide");
        if (model != null)
        {
            GameObject guideInst = FitModel(model, body, new Vector3(0.7f, 1.75f, 0.5f), true);
            ApplyCharacterMaterials(guideInst, "Guide");
            PoseStatic(guideInst, model);
            npc.body = null;   // Sara reste immobile (pas de respiration ni d'animation)
        }
        else
        {
            // Jambes, chaussures.
            Part(body, "JambeG", new Vector3(-0.11f, 0.4f, 0f), new Vector3(0.2f, 0.8f, 0.2f), pants);
            Part(body, "JambeD", new Vector3(0.11f, 0.4f, 0f), new Vector3(0.2f, 0.8f, 0.2f), pants);
            Part(body, "ChaussureG", new Vector3(-0.11f, 0.05f, 0.04f), new Vector3(0.21f, 0.1f, 0.28f), shoes);
            Part(body, "ChaussureD", new Vector3(0.11f, 0.05f, 0.04f), new Vector3(0.21f, 0.1f, 0.28f), shoes);
            // Blouse longue (descend sous les hanches) + chemise visible au col + badge.
            Part(body, "Chemise", new Vector3(0f, 1.18f, 0f), new Vector3(0.42f, 0.62f, 0.22f), shirt);
            Part(body, "Blouse", new Vector3(0f, 1.05f, 0f), new Vector3(0.48f, 0.84f, 0.25f), coat);
            Part(body, "Revers", new Vector3(0f, 1.36f, 0.126f), new Vector3(0.14f, 0.24f, 0.01f), shirt);
            Part(body, "Poche", new Vector3(-0.13f, 1.25f, 0.128f), new Vector3(0.12f, 0.1f, 0.01f), coat);
            Part(body, "Badge", new Vector3(0.13f, 1.27f, 0.13f), new Vector3(0.09f, 0.12f, 0.01f), badge);
            Part(body, "BadgeBande", new Vector3(0.13f, 1.31f, 0.136f), new Vector3(0.09f, 0.03f, 0.005f), badgeBlue);

            // Tête (pivot au cou pour hocher), visage, cheveux longs avec frange.
            var head = new GameObject("Tete").transform;
            head.SetParent(body, false);
            head.localPosition = new Vector3(0f, 1.5f, 0f);
            npc.head = head;
            Part(head, "Cou", new Vector3(0f, 0.03f, 0f), new Vector3(0.14f, 0.08f, 0.14f), skin);
            Part(head, "Visage", new Vector3(0f, 0.2f, 0f), new Vector3(0.36f, 0.36f, 0.36f), skin);
            Part(head, "OeilG", new Vector3(-0.08f, 0.22f, 0.181f), new Vector3(0.06f, 0.07f, 0.01f), eyes);
            Part(head, "OeilD", new Vector3(0.08f, 0.22f, 0.181f), new Vector3(0.06f, 0.07f, 0.01f), eyes);
            Part(head, "SourcilG", new Vector3(-0.08f, 0.285f, 0.181f), new Vector3(0.08f, 0.015f, 0.01f), hair);
            Part(head, "SourcilD", new Vector3(0.08f, 0.285f, 0.181f), new Vector3(0.08f, 0.015f, 0.01f), hair);
            GameObject mouth = Prim(head, PrimitiveType.Cube, "Bouche", new Vector3(0f, 0.12f, 0.181f), new Vector3(0.09f, 0.02f, 0.01f), lips);
            NoCollider(mouth);
            npc.mouth = mouth.transform;
            Part(head, "Crane", new Vector3(0f, 0.4f, -0.01f), new Vector3(0.4f, 0.07f, 0.4f), hair);
            Part(head, "Frange", new Vector3(0f, 0.35f, 0.17f), new Vector3(0.38f, 0.07f, 0.06f), hair);
            Part(head, "CheveuxArriere", new Vector3(0f, 0.12f, -0.17f), new Vector3(0.4f, 0.6f, 0.08f), hair);
            Part(head, "CheveuxG", new Vector3(-0.19f, 0.15f, -0.02f), new Vector3(0.04f, 0.5f, 0.32f), hair);
            Part(head, "CheveuxD", new Vector3(0.19f, 0.15f, -0.02f), new Vector3(0.04f, 0.5f, 0.32f), hair);

            // Bras (pivots aux épaules) ; tablette dans la main gauche.
            npc.armL = GuideArm(body, "BrasG", new Vector3(-0.31f, 1.43f, 0f), coat, skin);
            npc.armR = GuideArm(body, "BrasD", new Vector3(0.31f, 1.43f, 0f), coat, skin);
            var tab = new GameObject("Tablette").transform;
            tab.SetParent(npc.armL, false);
            tab.localPosition = new Vector3(0.12f, -0.62f, 0.12f);
            tab.localRotation = Quaternion.Euler(-60f, 0f, 0f);
            Part(tab, "Coque", Vector3.zero, new Vector3(0.28f, 0.02f, 0.2f), dark);
            Part(tab, "Ecran", new Vector3(0f, 0.012f, 0f), new Vector3(0.24f, 0.005f, 0.16f), tablet);
        }

        // Caméra du portrait (enfant de Sara, pas de la tête : on voit la tête bouger).
        var camGo = new GameObject("CameraPortrait");
        camGo.transform.SetParent(root.transform, false);
        camGo.transform.localPosition = new Vector3(0.04f, model != null ? 1.58f : 1.73f, 1.35f);
        camGo.transform.localRotation = Quaternion.Euler(4f, 180f, 0f);
        Camera pc = camGo.AddComponent<Camera>();
        pc.fieldOfView = 27f;
        pc.nearClipPlane = 0.05f;
        pc.farClipPlane = 7f;   // performance : le portrait n'a besoin que de Sara et de l'arrière-plan proche
        pc.clearFlags = CameraClearFlags.SolidColor;
        pc.backgroundColor = new Color(0.05f, 0.1f, 0.16f);
        pc.depth = -5f;
        pc.enabled = false;
        npc.portraitCamera = pc;

        // Lumière douce de portrait (n'éclaire qu'autour de Sara).
        var key = new GameObject("LumierePortrait");
        key.transform.SetParent(root.transform, false);
        key.transform.localPosition = new Vector3(0.4f, 2.1f, 0.9f);
        Light kl = key.AddComponent<Light>();
        kl.type = LightType.Point;
        kl.range = 2.2f;
        kl.intensity = 0.9f;
        kl.color = new Color(1f, 0.92f, 0.85f);
        kl.renderMode = LightRenderMode.ForceVertex;
        return npc;
    }

    private static Transform GuideArm(Transform parent, string name, Vector3 pivotPos, Material sleeve, Material skin)
    {
        var pivot = new GameObject(name).transform;
        pivot.SetParent(parent, false);
        pivot.localPosition = pivotPos;
        Part(pivot, name + "_Manche", new Vector3(0f, -0.26f, 0f), new Vector3(0.16f, 0.52f, 0.16f), sleeve);
        Part(pivot, name + "_Main", new Vector3(0f, -0.58f, 0f), new Vector3(0.13f, 0.13f, 0.13f), skin);
        return pivot;
    }

    // ================================================================ Modèles importés (Sketchfab…)

    private static void EnsureModelFolder()
    {
        if (!AssetDatabase.IsValidFolder(ModelFolder))
            AssetDatabase.CreateFolder("Assets/InfraVerse", "Models");
        string readme = Path.Combine(Application.dataPath, "InfraVerse/Models/LISEZ-MOI.txt");
        if (!File.Exists(readme))
        {
            File.WriteAllText(readme,
                "Déposez ici des modèles 3D (FBX, ou GLB/glTF avec le paquet glTFast) puis : menu InfraVerse > Reconstruire la scène de démo.\n" +
                "  Serveur*     remplace toutes les baies (décor + serveurs interactifs)\n" +
                "  Guide*       remplace Sara, la responsable qui donne les missions\n" +
                "  Technicien*  remplace le technicien (vue 3e personne)\n" +
                "Ajoutez _r90, _r180 ou _r270 au nom pour tourner le modèle (porte/visage vers l'entrée).\n" +
                "Licence CC BY : citez l'auteur (fichier CREDITS.txt).\n");
            AssetDatabase.ImportAsset("Assets/InfraVerse/Models/LISEZ-MOI.txt");
        }
    }

    private static readonly Dictionary<string, GameObject?> ModelCache = new Dictionary<string, GameObject?>();

    // Premier modèle du dossier Models dont le nom commence par prefix (Serveur, Guide, Technicien), sinon null.
    private static GameObject? FindModel(string prefix)
    {
        if (ModelCache.TryGetValue(prefix, out GameObject? cached)) return cached;
        GameObject? found = null;
        if (AssetDatabase.IsValidFolder(ModelFolder))
        {
            foreach (string guid in AssetDatabase.FindAssets("t:GameObject", new[] { ModelFolder }))
            {
                string path = AssetDatabase.GUIDToAssetPath(guid);
                if (Path.GetFileNameWithoutExtension(path).StartsWith(prefix, System.StringComparison.OrdinalIgnoreCase))
                {
                    found = AssetDatabase.LoadAssetAtPath<GameObject>(path);
                    if (found != null) break;
                }
            }
        }
        ModelCache[prefix] = found;
        return found;
    }

    private static readonly Dictionary<GameObject, KeyValuePair<Mesh, Material[]>> CombinedCache =
        new Dictionary<GameObject, KeyValuePair<Mesh, Material[]>>();

    // Fusionne un modèle découpé en centaines de pièces en UN maillage (un sous-maillage par matériau).
    // Performance : 1 objet à dessiner par baie au lieu de 200+. Le maillage est enregistré dans Models/Generated.
    private static KeyValuePair<Mesh, Material[]> Combined(GameObject asset)
    {
        if (CombinedCache.TryGetValue(asset, out var cached)) return cached;

        var container = new GameObject("TmpCombine");
        GameObject tmp = Object.Instantiate(asset, container.transform);
        tmp.transform.localPosition = Vector3.zero;
        tmp.transform.localRotation = asset.transform.localRotation;   // garde la conversion d'axes du fichier
        tmp.transform.localScale = asset.transform.localScale;

        var byMaterial = new Dictionary<Material, List<CombineInstance>>();
        Matrix4x4 toContainer = container.transform.worldToLocalMatrix;
        foreach (MeshRenderer r in tmp.GetComponentsInChildren<MeshRenderer>())
        {
            MeshFilter? mf = r.GetComponent<MeshFilter>();
            if (mf == null || mf.sharedMesh == null) continue;
            Material[] mats = r.sharedMaterials;
            for (int sub = 0; sub < mf.sharedMesh.subMeshCount; sub++)
            {
                Material mat = mats[Mathf.Min(sub, mats.Length - 1)];
                if (mat == null) continue;
                if (!byMaterial.TryGetValue(mat, out var list)) byMaterial[mat] = list = new List<CombineInstance>();
                list.Add(new CombineInstance { mesh = mf.sharedMesh, subMeshIndex = sub, transform = toContainer * mf.transform.localToWorldMatrix });
            }
        }

        var parts = new List<CombineInstance>();
        var materials = new List<Material>();
        foreach (var kv in byMaterial)
        {
            var part = new Mesh { indexFormat = UnityEngine.Rendering.IndexFormat.UInt32 };
            part.CombineMeshes(kv.Value.ToArray(), true, true);
            parts.Add(new CombineInstance { mesh = part, transform = Matrix4x4.identity });
            materials.Add(kv.Key);
        }
        var mesh = new Mesh { name = asset.name + "_fusion", indexFormat = UnityEngine.Rendering.IndexFormat.UInt32 };
        mesh.CombineMeshes(parts.ToArray(), false, false);
        mesh.RecalculateBounds();
        foreach (var p in parts) Object.DestroyImmediate(p.mesh);
        Object.DestroyImmediate(container);

        if (!AssetDatabase.IsValidFolder(ModelFolder + "/Generated"))
            AssetDatabase.CreateFolder(ModelFolder, "Generated");
        string path = ModelFolder + "/Generated/" + asset.name + "_fusion.asset";
        AssetDatabase.DeleteAsset(path);
        AssetDatabase.CreateAsset(mesh, path);

        var result = new KeyValuePair<Mesh, Material[]>(mesh, materials.ToArray());
        CombinedCache[asset] = result;
        return result;
    }

    // Place le modèle dans une boîte (largeur x, hauteur y, profondeur z) posée au sol, centrée sur parent.
    private static GameObject FitModel(GameObject asset, Transform parent, Vector3 box, bool character = false, float extraYaw = 0f)
    {
        string n = asset.name.ToLowerInvariant();
        float yaw = extraYaw + (n.Contains("_r90") ? 90f : n.Contains("_r180") ? 180f : n.Contains("_r270") ? 270f : 0f);
        GameObject inst;
        if (asset.GetComponentsInChildren<Renderer>().Length > 8 && asset.GetComponentInChildren<SkinnedMeshRenderer>() == null)
        {
            // Modèle découpé (baies, décors) : version fusionnée, la conversion d'axes est déjà dans le maillage.
            var combined = Combined(asset);
            inst = new GameObject("Modele_" + asset.name);
            inst.transform.SetParent(parent, false);
            inst.AddComponent<MeshFilter>().sharedMesh = combined.Key;
            inst.AddComponent<MeshRenderer>().sharedMaterials = combined.Value;
            inst.transform.localRotation = Quaternion.Euler(0f, yaw, 0f);
        }
        else
        {
            var prefab = PrefabUtility.InstantiatePrefab(asset, parent) as GameObject;
            inst = prefab != null ? prefab : Object.Instantiate(asset, parent);
            inst.name = "Modele_" + asset.name;
            // On garde la rotation d'origine du fichier (conversion d'axes FBX) et on ajoute le quart de tour demandé.
            inst.transform.localRotation = Quaternion.Euler(0f, yaw, 0f) * asset.transform.localRotation;
        }
        inst.transform.localPosition = Vector3.zero;
        inst.transform.localScale = Vector3.one;

        foreach (Collider c in inst.GetComponentsInChildren<Collider>()) Object.DestroyImmediate(c);
        // Performance : les centaines de petites pièces (vis, poignées…) ne projettent pas d'ombre.
        foreach (Renderer r in inst.GetComponentsInChildren<Renderer>())
            r.shadowCastingMode = character ? UnityEngine.Rendering.ShadowCastingMode.On : UnityEngine.Rendering.ShadowCastingMode.Off;

        Bounds b = WorldBounds(inst);
        Vector3 local = parent.InverseTransformVector(b.size);
        local = new Vector3(Mathf.Abs(local.x), Mathf.Abs(local.y), Mathf.Abs(local.z));
        // Personnage : on règle la taille sur la hauteur seule (bras écartés en pose de référence).
        float f = character ? box.y / Mathf.Max(local.y, 0.001f)
            : Mathf.Min(box.x / Mathf.Max(local.x, 0.001f), box.y / Mathf.Max(local.y, 0.001f), box.z / Mathf.Max(local.z, 0.001f));
        inst.transform.localScale = Vector3.one * f;

        b = WorldBounds(inst);
        Vector3 bottomCenter = new Vector3(b.center.x, b.min.y, b.center.z);
        Vector3 target = parent.position;
        inst.transform.position += target - bottomCenter;
        return inst;
    }

    // ================================================================ Personnages importés (textures PBR)

    private static Texture2D? CharTex(string folder, string file, bool linear, bool normal)
    {
        string path = ModelFolder + "/" + folder + "/Textures/" + file;
        if (!File.Exists(path)) return null;
        if (AssetImporter.GetAtPath(path) is TextureImporter ti)
        {
            bool dirty = false;
            var wantType = normal ? TextureImporterType.NormalMap : TextureImporterType.Default;
            if (ti.textureType != wantType) { ti.textureType = wantType; dirty = true; }
            if (!normal && ti.sRGBTexture == linear) { ti.sRGBTexture = !linear; dirty = true; }
            if (ti.maxTextureSize != 2048) { ti.maxTextureSize = 2048; dirty = true; }
            if (dirty) ti.SaveAndReimport();
        }
        return AssetDatabase.LoadAssetAtPath<Texture2D>(path);
    }

    private static Material CharMaterial(string name, string folder, string prefix, bool cutout)
    {
        string dir = ModelFolder + "/Generated";
        if (!AssetDatabase.IsValidFolder(dir)) AssetDatabase.CreateFolder(ModelFolder, "Generated");
        string path = dir + "/" + name + ".mat";
        var m = AssetDatabase.LoadAssetAtPath<Material>(path);
        if (m == null) { m = new Material(Shader.Find("Standard")); AssetDatabase.CreateAsset(m, path); }
        m.SetColor("_Color", Color.white);
        m.SetTexture("_MainTex", CharTex(folder, prefix + "_Albedo.png", false, false));

        Texture2D? ms = CharTex(folder, prefix + "_MetalSmooth.png", true, false);
        m.SetTexture("_MetallicGlossMap", ms);
        m.SetFloat("_GlossMapScale", 0.8f);
        if (ms != null) m.EnableKeyword("_METALLICGLOSSMAP"); else m.DisableKeyword("_METALLICGLOSSMAP");
        m.SetFloat("_Metallic", 0f);
        m.SetFloat("_Glossiness", 0.3f);

        Texture2D? ao = CharTex(folder, prefix + "_AO.png", true, false) ?? CharTex(folder, prefix + "_AO.jpg", true, false);
        m.SetTexture("_OcclusionMap", ao);
        m.SetFloat("_OcclusionStrength", 1f);

        Texture2D? nrm = CharTex(folder, prefix + "_Normal.png", true, true);
        m.SetTexture("_BumpMap", nrm);
        if (nrm != null) m.EnableKeyword("_NORMALMAP"); else m.DisableKeyword("_NORMALMAP");

        Texture2D? em = CharTex(folder, prefix + "_Emission.jpg", false, false);
        m.SetTexture("_EmissionMap", em);
        m.SetColor("_EmissionColor", em != null ? Color.white * 0.6f : Color.black);
        if (em != null) m.EnableKeyword("_EMISSION"); else m.DisableKeyword("_EMISSION");
        m.globalIlluminationFlags = MaterialGlobalIlluminationFlags.None;

        if (cutout)
        {
            m.SetFloat("_Mode", 1f);
            m.SetFloat("_Cutoff", 0.45f);
            m.SetOverrideTag("RenderType", "TransparentCutout");
            m.EnableKeyword("_ALPHATEST_ON");
            m.renderQueue = (int)UnityEngine.Rendering.RenderQueue.AlphaTest;
        }
        else
        {
            m.SetFloat("_Mode", 0f);
            m.SetOverrideTag("RenderType", "");
            m.DisableKeyword("_ALPHATEST_ON");
            m.renderQueue = -1;
        }
        EditorUtility.SetDirty(m);
        return m;
    }

    // Remplace les matériaux importés (sans textures) par des matériaux Standard texturés.
    private static void ApplyCharacterMaterials(GameObject inst, string folder)
    {
        Material body, head;
        if (folder == "Guide")
        {
            body = head = CharMaterial("Sara_FemaleWorker", "Guide", "Guide", false);
        }
        else
        {
            body = CharMaterial("Technicien_Corps", "Technicien", "Tech_Body", false);
            head = CharMaterial("Technicien_Tete", "Technicien", "Tech_Head", true);
        }
        foreach (Renderer r in inst.GetComponentsInChildren<Renderer>())
        {
            Material[] src = r.sharedMaterials;
            var dst = new Material[src.Length];
            for (int i = 0; i < src.Length; i++)
            {
                string n = src[i] != null ? src[i].name.ToLowerInvariant() : "";
                dst[i] = n.Contains("head") ? head : body;
            }
            r.sharedMaterials = dst;
            if (r is SkinnedMeshRenderer smr) smr.updateWhenOffscreen = false;
        }
    }

    // Fige le personnage dans la première image de son clip (pose naturelle debout), sans Animator actif.
    private static void PoseStatic(GameObject inst, GameObject asset)
    {
        string path = AssetDatabase.GetAssetPath(asset);
        AnimationClip? clip = null;
        foreach (Object o in AssetDatabase.LoadAllAssetsAtPath(path))
            if (o is AnimationClip ac && !ac.name.StartsWith("__preview__")) { clip = ac; break; }
        if (clip != null) clip.SampleAnimation(inst, 0f);
        Animator anim = inst.GetComponent<Animator>();
        if (anim != null) { anim.runtimeAnimatorController = null; anim.enabled = false; }

        // Recale les pieds au sol après la pose.
        float minY = float.MaxValue;
        foreach (SkinnedMeshRenderer smr in inst.GetComponentsInChildren<SkinnedMeshRenderer>())
        {
            var baked = new Mesh();
            smr.BakeMesh(baked, true);
            Matrix4x4 m = Matrix4x4.TRS(smr.transform.position, smr.transform.rotation, Vector3.one);
            foreach (Vector3 v in baked.vertices) minY = Mathf.Min(minY, m.MultiplyPoint3x4(v).y);
            Object.DestroyImmediate(baked);
        }
        if (minY < float.MaxValue)
            inst.transform.position += Vector3.up * (inst.transform.parent.position.y - minY);
    }

    // Rig automatique d'un modèle statique (sans squelette) : on crée hanches, genoux et épaules
    // aux proportions du personnage, on pondère chaque sommet, et TechnicianAvatar anime la marche.
    private static void AutoRig(GameObject inst, Transform body, TechnicianAvatar av, float H)
    {
        var verts = new List<Vector3>(); var norms = new List<Vector3>(); var tans = new List<Vector4>(); var uvs = new List<Vector2>();
        var subTris = new List<int[]>(); var mats = new List<Material>();
        foreach (MeshFilter mf in inst.GetComponentsInChildren<MeshFilter>())
        {
            Mesh? src = mf.sharedMesh; Renderer? r = mf.GetComponent<Renderer>();
            if (src == null || r == null) continue;
            Matrix4x4 toBody = body.worldToLocalMatrix * mf.transform.localToWorldMatrix;
            bool flip = toBody.determinant < 0f;
            int baseIdx = verts.Count;
            Vector3[] v = src.vertices; Vector3[] n = src.normals; Vector4[] t = src.tangents; Vector2[] uv = src.uv;
            for (int i = 0; i < v.Length; i++)
            {
                verts.Add(toBody.MultiplyPoint3x4(v[i]));
                norms.Add(n.Length > i ? toBody.MultiplyVector(n[i]).normalized : Vector3.up);
                if (t.Length > i) { Vector3 tv = toBody.MultiplyVector(new Vector3(t[i].x, t[i].y, t[i].z)).normalized; tans.Add(new Vector4(tv.x, tv.y, tv.z, flip ? -t[i].w : t[i].w)); }
                else tans.Add(new Vector4(1f, 0f, 0f, 1f));
                uvs.Add(uv.Length > i ? uv[i] : Vector2.zero);
            }
            Material[] sm = r.sharedMaterials;
            for (int sub = 0; sub < src.subMeshCount; sub++)
            {
                int[] tri = src.GetTriangles(sub);
                for (int k = 0; k < tri.Length; k++) tri[k] += baseIdx;
                if (flip) for (int k = 0; k < tri.Length; k += 3) { int tmp = tri[k + 1]; tri[k + 1] = tri[k + 2]; tri[k + 2] = tmp; }
                subTris.Add(tri);
                mats.Add(sm[Mathf.Min(sub, sm.Length - 1)]);
            }
        }
        if (verts.Count == 0) return;

        // Articulations estimées à partir du maillage (proportions mesurées sur le modèle).
        float MeanOf(System.Func<Vector3, bool> pick, System.Func<Vector3, float> val, float def)
        {
            double sum = 0; int c = 0;
            foreach (Vector3 p in verts) if (pick(p)) { sum += val(p); c++; }
            return c > 0 ? (float)(sum / c) : def;
        }
        float hipY = 0.47f * H, kneeY = 0.27f * H, shoulderY = 0.79f * H;
        float legXL = MeanOf(p => p.y > 0.30f * H && p.y < 0.36f * H && p.x < 0f, p => p.x, -0.075f * H);
        float legXR = MeanOf(p => p.y > 0.30f * H && p.y < 0.36f * H && p.x > 0f, p => p.x, 0.075f * H);
        float hipZ = MeanOf(p => p.y > 0.42f * H && p.y < 0.48f * H && Mathf.Abs(p.x) < 0.1f * H, p => p.z, 0f);
        float kneeZ = MeanOf(p => p.y > 0.25f * H && p.y < 0.29f * H, p => p.z, 0f);
        float shZ = MeanOf(p => p.y > 0.72f * H && p.y < 0.78f * H && Mathf.Abs(p.x) > 0.11f * H, p => p.z, 0f);

        Transform Bone(string name, Transform parent, Vector3 bodyPos)
        {
            var go = new GameObject(name).transform;
            go.SetParent(parent, false);
            go.position = body.TransformPoint(bodyPos);
            go.localRotation = Quaternion.identity;
            return go;
        }
        Transform legL = Bone("Os_HancheG", body, new Vector3(legXL, hipY, hipZ));
        Transform legR = Bone("Os_HancheD", body, new Vector3(legXR, hipY, hipZ));
        Transform kneeL = Bone("Os_GenouG", legL, new Vector3(legXL, kneeY, kneeZ));
        Transform kneeR = Bone("Os_GenouD", legR, new Vector3(legXR, kneeY, kneeZ));
        Transform armL = Bone("Os_EpauleG", body, new Vector3(-0.135f * H, shoulderY, shZ));
        Transform armR = Bone("Os_EpauleD", body, new Vector3(0.135f * H, shoulderY, shZ));
        Transform[] bones = { body, legL, legR, kneeL, kneeR, armL, armR };

        var weights = new BoneWeight[verts.Count];
        var inf = new List<KeyValuePair<int, float>>(4);
        for (int i = 0; i < verts.Count; i++)
        {
            Vector3 p = verts[i];
            float xn = p.x / H, yn = p.y / H, ax = Mathf.Abs(xn);
            bool left = p.x < 0f;
            float legW = Mathf.Clamp01((0.44f - yn) / 0.08f);
            if (yn > 0.36f) legW *= Mathf.Clamp01(ax / 0.03f);
            float kneeW = Mathf.Clamp01((0.29f - yn) / 0.04f);
            float armW = 0f;
            if (yn > 0.40f && yn < 0.82f)
            {
                float xt = yn < 0.70f ? 0.105f : Mathf.Lerp(0.105f, 0.125f, (yn - 0.70f) / 0.10f);
                armW = Mathf.Clamp01((ax - xt) / 0.025f);
            }
            float bodyW = Mathf.Max(0f, 1f - legW - armW);
            inf.Clear();
            inf.Add(new KeyValuePair<int, float>(0, bodyW));
            inf.Add(new KeyValuePair<int, float>(left ? 1 : 2, legW * (1f - kneeW)));
            inf.Add(new KeyValuePair<int, float>(left ? 3 : 4, legW * kneeW));
            inf.Add(new KeyValuePair<int, float>(left ? 5 : 6, armW));
            inf.Sort((a, b) => b.Value.CompareTo(a.Value));
            float tot = inf[0].Value + inf[1].Value + inf[2].Value + inf[3].Value;
            if (tot <= 0f) tot = 1f;
            weights[i] = new BoneWeight
            {
                boneIndex0 = inf[0].Key, weight0 = inf[0].Value / tot,
                boneIndex1 = inf[1].Key, weight1 = inf[1].Value / tot,
                boneIndex2 = inf[2].Key, weight2 = inf[2].Value / tot,
                boneIndex3 = inf[3].Key, weight3 = inf[3].Value / tot,
            };
        }

        var mesh = new Mesh { name = "Technicien_Rig", indexFormat = UnityEngine.Rendering.IndexFormat.UInt32 };
        mesh.SetVertices(verts); mesh.SetNormals(norms); mesh.SetTangents(tans); mesh.SetUVs(0, uvs);
        mesh.subMeshCount = subTris.Count;
        for (int s = 0; s < subTris.Count; s++) mesh.SetTriangles(subTris[s], s);
        mesh.boneWeights = weights;

        var skinGo = new GameObject("Modele_Technicien_Anime");
        skinGo.transform.SetParent(body, false);
        var poses = new Matrix4x4[bones.Length];
        for (int b = 0; b < bones.Length; b++) poses[b] = bones[b].worldToLocalMatrix * skinGo.transform.localToWorldMatrix;
        mesh.bindposes = poses;
        mesh.RecalculateBounds();

        string dir = ModelFolder + "/Generated";
        if (!AssetDatabase.IsValidFolder(dir)) AssetDatabase.CreateFolder(ModelFolder, "Generated");
        string meshPath = dir + "/Technicien_Rig.asset";
        AssetDatabase.DeleteAsset(meshPath);
        AssetDatabase.CreateAsset(mesh, meshPath);

        var smr = skinGo.AddComponent<SkinnedMeshRenderer>();
        smr.sharedMesh = mesh;
        smr.bones = bones;
        smr.rootBone = body;
        smr.sharedMaterials = mats.ToArray();
        Bounds lb = mesh.bounds; lb.Expand(0.6f);
        smr.localBounds = lb;
        smr.updateWhenOffscreen = false;
        smr.quality = SkinQuality.Bone4;

        Object.DestroyImmediate(inst);
        av.legL = legL; av.legR = legR; av.kneeL = kneeL; av.kneeR = kneeR; av.armL = armL; av.armR = armR;
    }

    // Anime le personnage avec le clip contenu dans son FBX (Mixamo « Idle »), en boucle.
    private static void AddIdleAnimation(GameObject inst, GameObject asset)
    {
        string path = AssetDatabase.GetAssetPath(asset);
        if (AssetImporter.GetAtPath(path) is ModelImporter imp)
        {
            ModelImporterClipAnimation[] clips = imp.clipAnimations.Length > 0 ? imp.clipAnimations : imp.defaultClipAnimations;
            bool changed = imp.clipAnimations.Length == 0;
            foreach (var c in clips)
                if (!c.loopTime) { c.loopTime = true; changed = true; }
            if (changed && clips.Length > 0) { imp.clipAnimations = clips; imp.SaveAndReimport(); }
        }
        AnimationClip? clip = null;
        foreach (Object o in AssetDatabase.LoadAllAssetsAtPath(path))
            if (o is AnimationClip ac && !ac.name.StartsWith("__preview__")) { clip = ac; break; }
        if (clip == null) return;

        string ctrlPath = ModelFolder + "/Generated/" + asset.name + "_Idle.controller";
        AssetDatabase.DeleteAsset(ctrlPath);
        var ctrl = UnityEditor.Animations.AnimatorController.CreateAnimatorControllerAtPathWithClip(ctrlPath, clip);

        Animator anim = inst.GetComponent<Animator>();
        if (anim == null) anim = inst.AddComponent<Animator>();
        anim.runtimeAnimatorController = ctrl;
        anim.applyRootMotion = false;
        anim.cullingMode = AnimatorCullingMode.AlwaysAnimate;
    }

    private static Bounds WorldBounds(GameObject go)
    {
        Renderer[] rs = go.GetComponentsInChildren<Renderer>();
        if (rs.Length == 0) return new Bounds(go.transform.position, Vector3.one);
        Bounds b = rs[0].bounds;
        foreach (Renderer r in rs) b.Encapsulate(r.bounds);
        return b;
    }

    // ================================================================ Matériaux et textures

    private static Mats CreateMaterials()
    {
        Directory.CreateDirectory(MaterialFolder);
        Directory.CreateDirectory(TextureFolder);

        var m = new Mats();
        m.floor = Textured("Sol", MakeTexture("sol_technique", 64, 64, FloorPixel), Color.white, 0.55f);
        m.wall = Textured("Mur", MakeTexture("mur_panneaux", 32, 32, WallPixel), Color.white, 0.25f);
        m.ceiling = GetMat("Plafond", new Color(0.09f, 0.1f, 0.12f), 0f, 0.1f);
        m.lightPanel = Emissive("DalleLumineuse", new Color(0.92f, 0.96f, 1f), 1.6f);
        m.trim = Emissive("LisereOrange", new Color(1f, 0.45f, 0.08f), 1.5f);
        m.skirting = GetMat("Plinthe", new Color(0.1f, 0.11f, 0.13f), 0.2f, 0.3f);
        m.frame = GetMat("ChassisBaie", new Color(0.42f, 0.45f, 0.5f), 0.7f, 0.55f);
        m.frameCyber = GetMat("ChassisS2", new Color(0.22f, 0.24f, 0.28f), 0.7f, 0.6f);
        m.frameBackup = GetMat("ChassisBackup", new Color(0.2f, 0.3f, 0.5f), 0.7f, 0.6f);
        m.frameInfra = GetMat("ChassisS1", new Color(0.3f, 0.28f, 0.24f), 0.7f, 0.55f);
        Texture2D doorTex = MakeTexture("porte_baie", 32, 64, RackDoorPixel, FilterMode.Point);
        m.door = Textured("PorteBaie", doorTex, Color.white, 0.9f);
        EnableEmission(m.door, Color.white * 1.2f, doorTex);
        m.status = Emissive("BarreEtat", Color.white, 1f);
        m.statusInfra = Emissive("BarreEtatS1", Color.white, 1f);
        m.beacon = Emissive("Gyrophare", new Color(0.15f, 0.9f, 0.35f), 0.6f);
        m.plate = GetMat("PlaqueSombre", new Color(0.05f, 0.06f, 0.08f), 0.3f, 0.6f);
        m.cable = GetMat("Cable", new Color(0.7f, 0.73f, 0.78f), 0.2f, 0.5f);
        m.packet = Emissive("Paquet", new Color(0.2f, 0.85f, 1f), 2f);
        m.cyanLine = Emissive("LigneCyan", new Color(0.2f, 0.85f, 1f), 1.2f);
        m.amberLine = Emissive("LigneAmbre", new Color(1f, 0.75f, 0.2f), 1.2f);
        m.yellow = Emissive("BandeJaune", new Color(0.95f, 0.8f, 0.1f), 0.6f);
        m.dark = GetMat("Noir", new Color(0.06f, 0.06f, 0.07f), 0.2f, 0.4f);
        m.metal = GetMat("Metal", new Color(0.62f, 0.65f, 0.7f), 0.8f, 0.6f);
        m.crac = Textured("GrilleClim", MakeTexture("grille", 32, 32, GrillPixel), Color.white, 0.4f);
        Texture2D screenTex = MakeTexture("ecran_noc", 64, 32, ScreenPixel, FilterMode.Point);
        m.screen = Textured("EcranNOC", screenTex, Color.white, 0.9f);
        EnableEmission(m.screen, Color.white * 1.3f, screenTex);
        m.screenFrame = GetMat("CadreEcran", new Color(0.1f, 0.1f, 0.12f), 0.5f, 0.7f);
        m.desk = GetMat("Bureau", new Color(0.35f, 0.37f, 0.42f), 0.3f, 0.5f);
        m.red = GetMat("Rouge", new Color(0.8f, 0.08f, 0.06f), 0.3f, 0.6f);
        m.exitGreen = Emissive("VertSortie", new Color(0.1f, 0.85f, 0.3f), 1.5f);
        m.cardboard = GetMat("Carton", new Color(0.62f, 0.45f, 0.26f), 0f, 0.1f);
        m.tray = GetMat("BacCables", new Color(0.3f, 0.32f, 0.35f), 0.7f, 0.5f);
        m.cableBundle = GetMat("Faisceau", new Color(0.9f, 0.75f, 0.1f), 0f, 0.3f);
        return m;
    }

    private static Material GetMat(string name, Color color, float metallic, float gloss)
    {
        string path = MaterialFolder + "/" + name + ".mat";
        var m = AssetDatabase.LoadAssetAtPath<Material>(path);
        if (m == null)
        {
            m = new Material(Shader.Find("Standard"));
            AssetDatabase.CreateAsset(m, path);
        }
        m.SetColor("_Color", color);
        m.SetFloat("_Metallic", metallic);
        m.SetFloat("_Glossiness", gloss);
        m.SetTexture("_MainTex", null);
        m.SetTexture("_EmissionMap", null);
        m.DisableKeyword("_EMISSION");
        m.SetColor("_EmissionColor", Color.black);
        EditorUtility.SetDirty(m);
        return m;
    }

    private static Material Emissive(string name, Color color, float intensity)
    {
        Material m = GetMat(name, color, 0f, 0.5f);
        EnableEmission(m, color * intensity, null);
        return m;
    }

    private static void EnableEmission(Material m, Color emission, Texture2D? map)
    {
        m.EnableKeyword("_EMISSION");
        m.globalIlluminationFlags = MaterialGlobalIlluminationFlags.None;
        m.SetColor("_EmissionColor", emission);
        if (map != null) m.SetTexture("_EmissionMap", map);
        EditorUtility.SetDirty(m);
    }

    private static Material Textured(string name, Texture2D tex, Color tint, float gloss)
    {
        Material m = GetMat(name, tint, 0f, gloss);
        m.SetTexture("_MainTex", tex);
        EditorUtility.SetDirty(m);
        return m;
    }

    // Copie d'un matériau texturé avec sa propre répétition (une par surface).
    private static Material Tiled(Material source, string name, Vector2 tiling)
    {
        string path = MaterialFolder + "/" + name + ".mat";
        var m = AssetDatabase.LoadAssetAtPath<Material>(path);
        if (m == null)
        {
            m = new Material(source);
            AssetDatabase.CreateAsset(m, path);
        }
        else
        {
            m.CopyPropertiesFromMaterial(source);
        }
        m.mainTextureScale = tiling;
        EditorUtility.SetDirty(m);
        return m;
    }

    private delegate Color PixelFunc(int x, int y);

    // Dalle de faux plancher 60 cm : gris-bleu, joint sombre.
    private static Color FloorPixel(int x, int y)
    {
        float n = Mathf.Abs(((x * 73856093) ^ (y * 19349663)) % 23) / 23f;
        Color c = new Color(0.47f, 0.51f, 0.58f) * (0.94f + 0.08f * n);
        if (x < 2 || y < 2) c = new Color(0.22f, 0.24f, 0.28f);
        else if (x < 3 || y < 3) c *= 0.85f;
        return c;
    }

    private static Color WallPixel(int x, int y)
    {
        Color c = new Color(0.58f, 0.6f, 0.65f) * (0.95f + 0.05f * Mathf.Abs(((x * 31) ^ (y * 17)) % 7) / 7f);
        if (x == 0 || y == 0) c *= 0.7f;
        return c;
    }

    private static Color GrillPixel(int x, int y)
    {
        return y % 4 < 2 ? new Color(0.08f, 0.09f, 0.1f) : new Color(0.55f, 0.58f, 0.62f);
    }

    // Porte vitrée de baie : fond noir, étagères grises, LED blanches / bleues / vertes / orange.
    private static Color RackDoorPixel(int x, int y)
    {
        Color c = new Color(0.025f, 0.03f, 0.04f);
        if (y % 16 == 0) return new Color(0.12f, 0.13f, 0.16f);
        if (x < 3 || x > 28) return c;
        if (y % 4 == 2 && x % 3 == 1)
        {
            int h = Mathf.Abs(x * 7 + y * 13) % 11;
            if (h <= 3) return new Color(0.75f, 0.85f, 1f);
            if (h <= 5) return new Color(0.2f, 0.45f, 1f);
            if (h <= 7) return new Color(0.2f, 1f, 0.45f);
            if (h == 8) return new Color(1f, 0.5f, 0.1f);
            return new Color(0.1f, 0.12f, 0.16f);
        }
        return c;
    }

    // Écran du poste NOC : fond bleu nuit, courbe de trafic et barres.
    private static Color ScreenPixel(int x, int y)
    {
        Color c = new Color(0.02f, 0.05f, 0.1f);
        float curve = 18f + 6f * Mathf.Sin(x * 0.35f) + 3f * Mathf.Sin(x * 1.1f);
        if (Mathf.Abs(y - curve) < 0.8f) return new Color(0.2f, 0.9f, 1f);
        if (x > 44 && y < 3 + (x * 7 % 9)) return new Color(0.2f, 0.95f, 0.45f);
        if (y == 26 && x % 2 == 0) return new Color(0.4f, 0.5f, 0.6f);
        return c;
    }

    private static Texture2D MakeTexture(string name, int w, int h, PixelFunc func, FilterMode filter = FilterMode.Bilinear)
    {
        string assetPath = TextureFolder + "/" + name + ".png";
        var tex = new Texture2D(w, h, TextureFormat.RGBA32, false);
        for (int y = 0; y < h; y++)
            for (int x = 0; x < w; x++)
            {
                Color c = func(x, y);
                c.a = 1f;
                tex.SetPixel(x, y, c);
            }
        File.WriteAllBytes(Path.Combine(Application.dataPath, "..", assetPath), tex.EncodeToPNG());
        Object.DestroyImmediate(tex);
        AssetDatabase.ImportAsset(assetPath, ImportAssetOptions.ForceUpdate);
        var importer = (TextureImporter)AssetImporter.GetAtPath(assetPath);
        if (importer != null)
        {
            importer.filterMode = filter;
            importer.wrapMode = TextureWrapMode.Repeat;
            importer.mipmapEnabled = true;
            importer.textureCompression = TextureImporterCompression.Uncompressed;
            importer.SaveAndReimport();
        }
        return AssetDatabase.LoadAssetAtPath<Texture2D>(assetPath);
    }

    // ================================================================ Primitives

    private static GameObject Block(Transform parent, string name, Vector3 worldPos, Vector3 scale, Material mat)
    {
        GameObject go = GameObject.CreatePrimitive(PrimitiveType.Cube);
        go.name = name;
        go.transform.SetParent(parent, false);
        go.transform.position = worldPos;
        go.transform.localScale = scale;
        go.GetComponent<Renderer>().sharedMaterial = mat;
        return go;
    }

    private static GameObject Prim(Transform parent, PrimitiveType type, string name, Vector3 localPos, Vector3 scale, Material mat)
    {
        GameObject go = GameObject.CreatePrimitive(type);
        go.name = name;
        go.transform.SetParent(parent, false);
        go.transform.localPosition = localPos;
        go.transform.localScale = scale;
        go.GetComponent<Renderer>().sharedMaterial = mat;
        return go;
    }

    private static void Part(Transform parent, string name, Vector3 localPos, Vector3 scale, Material mat)
    {
        NoCollider(Prim(parent, PrimitiveType.Cube, name, localPos, scale, mat));
    }

    // Quad horizontal visible d'en bas (plafond, dalles), sans collision.
    private static Renderer DownQuad(Transform parent, string name, Vector3 pos, Vector2 size, Material mat)
    {
        GameObject go = GameObject.CreatePrimitive(PrimitiveType.Quad);
        go.name = name;
        go.transform.SetParent(parent, false);
        go.transform.position = pos;
        go.transform.rotation = Quaternion.Euler(-90f, 0f, 0f);
        go.transform.localScale = new Vector3(size.x, size.y, 1f);
        Renderer r = go.GetComponent<Renderer>();
        r.sharedMaterial = mat;
        r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        NoCollider(go);
        return r;
    }

    private static Light PointLight(Transform parent, Vector3 pos, float range, float intensity, Color color)
    {
        var go = new GameObject("Lumiere");
        go.transform.SetParent(parent, false);
        go.transform.position = pos;
        Light l = go.AddComponent<Light>();
        l.type = LightType.Point;
        l.range = range;
        l.intensity = intensity;
        l.color = color;
        return l;
    }

    private static void NoCollider(GameObject go)
    {
        Collider c = go.GetComponent<Collider>();
        if (c != null) Object.DestroyImmediate(c);
    }

    // Texte 3D ; height = hauteur des lettres en mètres ; yRot 0 = lisible depuis l'entrée (-Z).
    private static void Label(Transform parent, string text, Vector3 worldPos, float height, Color color, float yRot)
    {
        var go = new GameObject("Texte_" + text);
        go.transform.SetParent(parent, false);
        go.transform.position = worldPos;
        go.transform.rotation = Quaternion.Euler(0f, yRot, 0f);
        var tm = go.AddComponent<TextMesh>();
        Font font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
        tm.font = font;
        tm.text = text;
        tm.fontSize = 64;
        tm.characterSize = height * 13f / 64f;
        tm.anchor = TextAnchor.MiddleCenter;
        tm.alignment = TextAlignment.Center;
        tm.color = color;
        go.GetComponent<MeshRenderer>().sharedMaterial = TextMaterial(font);
    }

    private static void SetBool(Object target, string field, bool value)
    {
        var so = new SerializedObject(target);
        so.FindProperty(field).boolValue = value;
        so.ApplyModifiedPropertiesWithoutUndo();
    }

    // Matériau des textes 3D : le shader de police d'Unity dessine par défaut PAR-DESSUS tout (ZTest Always),
    // ce qui fait voir les étiquettes à travers les murs. Ici le texte est caché par ce qui est devant lui.
    private static Material TextMaterial(Font font)
    {
        string path = MaterialFolder + "/Texte3D.mat";
        var m = AssetDatabase.LoadAssetAtPath<Material>(path);
        Shader? shader = Shader.Find("InfraVerse/Text3D");
        if (m == null)
        {
            m = new Material(shader != null ? shader : font.material.shader);
            AssetDatabase.CreateAsset(m, path);
        }
        else if (shader != null)
        {
            m.shader = shader;
        }
        m.mainTexture = font.material.mainTexture;
        m.color = Color.white;
        EditorUtility.SetDirty(m);
        return m;
    }

    private static void Set(Object target, string field, float value)
    {
        var so = new SerializedObject(target);
        so.FindProperty(field).floatValue = value;
        so.ApplyModifiedPropertiesWithoutUndo();
    }
}
