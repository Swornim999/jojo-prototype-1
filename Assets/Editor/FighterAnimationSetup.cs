using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.Animations;
using UnityEditor.SceneManagement;
using UnityEngine;

// One menu command that sets up all fighter animation: clip import, Animator Controller and both
// fighters in SampleScene. Safe to run again, for example after downloading a better clip.
// To replace a stand-in clip, save the new FBX as Assets/Mixamo/X Bot@<StateName>.fbx and rerun.
public static class FighterAnimationSetup
{
    const string Folder = "Assets/Mixamo/";
    const string ModelPath = Folder + "X Bot.fbx";
    const string ControllerPath = Folder + "FighterAnimation.controller";
    const string ScenePath = "Assets/Scenes/SampleScene.unity";
    const string MaterialFolder = "Assets/Materials";
    const string SkinFolder = "Assets/Jojo/Prefabs/";
    const string PlayerSkin = SkinFolder + "JotaroPart3.prefab", EnemySkin = SkinFolder + "DIO.prefab";
    const string EnemyStandSkin = SkinFolder + "ZaWarudo.prefab"; // the player's Stand is built by StarPlatinumRigBuilder
    const float PlayerHeight = 1.5f, EnemyHeight = 1.53f, StandHeight = 1.55f; // ankle to head bone

    // Walking at 3.4 units a second lets the walk clip (1.68) play at about 2x without sliding feet
    const float MoveSpeed = 3.4f;
    const float UltPunchInterval = 0.14f; // matches Fighter.ultPunchInterval
    const float StepTime = 0.65f; // seconds for the two steps back or forward

    class Slot
    {
        public string state, standIn;     // standIn = the clip file to use until a dedicated one exists
        public float first, last, speed;  // frames of the stand-in clip, and the playback speed
        public bool loop, mirror;
        public AttackStats attack;        // set for attacks, so a dedicated clip can be cut to fit

        public Slot(string state, string standIn, float first, float last, float speed,
                    bool loop = false, bool mirror = false, AttackStats attack = null)
        {
            this.state = state; this.standIn = standIn; this.first = first; this.last = last;
            this.speed = speed; this.loop = loop; this.mirror = mirror; this.attack = attack;
        }
    }

    // Frame numbers were measured from these clips: the strike lands exactly when the hitbox switches on.
    // (contact frame = first + startup * 30 * speed)
    static Slot[] Slots()
    {
        var stats = new GameObject("stats") { hideFlags = HideFlags.HideAndDontSave };
        var fighter = stats.AddComponent<Fighter>(); // reading the default attack timings
        AttackStats light = fighter.light, heavy = fighter.heavy, ult = fighter.ult;
        Object.DestroyImmediate(stats);

        var list = new List<Slot>
        {
            new Slot("Idle",  "Fighting Idle", 0, 113, 1f, loop: true),
            new Slot("Walk",  "Walking",       0, 31, 2f, loop: true),
            new Slot("Punch", "Combo Punch",   22, 52, 2f, attack: light),   // contact frame 28
            new Slot("Heavy", "Combo Punch",   47, 77, 1f, mirror: true, attack: heavy), // contact 56
            new Slot("Ult",   "Combo Punch",   41, 89, 1.1f, attack: ult),   // contact 56, then a flurry
            new Slot("Block", "Body Block",    28, 37, 1.5f),                // raise the guard and hold
            new Slot("Hit",   "Getting Hit",   30, 51, 2f),                  // 0.35 s, same as hit stun
            new Slot("Death", "Falling Down",  8, 68, 1.2f),
        };
        if (File.Exists(Folder + "X Bot@Jump.fbx")) list.Add(new Slot("Jump", "Jump", 0, 0, 1f));
        if (File.Exists(Folder + "X Bot@Stunned.fbx")) list.Add(new Slot("Stunned", "Stunned", 0, 0, 1f, loop: true));
        return list.ToArray();
    }

