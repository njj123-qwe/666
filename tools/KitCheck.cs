using UnityEditor;
using UnityEngine;
using System;
using System.Linq;
using System.IO;
using System.Globalization;
using System.Collections.Generic;

// Runs in a disposable, built-in-renderer project with a clean Assets/OffDuty directory.
public static class KitCheck {
    const string Root = "Assets/OffDuty/";
    static void Hit(GameObject obj, float x,float y,float z,float w,float h,float d){
        var b=obj.AddComponent<BoxCollider>(); b.center=new Vector3(x,y,z); b.size=new Vector3(w,h,d);
    }
    static void BoundsFor(GameObject parent,string key) {
        switch(key){
            case "PR_Cart":
                Hit(parent,0,.151f,0,.89f,.302f,1.35f);
                Hit(parent,0,.685f,-.607f,.76f,.77f,.10f);
                break;
            case "PR_Laptop": Hit(parent,0,.02f,0,.398f,.04f,.272f);break;
            case "PR_Chair":
                Hit(parent,0,.25f,0,.57f,.5f,.56f); Hit(parent,0,.774f,-.235f,.51f,.545f,.13f);
                break;
            case "PR_Speaker": Hit(parent,0,.21f,.035f,.61f,.42f,.23f);break;
            case "EN_Desk":
                Hit(parent,0,.38f,0,1.60f,.76f,.74f); Hit(parent,0,1.045f,-.24f,1.6f,.57f,.31f);
                break;
            case "EN_Lift":
                Hit(parent,0,1.30f,-2.788f,2.18f,2.60f,.082f);
                Hit(parent,0,2.695f,-1.30f,2.5f,.23f,2.97f);
                Hit(parent,0,-.03f,-1.33f,2.16f,.10f,2.82f);
                foreach(int dir in new int[]{-1,1}) Hit(parent,1.15f*dir,1.3f,-1.33f,.2f,2.6f,3.0f);
                break;
            default: throw new Exception(key);
        }
    }
    static Material MakeColor(Material src,string file){
        if(!src) throw new Exception("Missing material: "+file);
        var name=src.name;var dest=Root+"Palette/"+name+".mat";
        var existing=AssetDatabase.LoadAssetAtPath<Material>(dest); if(existing) return existing;
        var lines=File.ReadAllLines(Path.ChangeExtension(file,".mtl"));
        int i=Array.IndexOf(lines,"newmtl "+name);
        if(i<0) throw new Exception("Unexpected OBJ material "+name+" "+file);
        var kd=lines[i+1].Split(' ').Skip(1).Select(a=>float.Parse(a,CultureInfo.InvariantCulture)).ToArray();
        var mat=new Material(Shader.Find("Standard"));
        mat.color=new Color(kd[0],kd[1],kd[2]);mat.SetFloat("_Glossiness",.22f);
        AssetDatabase.CreateAsset(mat,dest);
        return mat;
    }
    public static void Run(){
        string[] models=Directory.GetFiles(Root+"Models","*.obj");
        string[] sounds=Directory.GetFiles(Root+"Sfx","*.wav");
        if(models.Length!=6||sounds.Length!=5)throw new Exception("Wrong source count");
        foreach(var f in new[]{"Palette","Prefabs"})if(!AssetDatabase.IsValidFolder(Root+f))AssetDatabase.CreateFolder("Assets/OffDuty",f);
        var report=new List<string>();
        foreach(var filepath in models){
            var file=filepath.Replace('\\','/');
            var key=Path.GetFileNameWithoutExtension(file);
            var model=AssetDatabase.LoadAssetAtPath<GameObject>(file);
            if(!model)throw new Exception(file);
            var root=new GameObject(key);
            var obj=(GameObject)PrefabUtility.InstantiatePrefab(model,root.transform);
            var render=obj.GetComponentsInChildren<MeshRenderer>();
            var bounds=render[0].bounds;
            foreach(var r in render)bounds.Encapsulate(r.bounds);
            int triangles=obj.GetComponentsInChildren<MeshFilter>().Sum(f=>f.sharedMesh.triangles.Length/3);
            Debug.Log("KIT "+key+" "+triangles+" "+bounds+" "+render[0].sharedMaterial.name);
            if(triangles!=File.ReadLines(file).Count(a=>a.StartsWith("f ")))throw new Exception("triangle mismatch");
            var expected=File.ReadLines(file).Where(a=>a.StartsWith("v ")).Select(a=>a.Split(' ').Skip(1).Select(b=>float.Parse(b,CultureInfo.InvariantCulture)).ToArray()).ToArray();
            for(int i=0;i<3;i++)if(Mathf.Abs(bounds.size[i]-(expected.Max(p=>p[i])-expected.Min(p=>p[i])))>.005)throw new Exception("Scale mismatch");
            foreach(var r in render)r.sharedMaterials=r.sharedMaterials.Select(a=>MakeColor(a,file)).ToArray();
            BoundsFor(root,key);
            PrefabUtility.SaveAsPrefabAsset(root,Root+"Prefabs/"+key+".prefab",out bool success);
            if(!success)throw new Exception("Prefab save "+key);
            report.Add(key+"  |  "+triangles+" tris  |  "+bounds.size.ToString("F3")+" m  |  "+root.GetComponents<BoxCollider>().Length+" BoxCollider");
            UnityEngine.Object.DestroyImmediate(root);
        }
        foreach(var path in sounds) {
            var file=path.Replace('\\','/');var s=AssetDatabase.LoadAssetAtPath<AudioClip>(file);
            if(!s||s.length<.1||s.channels!=1||s.frequency!=48000)throw new Exception(file);
            report.Add(s.name+"  |  "+s.length+" s  |  "+s.frequency+" Hz  |  mono");
        }
        AssetDatabase.SaveAssets();
        foreach(var path in Directory.GetFiles(Root+"Prefabs","*.prefab")){
            var go=AssetDatabase.LoadAssetAtPath<GameObject>(path.Replace('\\','/'));
            if(!go || !go.GetComponent<BoxCollider>() || go.GetComponentsInChildren<Renderer>().Any(r=>r.sharedMaterials.Any(m=>!m)))throw new Exception(path);
        }
        var target=Path.GetFullPath("../../kit/");
        AssetDatabase.ExportPackage("Assets/OffDuty",Path.Combine(target,"OffDuty-Props.unitypackage"),ExportPackageOptions.Recurse);
        File.WriteAllLines(Path.Combine(target,"Unity-Import.txt"),new[]{"Unity "+Application.unityVersion+" | Built-in | Import and prefab check"}.Concat(report));
        Debug.Log("KIT CHECK PASSED");
    }
}
