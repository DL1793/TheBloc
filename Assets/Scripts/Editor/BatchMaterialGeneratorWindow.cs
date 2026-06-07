using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEngine;
using UnityEditor;

public class BatchMaterialGeneratorWindow : EditorWindow
{
   
   private string _rootFolderPath = "Assets/Textures/Walls";
   private const string OUTPUT_MAT_PATH = "Assets/Materials/Walls";
   
   [MenuItem("Generation/Batch Material Generator")]
   private static void ShowWindow()
   {
      BatchMaterialGeneratorWindow window = GetWindow<BatchMaterialGeneratorWindow>();
      window.titleContent = new GUIContent("Batch Material Generator");
      window.Show();
      
   }
   private void OnGUI()
   {
      
      EditorGUILayout.BeginHorizontal();
      EditorGUILayout.LabelField("Folder Path:", EditorStyles.boldLabel, GUILayout.Width(80));
      EditorGUILayout.TextField(_rootFolderPath, GUILayout.ExpandWidth(true));
      if (GUILayout.Button("...", GUILayout.Width(40)))
      {
         _rootFolderPath = EditorUtility.OpenFolderPanel(
            "Select Texture Output Folder",
            "Assets",
            ""
         );
         int assetsIndex = _rootFolderPath.IndexOf("Assets");
         _rootFolderPath = _rootFolderPath.Substring(assetsIndex);
      }
      EditorGUILayout.EndHorizontal();
      if (GUILayout.Button("Generate"))
      {
         Debug.Log($"Input Folder Path: {_rootFolderPath}");
         var textures = GetTextureData(_rootFolderPath);
         GenerateMaterials(textures);
      }

      

   }

   
   private List<Texture2D> GetTextureData(string path)
   {
      string[] folders = AssetDatabase.GetSubFolders(path);

      Debug.Log($"Folder count: {folders.Length}");
      
      List<Texture2D> textures = new List<Texture2D>();
      foreach (string folder in folders)
      {
         string[] guids = AssetDatabase.FindAssets("", new[] { folder });
         foreach (string guid in guids)
         {
            string assetPath = AssetDatabase.GUIDToAssetPath(guid);
            Debug.Log($"Adding texture at: {assetPath}");
            Texture2D texture = AssetDatabase.LoadAssetAtPath<Texture2D>(assetPath);
            textures.Add(texture);
         }
      }
      Debug.Log($"Texture count: {textures.Count}");
      return textures;
   }

   private void GenerateMaterials(List<Texture2D> textures)
   {
      Debug.Log($"Generating {textures.Count} textures...");
      foreach (Texture2D texture in textures)
      {
         string assetPath = AssetDatabase.GetAssetPath(texture);
         string folderPath = Path.GetDirectoryName(assetPath).Replace("\\", "/");
         
         string folderName = Path.GetFileName(folderPath);
         string fileName = Path.GetFileNameWithoutExtension(assetPath);
         
         

         string materialName = $"{fileName}_MAT.mat";
         
         Debug.Log($"Adding material: {materialName}");
         string parentPath = $"{OUTPUT_MAT_PATH}/{folderName}"; 
         string outputPath = $"{OUTPUT_MAT_PATH}/{folderName}/{materialName}";

         if (!AssetDatabase.IsValidFolder(parentPath))
         {
            AssetDatabase.CreateFolder(OUTPUT_MAT_PATH, folderName);
         }

         if (!string.IsNullOrEmpty(AssetDatabase.AssetPathToGUID(outputPath)))
         {
            var oldMaterial =  AssetDatabase.LoadAssetAtPath<Material>(outputPath);
            oldMaterial.SetTexture("_MainTex", texture);
            continue;
         }
         
         Material material = new Material(Shader.Find("Retro/PS1_Vertex_Affine"));
         material.SetTexture("_MainTex", texture);
         material.SetFloat("_JitterIntensity", 240);
         
         AssetDatabase.CreateAsset(material, outputPath);
      }
   }
   
   
   
   
}
