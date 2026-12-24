#if UNITY_EDITOR
using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEditor.Build;
using UnityEditor.Build.Reporting;
using UnityEngine;
using UnityEngine.AI;
using UnityEngine.SceneManagement;
using Unity.AI.Navigation;

namespace TheHunt.EditorTools
{
    public static class BlackthornProjectSetup
    {
        private const string ScenePath = "Assets/_Project/Scenes/BlackthornVillage.unity";
        private const string ArtPath = "Assets/_Project/Generated";
        private const string MaterialsPath = ArtPath + "/Materials";

        [MenuItem("THE HUNT/1 - Prepare Project")]
        public static void PrepareProject()
        {
            EnsureFolder("Assets/_Project");
            EnsureFolder("Assets/_Project/Scenes");
            EnsureFolder(ArtPath);
            EnsureFolder(MaterialsPath);
            EnsureFolder("Assets/_Project/Art/Characters");
            EnsureFolder("Assets/_Project/Art/Environment");
            EnsureFolder("Assets/_Project/Prefabs");
            EnsureFolder("Assets/_Project/Settings");

            EditorBuildSettings.scenes = new[]
            {
                new EditorBuildSettingsScene(ScenePath, true)
            };

            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();
            EditorUtility.DisplayDialog("THE HUNT - Project Ready",
                "Project folders and build scene settings are prepared. Next choose THE HUNT > 2 - Build Blackthorn Village.",
                "Continue");
        }