    // The heavy attack as one 3 second clip, using only the hands. The times match Fighter:
    // quick punches land at 0.3, 0.6 ... 2.1 s, then a wind-up and the heavy blow at 2.5 s.
    static AnimationClip BuildHandCombo(AnimationClip idle)
    {
        return StunClipBuilder.Build("Assets/Mixamo/HeavyCombo.anim", idle, rig =>
        {
            float t = rig.time;
            float right = 0f, left = 0f;
            for (int i = 0; i < 7; i++)
            {
                // each punch is fully out at its moment and pulled back 0.2 s either side
                float out_ = Mathf.Clamp01(1f - Mathf.Abs(t - (0.34f + 0.3f * i)) / 0.2f);
                if (i % 2 == 0) right = Mathf.Max(right, out_);
                else left = Mathf.Max(left, out_);
            }

            float windUp = Mathf.Clamp01(1f - Mathf.Abs(t - 2.35f) / 0.15f);
            float blow = Mathf.Clamp01(Mathf.Min((t - 2.38f) / 0.12f, (2.95f - t) / 0.3f));
            right = Mathf.Max(right, blow);

            rig.sway = 0f;
            rig.BendKnees(18f + blow * 10f);
            rig.Lean(spine: 8f + blow * 16f, chest: 5f + blow * 8f, neck: -3f, head: -6f - blow * 8f);
            rig.Twist((left - right) * 20f + windUp * 35f - blow * 15f);
            rig.Punch(left: false, amount: right * (1f - windUp));
            rig.Punch(left: true, amount: left);
        }, length: 3f, steps: 90, loop: false);
    }

    // Both poses snap into place in a quarter of a second, then hold with a slow breath
    static float Snap(float time) => Mathf.SmoothStep(0f, 1f, time / 0.25f);

    // One arm thrust up with the index finger out, the other hand on the hip, feet apart
    static AnimationClip BuildPointPose(AnimationClip idle) =>
        StunClipBuilder.Build("Assets/Mixamo/PosePoint.anim", idle, rig =>
        {
            float p = Snap(rig.time), breath = Mathf.Sin(rig.time * 3f);
            rig.Spread(9f * p);
            rig.Lean(spine: (-7f + breath) * p, chest: -6f * p, neck: 0f, head: 6f * p);
            rig.Twist(-14f * p);

            Vector3 down = rig.From(HumanBodyBones.RightUpperArm, 0.12f, -0.55f, 0.05f);
            Vector3 up = rig.From(HumanBodyBones.RightUpperArm, 0.1f, 0.6f, 0.2f);
            rig.Reach(false, Vector3.Lerp(down, up, p), new Vector3(1f, -0.2f, -0.2f));

            Vector3 side = rig.From(HumanBodyBones.LeftUpperArm, -0.12f, -0.55f, 0.05f);
            Vector3 hip = rig.From(HumanBodyBones.Hips, -0.19f, 0.08f, 0.04f);
            rig.Reach(true, Vector3.Lerp(side, hip, p), new Vector3(-1f, 0f, -0.35f));
        }, length: 2f, steps: 40, loop: false, fingers: (time, muscles) =>
        {
            for (int i = 0; i < muscles.Length; i++)
            {
                string name = HumanTrait.MuscleName[i];
                if (!name.StartsWith("Right") || !name.EndsWith("Stretched")) continue;
                if (name.Contains("Index")) muscles[i] = Mathf.Lerp(muscles[i], 0.8f, Snap(time));
                else if (name.Contains("Middle") || name.Contains("Ring") || name.Contains("Little"))
                    muscles[i] = Mathf.Lerp(muscles[i], -0.8f, Snap(time));
            }
        });

    // Back turned to the opponent, both arms wide as if embracing the air, head looking over the shoulder
    static AnimationClip BuildEmbracePose(AnimationClip idle) =>
        StunClipBuilder.Build("Assets/Mixamo/PoseEmbrace.anim", idle, rig =>
        {
            float p = Snap(rig.time), breath = Mathf.Sin(rig.time * 3f);
            rig.Spread(8f * p);
            rig.Lean(spine: (-13f + breath * 1.5f) * p, chest: -9f * p, neck: -4f * p, head: -5f * p);

            foreach (bool left in new[] { false, true })
            {
                float s = left ? -1f : 1f;
                var shoulder = left ? HumanBodyBones.LeftUpperArm : HumanBodyBones.RightUpperArm;
                Vector3 down = rig.From(shoulder, s * 0.12f, -0.55f, 0.05f);
                Vector3 wide = rig.From(shoulder, s * 0.55f, 0.2f + breath * 0.02f, 0.2f);
                rig.Reach(left, Vector3.Lerp(down, wide, p), new Vector3(0f, -1f, -0.3f));
            }

            rig.TurnBody(-140f * p);
            rig.TurnHead(-55f * p);
        }, length: 2f, steps: 40, loop: false);

