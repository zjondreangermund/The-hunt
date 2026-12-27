#if UNITY_EDITOR
using System;
using System.Linq;
using TheHunt.Gameplay;
using TheHunt.UI;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.UIElements;
using Unity.AI.Navigation;

namespace TheHunt.EditorTools
{
    public static class BlackthornPlaytestBuilder
    {
        private const string Output="Assets/_Project/Generated/Playtest";
        private const string VillagerPrefab="Assets/_Project/Generated/PlayableVillagers/Curly_Daydreamer_Playable.prefab";
        [MenuItem("THE HUNT/8 - Build Full Gameplay Playtest")]
        public static void Build()
        {
            var prefab=AssetDatabase.LoadAssetAtPath<GameObject>(VillagerPrefab);
            if(prefab==null)
            {
                EditorUtility.DisplayDialog("Playable model missing","Run THE HUNT > Build Playable Villagers first. Import your Meshy animated villagers before that step.","OK");
                return;
            }
            EnsureFolder("Assets/_Project/Generated");EnsureFolder(Output);
            var old=GameObject.Find("BLACKTHORN GAMEPLAY PLAYTEST");
            if(old!=null)Undo.DestroyObjectImmediate(old);
            var root=new GameObject("BLACKTHORN GAMEPLAY PLAYTEST");
            var ground=Cube(root.transform,"Riverbank Playtest Ground",new Vector3(0,-.35f,0),new Vector3(110,.7f,110),new Color(.22f,.27f,.20f));
            var navSurface=root.AddComponent<NavMeshSurface>();navSurface.collectObjects=CollectObjects.Children;navSurface.useGeometry=NavMeshCollectGeometry.PhysicsColliders;
            var water=Cube(root.transform,"Blackthorn River",new Vector3(0,-.05f,-23),new Vector3(95,.18f,12),new Color(.08f,.24f,.29f));
            BuildBoat(root.transform);
            var matchGo=new GameObject("Boat Extraction Match");matchGo.transform.SetParent(root.transform);
            var match=matchGo.AddComponent<BoatExtractionMatch>();
            var spawnRoot=new GameObject("Playtest Spawn Points").transform;spawnRoot.SetParent(root.transform);
            Transform[] spawns=new Transform[8];
            for(int i=0;i<spawns.Length;i++)spawns[i]=Point(spawnRoot,"Spawn "+i,new Vector3(-8+(i%4)*5,.1f,4+(i/4)*4));
            var routineRoot=new GameObject("Village Routine Destinations").transform;routineRoot.SetParent(root.transform);
            Transform[] routines={
                Point(routineRoot,"Tavern",new Vector3(-20,0,12)),Point(routineRoot,"Market",new Vector3(18,0,12)),
                Point(routineRoot,"Blacksmith",new Vector3(23,0,-8)),Point(routineRoot,"Church",new Vector3(-20,0,-5)),
                Point(routineRoot,"Forest Path",new Vector3(-35,0,24)),Point(routineRoot,"Well",new Vector3(0,0,10))
            };
            var landing=Point(root.transform,"Boat Landing",new Vector3(0,0,-16));
            CreatePickups(root.transform,match);
            CreateBoatStations(root.transform,match);
            CreateEvidence(root.transform,match);
            var directorGo=new GameObject("Playtest Director");directorGo.transform.SetParent(root.transform);
            var director=directorGo.AddComponent<BlackthornPlaytestDirector>();
            var ds=new SerializedObject(director);
            ds.FindProperty("match").objectReferenceValue=match;
            ds.FindProperty("villagerPrefab").objectReferenceValue=prefab;
            SetObjectArray(ds.FindProperty("spawnPoints"),spawns);
            SetObjectArray(ds.FindProperty("routinePoints"),routines);
            ds.FindProperty("boatLanding").objectReferenceValue=landing;
            ds.FindProperty("aiCount").intValue=7;ds.ApplyModifiedPropertiesWithoutUndo();
            var hud=new GameObject("Field Journal HUD");hud.transform.SetParent(root.transform);
            var doc=hud.AddComponent<UIDocument>();
            var panel=AssetDatabase.LoadAssetAtPath<PanelSettings>(Output+"/FieldJournalPanelSettings.asset");
            if(panel==null){panel=ScriptableObject.CreateInstance<PanelSettings>();AssetDatabase.CreateAsset(panel,Output+"/FieldJournalPanelSettings.asset");}
            doc.panelSettings=panel;
            var journal=hud.AddComponent<FieldJournalUI>();
            var js=new SerializedObject(journal);js.FindProperty("match").objectReferenceValue=match;js.FindProperty("localParticipantIndex").intValue=0;js.ApplyModifiedPropertiesWithoutUndo();
            var playerPresentation=new GameObject("Player Wristwatch Presentation");playerPresentation.transform.SetParent(root.transform);
            // Director assigns the spawned local actor to this presentation component at runtime.
            playerPresentation.AddComponent<PlaytestPresentationBinder>();
            if(Camera.main!=null){Camera.main.farClipPlane=350f;}
            navSurface.BuildNavMesh();
            EditorSceneManager.MarkSceneDirty(UnityEngine.SceneManagement.SceneManager.GetActiveScene());
            EditorSceneManager.SaveScene(UnityEngine.SceneManagement.SceneManager.GetActiveScene());
            AssetDatabase.SaveAssets();Selection.activeGameObject=root;
            EditorUtility.DisplayDialog("Blackthorn Playtest Built",
                "Test scene objects added to the active scene. Press Play: 1 human + 7 AI villagers, 2 hidden wolves, boat repairs, supply pickups, sabotage, evidence, journal and watch map.\n\nControls: WASD move, Shift run, E interact, G carry/drop, X sabotage (wolf), K attack (wolf), J journal, TAB watch map. The AI is a local prototype and not networked.","OK");
        }
        private static void BuildBoat(Transform parent)
        {
            var boat=new GameObject("The Last Crossing - Riverboat");boat.transform.SetParent(parent);boat.transform.position=new Vector3(0,.4f,-16);
            Cube(boat.transform,"Timber Hull",Vector3.zero,new Vector3(7,.55f,2.6f),new Color(.28f,.16f,.08f));
            Cube(boat.transform,"Deck",new Vector3(0,.34f,0),new Vector3(6.4f,.18f,2.25f),new Color(.47f,.31f,.16f));
            Cube(boat.transform,"Bow",new Vector3(0,.22f,1.45f),new Vector3(4,.3f,.45f),new Color(.3f,.18f,.09f));
            Cube(boat.transform,"Stern",new Vector3(0,.22f,-1.45f),new Vector3(4,.3f,.45f),new Color(.3f,.18f,.09f));
            Cube(boat.transform,"Mast",new Vector3(0,1.8f,0),new Vector3(.12f,3,.12f),new Color(.25f,.17f,.09f));
            Cube(boat.transform,"Canvas Sail",new Vector3(0,2.5f,.35f),new Vector3(2.4f,1.5f,.08f),new Color(.67f,.59f,.42f));
        }
        private static void CreatePickups(Transform parent,BoatExtractionMatch match)
        {
            for(int i=0;i<12;i++)
            {
                var go=GameObject.CreatePrimitive(PrimitiveType.Cube);go.name="Supply Material Cache "+(i+1);go.transform.SetParent(parent);
                go.transform.position=new Vector3(-15+(i%4)*10,.65f,-5-(i/4)*7);
                go.transform.localScale=new Vector3(.75f,.7f,.65f);go.GetComponent<Renderer>().sharedMaterial=Mat("Supply Crate",new Color(.43f,.27f,.12f));
                var it=go.AddComponent<BoatWorldInteractable>();SetInteractable(it,match,BoatInteractionType.MaterialPickup,BoatSystem.Hull,1,-1);
            }
        }
        private static void CreateBoatStations(Transform parent,BoatExtractionMatch match)
        {
            int n=0;
            foreach(BoatSystem system in Enum.GetValues(typeof(BoatSystem)))
            {
                Vector3 p=new Vector3(-5.5f+n*2.75f,.8f,-16);
                var visual=GameObject.CreatePrimitive(PrimitiveType.Cylinder);visual.name="Boat System Visual "+system;visual.transform.SetParent(parent);visual.transform.position=p;visual.transform.localScale=new Vector3(.55f,.18f,.55f);
                visual.GetComponent<Renderer>().sharedMaterial=Mat("Boat System "+system,Color.gray);
                var state=visual.AddComponent<BoatSystemVisual>();var vs=new SerializedObject(state);vs.FindProperty("match").objectReferenceValue=match;vs.FindProperty("system").enumValueIndex=(int)system;vs.ApplyModifiedPropertiesWithoutUndo();
                var install=GameObject.CreatePrimitive(PrimitiveType.Cube);install.name="Repair Install "+system;install.transform.SetParent(parent);install.transform.position=p+new Vector3(0,.55f,1.25f);install.transform.localScale=new Vector3(.8f,.8f,.8f);
                install.GetComponent<Renderer>().sharedMaterial=Mat("Repair Station",new Color(.48f,.37f,.22f));
                var ii=install.AddComponent<BoatWorldInteractable>();SetInteractable(ii,match,BoatInteractionType.InstallMaterial,system,1,-1);
                var secure=GameObject.CreatePrimitive(PrimitiveType.Sphere);secure.name="Repair Secure "+system;secure.transform.SetParent(parent);secure.transform.position=p+new Vector3(0,.4f,-1.25f);secure.transform.localScale=Vector3.one*.6f;
                secure.GetComponent<Renderer>().sharedMaterial=Mat("Secure Station",new Color(.24f,.42f,.3f));
                var si=secure.AddComponent<BoatWorldInteractable>();SetInteractable(si,match,BoatInteractionType.SecureSystem,system,1,-1);
                var sabotage=GameObject.CreatePrimitive(PrimitiveType.Cube);sabotage.name="Sabotage "+system;sabotage.transform.SetParent(parent);sabotage.transform.position=p+new Vector3(1.2f,.4f,0);sabotage.transform.localScale=Vector3.one*.35f;
                sabotage.GetComponent<Renderer>().sharedMaterial=Mat("Sabotage Marker",new Color(.55f,.13f,.12f));
                var wi=sabotage.AddComponent<BoatWorldInteractable>();SetInteractable(wi,match,BoatInteractionType.SabotageDamage,system,1,-1);
                n++;
            }
        }
        private static void CreateEvidence(Transform parent,BoatExtractionMatch match)
        {
            var clue=GameObject.CreatePrimitive(PrimitiveType.Cube);clue.name="Inspect Evidence - Broken Crate";clue.transform.SetParent(parent);
            clue.transform.position=new Vector3(7,.3f,-8);clue.transform.localScale=new Vector3(.55f,.3f,.55f);
            var evidence=match.gameObject.AddComponent<PlaytestEvidenceSeed>();
            evidence.Seed(match);
            var interact=clue.AddComponent<BoatWorldInteractable>();SetInteractable(interact,match,BoatInteractionType.Evidence,BoatSystem.Hull,1,0);
        }
        private static void SetInteractable(BoatWorldInteractable it,BoatExtractionMatch match,BoatInteractionType type,BoatSystem system,int amount,int evidence)
        {
            var so=new SerializedObject(it);so.FindProperty("match").objectReferenceValue=match;
            so.FindProperty("interaction").enumValueIndex=(int)type;so.FindProperty("boatSystem").enumValueIndex=(int)system;
            so.FindProperty("materialAmount").intValue=amount;so.FindProperty("evidenceIndex").intValue=evidence;so.ApplyModifiedPropertiesWithoutUndo();
        }
        private static void SetObjectArray(SerializedProperty prop,Transform[] values)
        {prop.arraySize=values.Length;for(int i=0;i<values.Length;i++)prop.GetArrayElementAtIndex(i).objectReferenceValue=values[i];}
        private static GameObject Cube(Transform parent,string name,Vector3 pos,Vector3 scale,Color color)
        {var go=GameObject.CreatePrimitive(PrimitiveType.Cube);go.name=name;go.transform.SetParent(parent);go.transform.localPosition=pos;go.transform.localScale=scale;go.GetComponent<Renderer>().sharedMaterial=Mat(name,color);return go;}
        private static Transform Point(Transform parent,string name,Vector3 pos)
        {var go=new GameObject(name);go.transform.SetParent(parent);go.transform.position=pos;go.hideFlags=HideFlags.None;return go.transform;}
        private static Material Mat(string name,Color color)
        {var mat=AssetDatabase.LoadAssetAtPath<Material>(Output+"/"+name.Replace(" ","_")+".mat");if(mat==null){var shader=Shader.Find("Universal Render Pipeline/Lit")??Shader.Find("Standard");mat=new Material(shader);AssetDatabase.CreateAsset(mat,Output+"/"+name.Replace(" ","_")+".mat");}if(mat.HasProperty("_BaseColor"))mat.SetColor("_BaseColor",color);if(mat.HasProperty("_Color"))mat.SetColor("_Color",color);return mat;}
        private static void EnsureFolder(string path){if(AssetDatabase.IsValidFolder(path))return;string parent=System.IO.Path.GetDirectoryName(path).Replace("\\","/");string name=System.IO.Path.GetFileName(path);if(!AssetDatabase.IsValidFolder(parent))EnsureFolder(parent);AssetDatabase.CreateFolder(parent,name);}
    }
}
#endif