        [MenuItem("THE HUNT/2 - Build Blackthorn Village")]
        public static void BuildVillage()
        {
            PrepareFolders();
            if (File.Exists(ScenePath) &&
                !EditorUtility.DisplayDialog("Build Blackthorn Village",
                    "Replace the generated BlackthornVillage scene? Any manual changes in that scene will be lost.",
                    "Replace Scene", "Cancel"))
                return;

            var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            var root = new GameObject("BLACKTHORN_VILLAGE");
            var groundRoot = new GameObject("01 - Terrain and Roads");
            groundRoot.transform.SetParent(root.transform);
            var buildingsRoot = new GameObject("02 - District Blockouts");
            buildingsRoot.transform.SetParent(root.transform);
            var propsRoot = new GameObject("03 - Village Props");
            propsRoot.transform.SetParent(root.transform);
            var routesRoot = new GameObject("04 - NPC Destinations");
            routesRoot.transform.SetParent(root.transform);
            var actorsRoot = new GameObject("05 - Test Actors");
            actorsRoot.transform.SetParent(root.transform);

            var grass = Mat("Grass", new Color(0.22f, 0.30f, 0.20f));
            var road = Mat("Packed Earth", new Color(0.38f, 0.31f, 0.23f));
            var stone = Mat("Village Stone", new Color(0.43f, 0.43f, 0.40f));
            var timber = Mat("Tavern Timber", new Color(0.31f, 0.17f, 0.10f));
            var plaster = Mat("House Plaster", new Color(0.63f, 0.57f, 0.43f));
            var church = Mat("Church Stone", new Color(0.55f, 0.55f, 0.51f));
            var dark = Mat("Mine Rock", new Color(0.19f, 0.20f, 0.19f));
            var water = Mat("River Water", new Color(0.10f, 0.27f, 0.34f, 0.9f));

            Block(groundRoot.transform, "Playable Ground", new Vector3(0,-0.55f,0), new Vector3(112,1,112), grass);
            Block(groundRoot.transform, "Central Square", new Vector3(0,0.02f,0), new Vector3(24,0.12f,24), stone);
            Block(groundRoot.transform, "North Road", new Vector3(0,0.03f,20), new Vector3(6,0.14f,25), road);
            Block(groundRoot.transform, "South Road", new Vector3(0,0.03f,-20), new Vector3(6,0.14f,25), road);
            Block(groundRoot.transform, "East Road", new Vector3(20,0.03f,0), new Vector3(25,0.14f,6), road);
            Block(groundRoot.transform, "West Road", new Vector3(-20,0.03f,0), new Vector3(25,0.14f,6), road);
            Block(groundRoot.transform, "Forest Track", new Vector3(0,0.03f,38), new Vector3(6,0.14f,28), road);
            Block(groundRoot.transform, "Mill Track", new Vector3(0,0.03f,-40), new Vector3(6,0.14f,24), road);
            Block(groundRoot.transform, "River", new Vector3(0,-0.08f,-51), new Vector3(112,0.12f,8), water);

            // Simple massing blockouts intentionally leave navigable streets between them.
            Building(buildingsRoot.transform, "Tavern", new Vector3(-18,2.2f,13), new Vector3(12,4.4f,9), timber);
            Building(buildingsRoot.transform, "Market Hall", new Vector3(18,1.8f,13), new Vector3(11,3.6f,8), plaster);
            Building(buildingsRoot.transform, "Blacksmith", new Vector3(19,2.1f,-14), new Vector3(11,4.2f,9), timber);
            Building(buildingsRoot.transform, "Church", new Vector3(-18,3f,-14), new Vector3(10,6f,13), church);
            Building(buildingsRoot.transform, "Residential House A", new Vector3(-34,1.8f,12), new Vector3(8,3.6f,8), plaster);
            Building(buildingsRoot.transform, "Residential House B", new Vector3(34,1.8f,-12), new Vector3(8,3.6f,8), plaster);
            Building(buildingsRoot.transform, "Watermill", new Vector3(0,2f,-42), new Vector3(12,4f,9), timber);
            Building(buildingsRoot.transform, "Mine Entrance", new Vector3(35,1.8f,38), new Vector3(9,3.6f,8), dark);
            Block(buildingsRoot.transform, "Graveyard Wall North", new Vector3(-39,1f,-7), new Vector3(0.6f,2f,18), stone);
            Block(buildingsRoot.transform, "Graveyard Wall South", new Vector3(-39,1f,-25), new Vector3(0.6f,2f,18), stone);

            Cylinder(propsRoot.transform, "Stone Well", new Vector3(0,0.65f,0), new Vector3(2.4f,0.65f,2.4f), stone);
            for (int i=0;i<8;i++)
            {
                float a=i*Mathf.PI/4f;
                Vector3 p=new Vector3(Mathf.Cos(a)*8f,0.7f,Mathf.Sin(a)*8f);
                Block(propsRoot.transform,"Square Bench "+(i+1),p,new Vector3(2.2f,0.35f,0.55f),timber);
            }

            Transform square=Destination(routesRoot.transform,"Square",new Vector3(4,0.2f,4));
            Transform tavern=Destination(routesRoot.transform,"Tavern",new Vector3(-13,0.2f,12));
            Transform market=Destination(routesRoot.transform,"Market",new Vector3(13,0.2f,12));
            Transform churchPath=Destination(routesRoot.transform,"Church Path",new Vector3(-16,0.2f,-7));
            Transform forest=Destination(routesRoot.transform,"Forest Path",new Vector3(2,0.2f,34));
            Transform smith=Destination(routesRoot.transform,"Blacksmith",new Vector3(15,0.2f,-12));
            Transform mill=Destination(routesRoot.transform,"Watermill",new Vector3(1,0.2f,-36));

            var player=GameObject.CreatePrimitive(PrimitiveType.Capsule);
            player.name="PLAYER - Temporary Controller";
            player.transform.SetParent(actorsRoot.transform);
            player.transform.position=new Vector3(0,1.1f,-7);
            Object.DestroyImmediate(player.GetComponent<CapsuleCollider>());
            player.AddComponent<CharacterController>();
            player.AddComponent<TheHunt.Player.ThirdPersonPlayerController>();
            var cameraObject=new GameObject("Main Camera");
            cameraObject.tag="MainCamera";
            var cam=cameraObject.AddComponent<Camera>();
            cam.fieldOfView=60;
            cameraObject.AddComponent<AudioListener>();
            var follow=cameraObject.AddComponent<TheHunt.Player.ThirdPersonCameraFollow>();
            follow.SetTarget(player.transform);
            player.GetComponent<TheHunt.Player.ThirdPersonPlayerController>().SetCamera(cameraObject.transform);
            cameraObject.transform.position=player.transform.position+new Vector3(0,3,-5);
            cameraObject.transform.LookAt(player.transform.position+Vector3.up*1.4f);

            var lightObject=new GameObject("Directional Light");
            var light=lightObject.AddComponent<Light>();
            light.type=LightType.Directional;
            light.intensity=1.15f;
            lightObject.transform.rotation=Quaternion.Euler(50,-30,0);
            RenderSettings.ambientMode=UnityEngine.Rendering.AmbientMode.Flat;
            RenderSettings.ambientLight=new Color(0.52f,0.53f,0.58f);
            RenderSettings.fog=true;
            RenderSettings.fogColor=new Color(0.55f,0.59f,0.62f);
            RenderSettings.fogMode=FogMode.Exponential;
            RenderSettings.fogDensity=0.004f;

            var navObject=new GameObject("Navigation - NavMesh Surface");
            navObject.transform.SetParent(root.transform);
            var surface=navObject.AddComponent<NavMeshSurface>();
            surface.collectObjects=CollectObjects.Children;
            // Navigation geometry is gathered from the world root, not from the navigation object.
            surface.collectObjects=CollectObjects.All;
            surface.useGeometry=NavMeshCollectGeometry.PhysicsColliders;

            EditorSceneManager.SaveScene(scene,ScenePath);
            EditorBuildSettings.scenes=new[]{new EditorBuildSettingsScene(ScenePath,true)};
            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();

            // Bake after all colliders are in the scene.
            surface.BuildNavMesh();
            SpawnNpc(actorsRoot.transform,"NPC Farmer",new Vector3(5,1f,5),new[]{square,market,tavern},new[]{0f,10f,16f},new[]{10f,16f,24f});
            SpawnNpc(actorsRoot.transform,"NPC Herbalist",new Vector3(-5,1f,5),new[]{square,forest,churchPath},new[]{0f,9f,16f},new[]{9f,16f,24f});
            SpawnNpc(actorsRoot.transform,"NPC Resident",new Vector3(-8,1f,-5),new[]{square,tavern,mill},new[]{0f,10f,17f},new[]{10f,17f,24f});
            SpawnNpc(actorsRoot.transform,"NPC Merchant",new Vector3(8,1f,-5),new[]{market,square,smith},new[]{0f,10f,16f},new[]{10f,16f,24f});

            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene,ScenePath);
            Selection.activeGameObject=root;
            EditorUtility.DisplayDialog("THE HUNT - Blackthorn Ready",
                "Blackthorn Village greybox scene created and saved. It includes a temporary player controller, camera, district blockouts, a NavMesh surface and four schedule-driven test NPCs. Replace placeholders with your Meshy assets after their rigs and scale are checked.",
                "Let's go");
        }