    [MenuItem("Jojolion/Setup Fighter Animation")]
    public static void Run()
    {
        if (EditorApplication.isPlaying || EditorSceneManager.GetActiveScene().path != ScenePath)
        {
            Debug.LogError("Stop Play mode and open " + ScenePath + " first.");
            return;
        }

        var clips = ImportClips(Slots(), out var speeds);

        // No downloaded jump clip? Build one from the idle pose.
        if (!File.Exists(Folder + "X Bot@Jump.fbx"))
        {
            clips["Jump"] = JumpClipBuilder.Build(clips["Idle"]);
            speeds["Jump"] = 1f;
        }

        // Two steps as one clip that plays once, in each direction
        foreach (bool forward in new[] { false, true })
        {
            string state = forward ? "StepForward" : "StepBack";
            clips[state] = StepClipBuilder.Build(clips["Walk"], state, forward);
            speeds[state] = clips[state].length / StepTime;
        }

        // Our own dizzy and lying-down animations, unless clips with these names were downloaded
        if (!File.Exists(Folder + "X Bot@Stunned.fbx"))
        {
            clips["Stunned"] = StunClipBuilder.HoldingHead(clips["Idle"]);
            speeds["Stunned"] = 1f;
        }
        clips["StunnedStand"] = StunClipBuilder.AboutToFall(clips["Idle"]);
        speeds["StunnedStand"] = 1f;
        if (!File.Exists(Folder + "X Bot@Ult.fbx"))
        {
            // A looping barrage: two punches in each loop, matched to the punches that land
            clips["Ult"] = StunClipBuilder.Build("Assets/Mixamo/Ult.anim", clips["Idle"], rig =>
            {
                float right = 0.5f + 0.5f * Mathf.Sin(rig.phase * Mathf.PI * 2f);
                rig.sway = 0f;
                rig.BendKnees(20f);
                rig.Lean(spine: 10f, chest: 6f, neck: -4f, head: -6f);
                rig.Twist(Mathf.Lerp(22f, -22f, right));
                rig.Punch(left: false, amount: right);
                rig.Punch(left: true, amount: 1f - right);
            }, length: 0.4f, steps: 12);
            speeds["Ult"] = 0.4f / (2f * UltPunchInterval); // one punch for each punch that lands
        }
        if (!File.Exists(Folder + "X Bot@Death.fbx"))
        {
            clips["Death"] = PoseClipBuilder.Death(clips["Idle"]);
            speeds["Death"] = 1f;
        }

        if (!File.Exists(Folder + "X Bot@Heavy.fbx"))
        {
            clips["Heavy"] = BuildHandCombo(clips["Idle"]);
            speeds["Heavy"] = 1f;
        }

        clips["PosePoint"] = BuildPointPose(clips["Idle"]);
        clips["PoseEmbrace"] = BuildEmbracePose(clips["Idle"]);
        speeds["PosePoint"] = speeds["PoseEmbrace"] = 1f;

        var controller = BuildController(clips, speeds);
        SetupScene(controller);
        Debug.Log("Fighter animation setup finished.");
    }

