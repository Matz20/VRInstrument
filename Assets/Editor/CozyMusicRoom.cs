using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.SceneManagement;
using VRInstrument;

[InitializeOnLoad]
public static class CozyMusicRoom
{
    const string RootName = "Cozy Music Room";
    const string MaterialsPath = "Assets/Room/Materials";
    static Transform root;
    static CozyMusicRoom() { EditorApplication.delayCall += InstallIfNeeded; }

    static void InstallIfNeeded()
    {
        if (EditorApplication.isPlayingOrWillChangePlaymode) return;
        var scene = SceneManager.GetSceneByPath(InstrumentRoomSetup.ScenePath);
        if (!scene.isLoaded || scene.isDirty) return;
        foreach (var obj in scene.GetRootGameObjects())
            if (obj.name == RootName) { FinishLighting(scene, obj.transform); return; }
        Build();
    }

    [MenuItem("VR Instrument/Build cozy music room")]
    public static void Build()
    {
        if (EditorApplication.isPlayingOrWillChangePlaymode) return;
        var scene = SceneManager.GetSceneByPath(InstrumentRoomSetup.ScenePath);
        if (!scene.isLoaded || scene.isDirty)
        { Debug.LogWarning("Open and save InstrumentRoom before building the room."); return; }
        foreach (var obj in scene.GetRootGameObjects())
            if (obj.name == RootName) { Debug.Log("Cozy room already exists; edit its objects in the Hierarchy."); return; }
        var instrument = InstrumentRoomSetup.Find(scene);
        if (!instrument || !instrument.display) return;
        Directory.CreateDirectory(MaterialsPath);
        AssetDatabase.Refresh();
        var go = new GameObject(RootName);
        SceneManager.MoveGameObjectToScene(go, scene);
        root = go.transform;
        var oak = Mat("Honey oak", new Color(.48f,.27f,.12f));
        var walnut = Mat("Walnut", new Color(.19f,.095f,.045f));
        var cream = Mat("Warm plaster", new Color(.76f,.69f,.56f));
        var sage = Mat("Sage plaster", new Color(.26f,.37f,.32f));
        var dark = Mat("Charcoal", new Color(.035f,.045f,.05f));
        var cloth = Mat("Acoustic fabric", new Color(.11f,.17f,.17f));
        var brass = Mat("Brass", new Color(.64f,.43f,.16f), .55f);
        var ivory = Mat("Ivory", new Color(.9f,.86f,.72f));
        var rust = Mat("Terracotta", new Color(.49f,.20f,.12f));
        var moss = Mat("Sofa moss", new Color(.22f,.33f,.25f));
        var leaf = Mat("Plant green", new Color(.15f,.31f,.13f));
        var glow = Mat("Warm lamp glow", new Color(1f,.70f,.35f), 0, true);
        var blue = Mat("Evening window", new Color(.12f,.25f,.34f), 0, true);
        // 7 x 6.4 m room. The centre remains clear for two-handed playing.
        Box("Floor foundation", new Vector3(0,-.12f,0), new Vector3(7,.2f,6.6f), walnut);
        for (int row=0; row<22; row++)
        {
            var wood = Mat("Oak variation "+row, new Color(.40f+row%4*.025f,.23f+row%4*.018f,.105f+row%4*.012f));
            for(int col=0;col<4;col++)
                Box("Oak floorboard",new Vector3(-2.625f+col*1.75f,-.015f,-3.15f+row*.3f),new Vector3(1.742f,.03f,.293f),wood);
        }
        Box("Front sage wall",new Vector3(0,1.7f,3.35f),new Vector3(7.2f,3.4f,.18f),sage);
        Box("Back wall",new Vector3(0,1.7f,-3.35f),new Vector3(7.2f,3.4f,.18f),cream);
        Box("Left wall",new Vector3(-3.55f,1.7f,0),new Vector3(.18f,3.4f,6.7f),cream);
        Box("Right wall",new Vector3(3.55f,1.7f,0),new Vector3(.18f,3.4f,6.7f),cream);
        Box("Ceiling",new Vector3(0,3.48f,0),new Vector3(7.2f,.16f,6.8f),cream);
        foreach(float z in new[]{-3.23f,3.23f})
            Box("Oak skirting",new Vector3(0,.1f,z),new Vector3(7,.2f,.07f),oak);
        foreach(float x in new[]{-3.43f,3.43f})
            Box("Oak skirting",new Vector3(x,.1f,0),new Vector3(.07f,.2f,6.5f),oak);
        Box("Woven rug border",new Vector3(0,.012f,0),new Vector3(3.3f,.018f,3.2f),rust);
        Box("Woven rug centre",new Vector3(0,.023f,0),new Vector3(3.05f,.009f,2.95f),cloth);
        for(int i=-7;i<=7;i++)
            Box("Rug weave",new Vector3(i*.20f,.029f,0),new Vector3(.012f,.002f,2.94f),sage);

        // Permanently mounted tutorial. Calibration only recentres the octave.
        instrument.wallMountedGuide = true;
        instrument.display.position = new Vector3(0,1.82f,3.16f);
        instrument.display.rotation = Quaternion.identity;
        instrument.display.localScale = Vector3.one*.0019f;
        Box("Guide backing",new Vector3(0,1.82f,3.23f),new Vector3(2.42f,1.53f,.09f),walnut);
        foreach(float x in new[]{-1.20f,1.20f})
            Box("Guide side frame",new Vector3(x,1.82f,3.155f),new Vector3(.055f,1.52f,.075f),oak);
        foreach(float y in new[]{1.075f,2.565f})
            Box("Guide top bottom frame",new Vector3(0,y,3.155f),new Vector3(2.44f,.055f,.075f),oak);
        Box("Guide picture light",new Vector3(0,2.70f,3.03f),new Vector3(.68f,.055f,.12f),brass);
        Box("Picture light diffuser",new Vector3(0,2.67f,3.03f),new Vector3(.59f,.015f,.10f),glow);
        foreach(float x in new[]{-2.25f,2.25f})
        {
            Box("Acoustic panel backing",new Vector3(x,1.95f,3.20f),new Vector3(.95f,1.75f,.10f),walnut);
            Box("Acoustic fabric",new Vector3(x,1.95f,3.13f),new Vector3(.86f,1.66f,.05f),cloth);
            for(int i=-3;i<=3;i++)
                Box("Acoustic oak slat",new Vector3(x+i*.12f,1.95f,3.08f),new Vector3(.035f,1.67f,.035f),oak);
        }

        // Upright piano against the left wall, with a proper black/white keyboard.
        var piano = new GameObject("Upright piano").transform; piano.SetParent(root,false);
        piano.localPosition = new Vector3(-3.06f,0,.8f); piano.localRotation=Quaternion.Euler(0,-90,0);
        var parent = root; root=piano;
        Box("Piano cabinet",new Vector3(0,.76f,0),new Vector3(1.65f,1.5f,.42f),walnut);
        Box("Piano lid",new Vector3(0,1.53f,0),new Vector3(1.75f,.07f,.49f),oak);
        Box("Keyboard shelf",new Vector3(0,.82f,-.33f),new Vector3(1.65f,.13f,.42f),dark);
        for(int key=0;key<28;key++)
        {
            float x=-.74f+key*.055f;
            Box("Ivory key",new Vector3(x,.902f,-.37f),new Vector3(.052f,.025f,.30f),ivory);
            if(key%7!=2 && key%7!=6 && key<27)
                Box("Black key",new Vector3(x+.0275f,.928f,-.30f),new Vector3(.031f,.035f,.16f),dark);
        }
        Box("Music stand",new Vector3(0,1.18f,-.245f),new Vector3(.7f,.36f,.035f),oak);
        Box("Sheet music",new Vector3(0,1.20f,-.27f),new Vector3(.47f,.29f,.008f),ivory);
        for(int line=0;line<10;line++)
            Box("Music staff",new Vector3(0,1.09f+line*.022f,-.276f),new Vector3(.39f,.002f,.002f),dark);
        Box("Piano bench",new Vector3(0,.48f,-.92f),new Vector3(.85f,.13f,.38f),cloth);
        foreach(float x in new[]{-.33f,.33f})
            Box("Bench leg",new Vector3(x,.23f,-.92f),new Vector3(.065f,.46f,.28f),walnut);
        root=parent;

        // Low sofa and cushions behind the playing area.
        Box("Sofa base",new Vector3(-.6f,.29f,-2.72f),new Vector3(2.4f,.42f,.83f),walnut);
        Box("Sofa back",new Vector3(-.6f,.83f,-3.06f),new Vector3(2.48f,.88f,.24f),moss);
        for(int i=0;i<3;i++)
            Box("Sofa cushion",new Vector3(-1.36f+i*.76f,.56f,-2.64f),new Vector3(.73f,.23f,.69f),moss);
        foreach(float x in new[]{-1.86f,.66f})
            Box("Sofa arm",new Vector3(x,.65f,-2.7f),new Vector3(.22f,.66f,.91f),moss);
        Box("Rust throw pillow",new Vector3(-1.4f,.92f,-2.83f),new Vector3(.43f,.42f,.18f),rust).transform.localRotation=Quaternion.Euler(12,0,-12);
        Box("Cream throw pillow",new Vector3(.12f,.92f,-2.83f),new Vector3(.43f,.42f,.18f),ivory).transform.localRotation=Quaternion.Euler(12,0,10);

        // Right-side vinyl shelf, amplifier and a decorative acoustic guitar.
        Box("Record cabinet",new Vector3(3.04f,.46f,.7f),new Vector3(.65f,.90f,1.6f),walnut);
        Box("Cabinet top",new Vector3(3.04f,.94f,.7f),new Vector3(.72f,.06f,1.68f),oak);
        for(int i=0;i<16;i++)
            Box("Record sleeve",new Vector3(2.69f,.55f,.08f+i*.065f),new Vector3(.035f,.45f,.045f),i%3==0?rust:i%3==1?ivory:sage);
        Box("Turntable",new Vector3(3,.995f,.45f),new Vector3(.52f,.07f,.55f),dark);
        Shape("Vinyl record",PrimitiveType.Cylinder,new Vector3(3,1.035f,.45f),new Vector3(.37f,.008f,.37f),dark);
        Shape("Record label",PrimitiveType.Cylinder,new Vector3(3,1.045f,.45f),new Vector3(.12f,.002f,.12f),rust);
        Box("Amp",new Vector3(2.95f,.38f,2.14f),new Vector3(.65f,.72f,.52f),dark);
        Box("Amp grille",new Vector3(2.95f,.36f,1.87f),new Vector3(.57f,.55f,.02f),cloth);
        for(int i=0;i<4;i++) Shape("Amp knob",PrimitiveType.Sphere,new Vector3(2.76f+i*.12f,.67f,1.86f),Vector3.one*.035f,brass);
        var guitar=new GameObject("Acoustic guitar").transform; guitar.SetParent(root,false);
        guitar.localPosition=new Vector3(2.1f,0,2.65f); guitar.localRotation=Quaternion.Euler(0,-15,-10);
        parent=root; root=guitar;
        Shape("Guitar lower bout",PrimitiveType.Sphere,new Vector3(0,.48f,0),new Vector3(.48f,.53f,.16f),oak);
        Shape("Guitar upper bout",PrimitiveType.Sphere,new Vector3(0,.75f,0),new Vector3(.37f,.35f,.15f),oak);
        Shape("Sound hole",PrimitiveType.Sphere,new Vector3(0,.71f,-.078f),new Vector3(.16f,.16f,.016f),dark);
        Box("Guitar neck",new Vector3(0,1.09f,0),new Vector3(.074f,.60f,.055f),walnut);
        Box("Headstock",new Vector3(0,1.45f,0),new Vector3(.11f,.18f,.06f),oak);
        Box("Bridge",new Vector3(0,.46f,-.084f),new Vector3(.17f,.04f,.022f),walnut);
        for(int i=0;i<6;i++) Box("Guitar string",new Vector3(-.022f+i*.009f,.93f,-.092f),new Vector3(.0015f,.94f,.0015f),ivory);
        root=parent;
        Plant(new Vector3(-2.92f,0,2.63f),rust,leaf,walnut);
        Plant(new Vector3(2.85f,0,-2.65f),rust,leaf,walnut);

        // Evening window with a wooden frame on the right wall.
        Box("Window recess",new Vector3(3.43f,2.05f,-.90f),new Vector3(.08f,1.5f,1.75f),walnut);
        Box("Evening glass",new Vector3(3.37f,2.05f,-.90f),new Vector3(.015f,1.36f,1.61f),blue);
        Box("Window mullion",new Vector3(3.34f,2.05f,-.90f),new Vector3(.06f,1.4f,.055f),oak);
        Box("Window crossbar",new Vector3(3.34f,2.05f,-.90f),new Vector3(.06f,.055f,1.65f),oak);
        Box("Window sill",new Vector3(3.28f,1.30f,-.90f),new Vector3(.32f,.08f,1.85f),oak);
        // Warm floor lamp and ceiling pendant.
        Shape("Lamp base",PrimitiveType.Cylinder,new Vector3(-2.62f,.04f,-2.57f),new Vector3(.43f,.04f,.43f),dark);
        Shape("Lamp stem",PrimitiveType.Cylinder,new Vector3(-2.62f,.87f,-2.57f),new Vector3(.035f,.84f,.035f),brass);
        Shape("Linen shade",PrimitiveType.Cylinder,new Vector3(-2.62f,1.75f,-2.57f),new Vector3(.55f,.22f,.55f),ivory);
        Shape("Shade glow",PrimitiveType.Cylinder,new Vector3(-2.62f,1.525f,-2.57f),new Vector3(.47f,.006f,.47f),glow);
        LightAt("Warm floor lamp",new Vector3(-2.5f,1.55f,-2.35f),new Color(1,.70f,.40f),1.6f,4.5f);
        Shape("Pendant cable",PrimitiveType.Cylinder,new Vector3(0,3.15f,0),new Vector3(.014f,.28f,.014f),dark);
        Shape("Pendant shade",PrimitiveType.Cylinder,new Vector3(0,2.91f,0),new Vector3(.72f,.14f,.72f),rust);
        Shape("Pendant diffuser",PrimitiveType.Cylinder,new Vector3(0,2.76f,0),new Vector3(.64f,.006f,.64f),glow);
        LightAt("Warm ceiling light",new Vector3(0,2.65f,.4f),new Color(1,.83f,.62f),2.3f,7);
        RenderSettings.ambientMode=AmbientMode.Trilight;
        RenderSettings.ambientSkyColor=new Color(.40f,.38f,.32f);
        RenderSettings.ambientEquatorColor=new Color(.28f,.26f,.21f);
        RenderSettings.ambientGroundColor=new Color(.18f,.15f,.12f);
        RenderSettings.fog=false;
        foreach(var obj in scene.GetRootGameObjects())
        {
            if(obj.name=="Plane") obj.SetActive(false);
            if(obj.name=="Directional Light")
            {
                var light=obj.GetComponent<Light>();
                if(light) { light.intensity=.45f; light.color=new Color(1,.88f,.72f); light.shadows=LightShadows.None; }
            }
        }
        EditorSceneManager.MarkSceneDirty(scene);
        EditorSceneManager.SaveScene(scene);
        AssetDatabase.SaveAssets();
        FinishLighting(scene, root);
        Debug.Log("VR Instrument: cozy music room saved; controller guide is fixed to the front wall.");
    }
    static Material Mat(string name,Color color,float metallic=0,bool emissive=false)
    {
        string path=MaterialsPath+"/"+name+".mat";
        var mat=AssetDatabase.LoadAssetAtPath<Material>(path);
        if(mat) return mat;
        mat=new Material(Shader.Find("Universal Render Pipeline/Lit"));
        mat.name=name; mat.SetColor("_BaseColor",color); mat.SetFloat("_Smoothness",.22f); mat.SetFloat("_Metallic",metallic);
        if(emissive) {mat.EnableKeyword("_EMISSION");mat.SetColor("_EmissionColor",color*.65f);}
        AssetDatabase.CreateAsset(mat,path); return mat;
    }
    static void FinishLighting(Scene scene, Transform room)
    {
        if (room.Find("Lighting finished")) return;
        root=room;
        // The VR performance pipeline may omit additional lights; retain a readable ambient base.
        RenderSettings.ambientMode=AmbientMode.Flat;
        RenderSettings.ambientLight=new Color(.65f,.60f,.51f);
        var ambient=new SphericalHarmonicsL2();
        ambient.AddAmbientLight(RenderSettings.ambientLight);
        RenderSettings.ambientProbe=ambient;
        var dark=AssetDatabase.LoadAssetAtPath<Material>(MaterialsPath+"/Charcoal.mat");
        var oak=AssetDatabase.LoadAssetAtPath<Material>(MaterialsPath+"/Honey oak.mat");
        var ivory=AssetDatabase.LoadAssetAtPath<Material>(MaterialsPath+"/Ivory.mat");
        Box("Guitar stand base",new Vector3(2.16f,.045f,2.65f),new Vector3(.43f,.09f,.38f),dark);
        Box("Guitar stand support",new Vector3(2.16f,.19f,2.67f),new Vector3(.04f,.3f,.04f),dark);
        // Framed musical artwork over the sofa.
        Box("Music print frame",new Vector3(-.6f,2.13f,-3.22f),new Vector3(1.65f,.90f,.07f),oak);
        Box("Music print paper",new Vector3(-.6f,2.13f,-3.17f),new Vector3(1.51f,.76f,.015f),ivory);
        for(int i=0;i<5;i++) Box("Artwork staff",new Vector3(-.6f,2.0f+i*.065f,-3.155f),new Vector3(1.27f,.008f,.008f),dark);
        for(int i=0;i<4;i++)
        {
            float x=-1.05f+i*.3f,y=2.03f+(i%3)*.065f;
            Shape("Artwork note",PrimitiveType.Sphere,new Vector3(x,y,-3.14f),new Vector3(.13f,.085f,.015f),dark);
            Box("Artwork stem",new Vector3(x+.055f,y+.13f,-3.14f),new Vector3(.015f,.27f,.012f),dark);
        }
        new GameObject("Lighting finished").transform.SetParent(room,false);
        EditorSceneManager.MarkSceneDirty(scene);EditorSceneManager.SaveScene(scene);
        Preview();
    }
    static GameObject Box(string name,Vector3 position,Vector3 size,Material mat)
        => Shape(name,PrimitiveType.Cube,position,size,mat);
    static GameObject Shape(string name,PrimitiveType type,Vector3 position,Vector3 size,Material mat)
    {
        var obj=GameObject.CreatePrimitive(type);obj.name=name;obj.transform.SetParent(root,false);
        obj.transform.localPosition=position;obj.transform.localScale=size;
        obj.GetComponent<Renderer>().sharedMaterial=mat;
        // Room decoration is not an interactable or a physical obstacle.
        Object.DestroyImmediate(obj.GetComponent<Collider>());
        return obj;
    }
    static void LightAt(string name,Vector3 position,Color color,float intensity,float range)
    {
        var obj=new GameObject(name,typeof(Light));obj.transform.SetParent(root,false);obj.transform.localPosition=position;
        var l=obj.GetComponent<Light>();l.type=LightType.Point;l.color=color;l.intensity=intensity;l.range=range;l.shadows=LightShadows.None;
    }
    static void Plant(Vector3 pos,Material pot,Material green,Material stem)
    {
        Shape("Terracotta plant pot",PrimitiveType.Cylinder,pos+Vector3.up*.21f,new Vector3(.40f,.21f,.40f),pot);
        Shape("Plant stem",PrimitiveType.Cylinder,pos+Vector3.up*.72f,new Vector3(.03f,.5f,.03f),stem);
        for(int i=0;i<7;i++)
        {
            float a=i*2.4f;
            var obj=Shape("Plant leaf",PrimitiveType.Sphere,pos+new Vector3(Mathf.Cos(a)*.16f,.65f+i*.085f,Mathf.Sin(a)*.16f),new Vector3(.28f,.10f,.49f),green);
            obj.transform.localRotation=Quaternion.Euler(20,i*137,25);
        }
    }
    [MenuItem("VR Instrument/Render music room preview")]
    public static void Preview()
    {
        var scene=SceneManager.GetSceneByPath(InstrumentRoomSetup.ScenePath);
        if(!scene.isLoaded || EditorApplication.isPlayingOrWillChangePlaymode) return;
        var obj=new GameObject("Temporary room preview",typeof(Camera));
        SceneManager.MoveGameObjectToScene(obj,scene);
        var cam=obj.GetComponent<Camera>();cam.fieldOfView=85;cam.nearClipPlane=.05f;
        var rt=new RenderTexture(1600,1000,24);
        var tex=new Texture2D(1600,1000,TextureFormat.RGB24,false);
        var previous=RenderTexture.active;
        try
        {
            cam.targetTexture=rt;Canvas.ForceUpdateCanvases();
            Directory.CreateDirectory("Library/VRInstrumentChecks");
            for(int i=0;i<2;i++)
            {
                obj.transform.position=new Vector3(0,1.65f,i==0?-.8f:.8f);
                obj.transform.rotation=Quaternion.Euler(8,i==0?0:180,0);
                cam.Render();RenderTexture.active=rt;
                tex.ReadPixels(new Rect(0,0,1600,1000),0,0);tex.Apply();
                File.WriteAllBytes("Library/VRInstrumentChecks/Room-"+(i==0?"front":"back")+".png",tex.EncodeToPNG());
            }
        }
        finally { RenderTexture.active=previous;cam.targetTexture=null;Object.DestroyImmediate(rt);Object.DestroyImmediate(tex);Object.DestroyImmediate(obj); }
    }
}