        private static void SpawnNpc(Transform parent,string name,Vector3 position,Transform[] stops,float[] starts,float[] ends)
        {
            var npc=GameObject.CreatePrimitive(PrimitiveType.Capsule);
            npc.name=name+" - Placeholder";
            npc.transform.SetParent(parent);
            npc.transform.position=position;
            Object.DestroyImmediate(npc.GetComponent<CapsuleCollider>());
            npc.AddComponent<CapsuleCollider>();
            var agent=npc.AddComponent<NavMeshAgent>();
            agent.speed=2.0f;
            agent.angularSpeed=240;
            agent.acceleration=8;
            agent.radius=0.35f;
            agent.baseOffset=-1f;
            var schedule=npc.AddComponent<TheHunt.AI.VillageNpcScheduleAgent>();
            var so=new SerializedObject(schedule);
            var clock = so.FindProperty("advanceClockLocally");
            if (clock != null) clock.boolValue = true;
            var clockRate = so.FindProperty("gameHoursPerRealSecond");
            if (clockRate != null) clockRate.floatValue = 0.01f; // one in-game day per 40 real minutes
            var scheduleCheck = so.FindProperty("scheduleCheckSeconds");
            if (scheduleCheck != null) scheduleCheck.floatValue = 3f;
            var list=so.FindProperty("schedule");
            list.ClearArray();
            for(int i=0;i<stops.Length;i++)
            {
                list.InsertArrayElementAtIndex(i);
                var entry=list.GetArrayElementAtIndex(i);
                entry.FindPropertyRelative("startHour").floatValue=starts[i];
                entry.FindPropertyRelative("endHour").floatValue=ends[i];
                entry.FindPropertyRelative("destination").objectReferenceValue=stops[i];
                entry.FindPropertyRelative("dwellSeconds").floatValue=UnityEngine.Random.Range(5f,12f);
                entry.FindPropertyRelative("weight").floatValue=1f;
            }
            so.ApplyModifiedPropertiesWithoutUndo();
        }