    static Dictionary<string, AnimationClip> ImportClips(Slot[] slots, out Dictionary<string, float> speeds)
    {
        speeds = new Dictionary<string, float>();

        // Use a dedicated "X Bot@<State>.fbx" when there is one, otherwise the stand-in
        var bySource = slots.GroupBy(s =>
        {
            string dedicated = Folder + "X Bot@" + s.state + ".fbx";
            return File.Exists(dedicated) ? dedicated : Folder + "X Bot@" + s.standIn + ".fbx";
        });

        var result = new Dictionary<string, AnimationClip>();
        foreach (var group in bySource)
        {
            string path = group.Key;
            var importer = AssetImporter.GetAtPath(path) as ModelImporter;
            if (importer == null) { Debug.LogError("Missing clip file: " + path); continue; }

            importer.animationType = ModelImporterAnimationType.Human;
            importer.avatarSetup = ModelImporterAvatarSetup.CreateFromThisModel;
            importer.SaveAndReimport();

            var definitions = new List<ModelImporterClipAnimation>();
            foreach (var slot in group)
            {
                var d = importer.defaultClipAnimations[0]; // a fresh copy each time
                bool dedicated = path.EndsWith("@" + slot.state + ".fbx");
                float speed = slot.speed;
                d.name = slot.state;
                if (!dedicated)
                {
                    d.firstFrame = slot.first;
                    d.lastFrame = slot.last;
                    d.mirror = slot.mirror;
                }
                else if (slot.attack != null)
                {
                    // A new attack clip plays from start to end, squeezed into the attack's total time.
                    // Trim it by hand afterwards if the strike does not line up (see docs/animation-list.md).
                    float total = slot.attack.startup + slot.attack.active + slot.attack.recovery;
                    speed = (d.lastFrame - d.firstFrame) / 30f / total;
                }
                else speed = slot.state == "Walk" ? slot.speed : 1f;

                speeds[slot.state] = speed;
                d.loopTime = slot.loop;
                d.loopPose = slot.loop;
                // Keep the body upright and in place: the Rigidbody does all the moving
                d.lockRootRotation = true;
                d.keepOriginalOrientation = true;
                d.lockRootHeightY = true;
                d.keepOriginalPositionY = slot.state == "Death";
                d.heightFromFeet = slot.state != "Death";
                d.lockRootPositionXZ = false;
                definitions.Add(d);
            }

            importer.clipAnimations = definitions.ToArray();
            importer.SaveAndReimport();

            foreach (var clip in AssetDatabase.LoadAllAssetsAtPath(path).OfType<AnimationClip>())
                if (!clip.name.StartsWith("__preview")) result[clip.name] = clip;
        }
        return result;
    }

    static AnimatorController BuildController(Dictionary<string, AnimationClip> clips, Dictionary<string, float> speeds)
    {
        // Edit the existing asset so the scene keeps pointing at it
        var controller = AssetDatabase.LoadAssetAtPath<AnimatorController>(ControllerPath);
        if (controller == null) controller = AnimatorController.CreateAnimatorControllerAtPath(ControllerPath);

        var machine = controller.layers[0].stateMachine;
        foreach (var child in machine.states.ToArray()) machine.RemoveState(child.state);

        int row = 0;
        foreach (var pair in speeds)
        {
            var state = machine.AddState(pair.Key, new Vector3(300f, 60f * row++));
            state.motion = clips[pair.Key];
            state.speed = pair.Value;
            if (pair.Key == "Idle") machine.defaultState = state;
        }

        // Backing away is the walk clip played in reverse
        var back = machine.AddState("WalkBack", new Vector3(300f, 60f * row));
        back.motion = clips["Walk"];
        back.speed = -speeds["Walk"] * 0.85f;

        EditorUtility.SetDirty(controller);
        AssetDatabase.SaveAssets();
        return controller;
    }

    static Material GetMaterial(string name, string shaderName, Color? colour)
    {
        string path = MaterialFolder + "/" + name + ".mat";
        var material = AssetDatabase.LoadAssetAtPath<Material>(path);
        if (material != null) return material;

        if (!AssetDatabase.IsValidFolder(MaterialFolder)) AssetDatabase.CreateFolder("Assets", "Materials");
        material = new Material(Shader.Find(shaderName));
        if (colour.HasValue) material.color = colour.Value;
        AssetDatabase.CreateAsset(material, path);
        return material;
    }

    // The child called "name" as an instance of this skin. A different model there is replaced.
    static GameObject SkinChild(Transform parent, string name, GameObject skin)
    {
        var found = parent.Find(name);
        if (found != null && PrefabUtility.GetCorrespondingObjectFromSource(found.gameObject) == skin)
            return found.gameObject;
        if (found != null) Object.DestroyImmediate(found.gameObject);

        var child = (GameObject)PrefabUtility.InstantiatePrefab(skin, parent);
        child.name = name;
        return child;
    }

    // The Animator on a skin, with the Humanoid avatar that lets the Mixamo clips drive it
    static Animator HumanAnimator(GameObject model)
    {
        var animator = model.GetComponent<Animator>();
        if (animator == null) animator = model.AddComponent<Animator>();
        if (animator.avatar != null && animator.avatar.isHuman) return animator;

        var mesh = model.GetComponentInChildren<SkinnedMeshRenderer>(true).sharedMesh;
        animator.avatar = AssetDatabase.LoadAllAssetsAtPath(AssetDatabase.GetAssetPath(mesh)).OfType<Avatar>().First();
        return animator;
    }

    // Skins come in different sizes, so scale each one to the same ankle-to-head-bone height.
    // Bones are used because some skins report renderer bounds much bigger than what you see.
    static float ScaleFor(GameObject skin, float headHeight)
    {
        var copy = Object.Instantiate(skin);
        var animator = HumanAnimator(copy);
        float height = animator.GetBoneTransform(HumanBodyBones.Head).position.y
                       - animator.GetBoneTransform(HumanBodyBones.LeftFoot).position.y;
        Object.DestroyImmediate(copy);
        return headHeight / height;
    }

    // A see-through version of one of the skin's materials, keeping its texture
    static Material StandMaterial(Material source, Color aura, string owner)
    {
        if (!AssetDatabase.IsValidFolder(MaterialFolder + "/Stands")) AssetDatabase.CreateFolder(MaterialFolder, "Stands");
        var material = GetMaterial("Stands/" + owner + "_" + source.name, "Jojolion/StandAura", null);
        material.SetTexture("_BaseMap", source.mainTexture);
        material.SetColor("_BaseColor", aura);
        material.SetFloat("_Skin", 1f);
        material.SetFloat("_ZWrite", 1f);
        EditorUtility.SetDirty(material);
        return material;
    }

    // The Stand: a see-through model, hidden until it is summoned
    static void SetupStand(Fighter fighter, GameObject model, AnimatorController controller,
                           Material trail, Color aura, bool isEnemy)
    {
        GameObject ghost = SkinChild(fighter.transform, "Stand", model);
        ghost.transform.localScale = model.transform.localScale;

        foreach (var skin in ghost.GetComponentsInChildren<SkinnedMeshRenderer>(true))
        {
            var originals = PrefabUtility.GetCorrespondingObjectFromSource(skin).sharedMaterials;
            skin.sharedMaterials = originals
                .Select(m => StandMaterial(m, aura, isEnemy ? "Enemy" : "Player")).ToArray();
            skin.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            PrefabUtility.RecordPrefabInstancePropertyModifications(skin);
        }

        var animator = HumanAnimator(ghost);
        animator.runtimeAnimatorController = controller;
        animator.applyRootMotion = false;

        var driver = ghost.GetComponent<FighterAnimator>();
        if (driver == null) driver = ghost.AddComponent<FighterAnimator>();
        driver.fighter = fighter; // so it copies every move of its user

        var flair = ghost.GetComponent<FighterFlair>();
        if (flair == null) flair = ghost.AddComponent<FighterFlair>();
        flair.trailMaterial = trail;
        flair.aura = aura;

        var summon = fighter.GetComponent<StandSummon>();
        if (summon == null) summon = fighter.gameObject.AddComponent<StandSummon>();
        summon.standModel = ghost.transform;
        summon.summonPose = isEnemy ? "PoseEmbrace" : "PosePoint";
        summon.poseTime = 2f;
        summon.userModel = fighter.transform.Find("Model");
        summon.floatOffset = new Vector3(0f, -1f, 0f);
        summon.hoverHeight = 0.4f;
        summon.bobHeight = 0.15f;
        // StandSummon replaces the model's scale with this, so it includes the skin's own scale
        summon.size = 1.1f * model.transform.localScale.x * ScaleFor(model, StandHeight);
        summon.retreatDistance = 1.7f;
        summon.stepTime = StepTime;

        ghost.SetActive(false);
        foreach (var changed in new Object[] { ghost, ghost.transform, animator, driver, flair, summon })
        {
            EditorUtility.SetDirty(changed);
            PrefabUtility.RecordPrefabInstancePropertyModifications(changed);
        }
    }