        private static void Building(Transform parent,string name,Vector3 pos,Vector3 size,Material mat)
        {
            // Four walls leave a broad front opening to represent a future doorway.
            float wall=0.45f, h=size.y, w=size.x, d=size.z;
            Block(parent,name+" Back Wall",pos+new Vector3(0,0,d/2-wall/2),new Vector3(w,h,wall),mat);
            Block(parent,name+" Left Wall",pos+new Vector3(-w/2+wall/2,0,0),new Vector3(wall,h,d),mat);
            Block(parent,name+" Right Wall",pos+new Vector3(w/2-wall/2,0,0),new Vector3(wall,h,d),mat);
            Block(parent,name+" Front Left",pos+new Vector3(-w*0.28f,0,-d/2+wall/2),new Vector3(w*0.44f,h,wall),mat);
            Block(parent,name+" Front Right",pos+new Vector3(w*0.28f,0,-d/2+wall/2),new Vector3(w*0.44f,h,wall),mat);
            Block(parent,name+" Roof Blockout",pos+new Vector3(0,h/2+0.5f,0),new Vector3(w+0.8f,0.7f,d+0.8f),mat);
        }

        private static GameObject Block(Transform parent,string name,Vector3 pos,Vector3 scale,Material mat)
        {
            var o=GameObject.CreatePrimitive(PrimitiveType.Cube);
            o.name=name;o.transform.SetParent(parent);o.transform.position=pos;o.transform.localScale=scale;
            o.GetComponent<Renderer>().sharedMaterial=mat;return o;
        }
        private static GameObject Cylinder(Transform parent,string name,Vector3 pos,Vector3 scale,Material mat)
        {
            var o=GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            o.name=name;o.transform.SetParent(parent);o.transform.position=pos;o.transform.localScale=scale;
            o.GetComponent<Renderer>().sharedMaterial=mat;return o;
        }
        private static Transform Destination(Transform parent,string name,Vector3 pos)
        {
            var o=new GameObject("NPC Destination - "+name);o.transform.SetParent(parent);o.transform.position=pos;return o.transform;
        }
        private static Material Mat(string name,Color color)
        {
            string path=MaterialsPath+"/"+name.Replace(" ","")+".mat";
            var m=AssetDatabase.LoadAssetAtPath<Material>(path);
            if(m==null){m=new Material(Shader.Find("Universal Render Pipeline/Lit") ?? Shader.Find("Standard"));AssetDatabase.CreateAsset(m,path);}
            m.color=color;EditorUtility.SetDirty(m);return m;
        }
        private static void PrepareFolders()
        {
            EnsureFolder("Assets/_Project");EnsureFolder("Assets/_Project/Scenes");EnsureFolder(ArtPath);EnsureFolder(MaterialsPath);
        }
        private static void EnsureFolder(string path)
        {
            if(AssetDatabase.IsValidFolder(path))return;
            string parent=Path.GetDirectoryName(path).Replace("\\","/");
            string name=Path.GetFileName(path);
            if(!AssetDatabase.IsValidFolder(parent))EnsureFolder(parent);
            AssetDatabase.CreateFolder(parent,name);
        }
    }
}
#endif