    // Puts the character skins on both fighters without rebuilding the clips
    [MenuItem("Jojolion/Apply Character Skins")]
    public static void ApplySkins()
    {
        if (EditorApplication.isPlaying || EditorSceneManager.GetActiveScene().path != ScenePath)
        {
            Debug.LogError("Stop Play mode and open " + ScenePath + " first.");
            return;
        }
        SetupScene(AssetDatabase.LoadAssetAtPath<AnimatorController>(ControllerPath));
        Debug.Log("Character skins applied.");
    }

    static void SetupScene(AnimatorController controller)
    {
        var playerStand = AssetDatabase.LoadAssetAtPath<GameObject>(StarPlatinumRigBuilder.PrefabPath);
        if (playerStand == null) playerStand = StarPlatinumRigBuilder.Build();
        var trail = GetMaterial("AttackTrail", "Sprites/Default", null);

        // Include switched-off fighters, so a disabled Enemy is not silently skipped
        foreach (var fighter in Object.FindObjectsByType<Fighter>(FindObjectsInactive.Include, FindObjectsSortMode.None))
        {
            if (!fighter.gameObject.activeSelf)
            {
                fighter.gameObject.SetActive(true);
                EditorUtility.SetDirty(fighter.gameObject);
                Debug.Log(fighter.name + " was switched off; the setup switched it on.");
            }

            bool isEnemy = fighter.GetComponent<DummyAIInput>() != null;

            // The old blank placeholder
            var blank = fighter.transform.Find("X Bot");
            if (blank != null) Object.DestroyImmediate(blank.gameObject);

            // By name, because the Stand is also an animated child
            var skinAsset = AssetDatabase.LoadAssetAtPath<GameObject>(isEnemy ? EnemySkin : PlayerSkin);
            GameObject child = SkinChild(fighter.transform, "Model", skinAsset);
            child.transform.localPosition = new Vector3(0f, -1f, 0f);       // feet on the floor
            child.transform.localRotation = Quaternion.Euler(0f, 90f, 0f); // face the fighter's +X
            child.transform.localScale = skinAsset.transform.localScale * ScaleFor(skinAsset, isEnemy ? EnemyHeight : PlayerHeight);

            // A collider on the model confuses the ground check and the hit detection
            foreach (var box in child.GetComponents<BoxCollider>()) Object.DestroyImmediate(box);

            var animator = HumanAnimator(child);
            animator.runtimeAnimatorController = controller;
            animator.applyRootMotion = false;
            animator.updateMode = AnimatorUpdateMode.Normal; // so hit stop also freezes the pose

            var driver = child.GetComponent<FighterAnimator>();
            if (driver == null) driver = child.AddComponent<FighterAnimator>();
            driver.fighter = fighter;

            var flair = child.GetComponent<FighterFlair>();
            if (flair == null) flair = child.AddComponent<FighterFlair>();
            flair.trailMaterial = trail;
            flair.aura = isEnemy ? new Color(1f, 0.65f, 0.15f) : new Color(0.55f, 0.3f, 1f);

            var standSkin = isEnemy ? AssetDatabase.LoadAssetAtPath<GameObject>(EnemyStandSkin) : playerStand;
            SetupStand(fighter, standSkin, controller, trail, flair.aura, isEnemy);

            var menace = fighter.GetComponent<MenaceEffect>();
            if (menace == null) menace = fighter.gameObject.AddComponent<MenaceEffect>();
            menace.colour = flair.aura;
            EditorUtility.SetDirty(menace);

            // Hide the placeholder capsule and hitbox cube; their colliders stay
            var capsule = fighter.GetComponent<MeshRenderer>();
            if (capsule != null) capsule.enabled = false;
            if (fighter.hitbox != null && fighter.hitbox.TryGetComponent(out MeshRenderer cube)) cube.enabled = false;

            fighter.moveSpeed = MoveSpeed;

            foreach (var changed in new Object[] { child.transform, animator, driver, flair, fighter })
            {
                EditorUtility.SetDirty(changed);
                PrefabUtility.RecordPrefabInstancePropertyModifications(changed);
            }
        }

        var scene = EditorSceneManager.GetActiveScene();
        EditorSceneManager.MarkSceneDirty(scene);
        EditorSceneManager.SaveScene(scene);
    }
}
