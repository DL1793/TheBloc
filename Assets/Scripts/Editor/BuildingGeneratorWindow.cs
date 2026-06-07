using System.Collections.Generic;
using System.Linq;
using System.Reflection.Emit;
using UnityEditor;
using UnityEngine;

public class BuildingGeneratorWindow : EditorWindow
{
    
    
    
    private class HorizontalRuleEntry
    {
        public string name;
        public string rule;
    }

    private class VerticalRuleEntry
    {
        public string name;
        public List<int> ruleSetIndices = new List<int>();
    }

    private class RuleSetContainer
    {
        public string name;
        public int frontRuleIndex;
        public int leftRuleIndex;
        public int? rightRuleIndex;
        public int? backRuleIndex;
    }
    
    
    // Generator Inputs
    private int _buildingWidth = 1;
    private int _buildingHeight = 1;
    private int _buildingDepth = 1;
    
    
    // Building Grammar Inputs
    private List<NamedObjectEntry<WallData>> _wallDataEntries = new();
    private List<HorizontalRuleEntry> _horizontalRules = new();
    private List<VerticalRuleEntry> _verticalRules = new();
    private List<RuleSetContainer> _ruleSets = new();

    private int _chosenPreset;
    
    private Vector2 _scrollPosition = Vector2.zero;
    
    
    
    [MenuItem("Generation/Building Generator")]
    public static void ShowWindow()
    {
        var window = GetWindow<BuildingGeneratorWindow>();
        window.titleContent = new GUIContent("Building Generator");
        window.Show();
    }
    
    public void  OnGUI()
    {
        
        DrawDimensionControls();
        
        EditorGUILayout.Separator();
        
        _scrollPosition = EditorGUILayout.BeginScrollView(_scrollPosition);
        
        DrawObjectList("Wall Types", _wallDataEntries);
        
        EditorGUILayout.Separator();

        if (_wallDataEntries.Count != 0)
        {
            DrawRuleList("Wall Presets", _horizontalRules);
        }
        
        EditorGUILayout.Separator();

        if (_horizontalRules.Count != 0)
        {
            DrawFloorPresets();
        }
        
        EditorGUILayout.Separator();

        if (_ruleSets.Count != 0)
        {
            DrawBuildingPresets();
        }
        
        EditorGUILayout.EndScrollView();

        
        if (_verticalRules.Count == 0)
        {
            return;
        }
        string[] verticalRules = _verticalRules
            .Select(rule => rule.name)
            .ToArray();
        
        EditorGUILayout.BeginHorizontal();
        EditorGUILayout.LabelField("Building Preset: ",  EditorStyles.boldLabel, GUILayout.Width(110));
        _chosenPreset = EditorGUILayout.Popup(
            _chosenPreset,
            verticalRules
        );
        EditorGUILayout.EndHorizontal();
        if (GUILayout.Button("Generate Building", GUILayout.Height(50)))
        {
            GenerateBuilding();
        }
    }

    private void GenerateBuilding()
    {
        var chosen = _verticalRules[_chosenPreset];
        HashSet<string> usedSymbols = new HashSet<string>();
        HashSet<HorizontalRuleEntry> usedRules = new HashSet<HorizontalRuleEntry>();
        VerticalRule output = new VerticalRule();
        
        RuleSet[] outputSet = new RuleSet[chosen.ruleSetIndices.Count];
        for (int i = 0; i < chosen.ruleSetIndices.Count; i++)
        {
            int ruleSetIndex = chosen.ruleSetIndices[i];
            var floorPreset = _ruleSets[ruleSetIndex];

            outputSet[i].frontRule.horizontalRule = _horizontalRules[floorPreset.frontRuleIndex].rule;
            outputSet[i].leftRule.horizontalRule = _horizontalRules[floorPreset.leftRuleIndex].rule;
            usedRules.Add(_horizontalRules[floorPreset.frontRuleIndex]);
            usedRules.Add(_horizontalRules[floorPreset.leftRuleIndex]);
        }

        foreach (var rule in usedRules)
        {
            for (int i = 0; i < rule.rule.Length; i++)
            {
                char symbol = rule.rule[i];
                
                if (symbol == '-')
                    continue;
                
                usedSymbols.Add(symbol.ToString());
            }
        }
        
        List<NamedObjectEntry<WallData>> usedWallData = new List<NamedObjectEntry<WallData>>();

        foreach (var entry in _wallDataEntries)
        {
            if (string.IsNullOrEmpty(entry.name))
                continue;

            if (usedSymbols.Contains(entry.name))
            {
                usedWallData.Add(entry);
            }
        }
        
        output.verticalRule = outputSet;

        BuildingGrammar outputGrammar = ScriptableObject.CreateInstance<BuildingGrammar>();
        outputGrammar.usedWallData =  usedWallData;
        outputGrammar.verticalRule = output;
        
        Vector3 dimensions = new Vector3(_buildingWidth, _buildingHeight, _buildingDepth);
        BuildingGenerator.Generate(dimensions, outputGrammar);
        AssetDatabase.CreateAsset(outputGrammar, "Assets/Data/testGrammar.asset");
    }


    private void DrawObjectList<T>(string label, List<NamedObjectEntry<T>> entries) where T : UnityEngine.Object
    {
        EditorGUILayout.LabelField(label, EditorStyles.boldLabel);

        for (int i = 0; i < entries.Count; i++)
        {
            
            EditorGUILayout.BeginHorizontal();
            
            entries[i].name = EditorGUILayout.TextField(entries[i].name, GUILayout.Width(60));
            
             entries[i].value = EditorGUILayout.ObjectField(
                entries[i].value,
                typeof(T),
                false,
                GUILayout.ExpandWidth(false)) as T;

            if (GUILayout.Button("-", GUILayout.Width(20)))
            {
                entries.RemoveAt(i);
                i--;
            }
            
            EditorGUILayout.EndHorizontal();
        }

        if (GUILayout.Button("Add",  GUILayout.Width(50)))
        {
            entries.Add(new  NamedObjectEntry<T>
            {
                name = ((char)('A' + entries.Count)).ToString(),
                value = null
            });
        }
    }

    private void DrawDimensionControls()
    {
        EditorGUILayout.Separator();
        GUILayout.Label("Building Parameters", EditorStyles.boldLabel);
        EditorGUILayout.Separator();
        EditorGUILayout.BeginHorizontal();
        GUILayout.Label("Width:", EditorStyles.boldLabel, GUILayout.Width(50));
        _buildingWidth = EditorGUILayout.IntSlider(_buildingWidth, 1, 30);
        EditorGUILayout.EndHorizontal();
        EditorGUILayout.BeginHorizontal();
        GUILayout.Label("Height:", EditorStyles.boldLabel, GUILayout.Width(50));
        _buildingHeight = EditorGUILayout.IntSlider(_buildingHeight, 1, 30);
        EditorGUILayout.EndHorizontal();
        EditorGUILayout.BeginHorizontal();
        GUILayout.Label("Depth:", EditorStyles.boldLabel, GUILayout.Width(50));
        _buildingDepth = EditorGUILayout.IntSlider(_buildingDepth, 1, 30);
        EditorGUILayout.EndHorizontal();
    }

    private void DrawRuleList(string label, List<HorizontalRuleEntry> entries)
    {
        EditorGUILayout.LabelField(label, EditorStyles.boldLabel);
        EditorGUILayout.Separator();
        
        for (int i = 0; i < _horizontalRules.Count; i++)
        {
            EditorGUILayout.BeginHorizontal();
            EditorGUILayout.LabelField((i+1).ToString(), GUILayout.Width(20));
            entries[i].name =  EditorGUILayout.TextField(entries[i].name, GUILayout.Width(120));
            entries[i].rule = EditorGUILayout.TextField(entries[i].rule);
            if (GUILayout.Button("-", GUILayout.Width(20)))
            {
                _horizontalRules.RemoveAt(i);
                i--;
            }
            EditorGUILayout.EndHorizontal();
        }
        if (GUILayout.Button("Add",  GUILayout.Width(50)))
        {
            entries.Add(new HorizontalRuleEntry
            {
                name = "",
                rule = ""
            });
        }
    }

    private void DrawFloorPresets()
    {
        EditorGUILayout.LabelField("Floor Presets", EditorStyles.boldLabel);

        for (int i = 0; i < _ruleSets.Count; i++)
        {
            if (_horizontalRules.Count == 0)
                return;
            
            string[] horizontalRuleNames = _horizontalRules
                .Select(rule => rule.name)
                .ToArray();
            
            
            EditorGUILayout.BeginHorizontal();
            EditorGUILayout.LabelField("Name: ", EditorStyles.boldLabel,  GUILayout.Width(50));
            _ruleSets[i].name = EditorGUILayout.TextField(_ruleSets[i].name);
            EditorGUILayout.EndHorizontal();
            EditorGUILayout.BeginHorizontal();
            EditorGUILayout.LabelField("Front:", GUILayout.Width(50));
            _ruleSets[i].frontRuleIndex = EditorGUILayout.Popup(
                _ruleSets[i].frontRuleIndex,
                horizontalRuleNames
            );
            EditorGUILayout.EndHorizontal();
            
            EditorGUILayout.BeginHorizontal();
            EditorGUILayout.LabelField("Left:", GUILayout.Width(50));
            _ruleSets[i].leftRuleIndex = EditorGUILayout.Popup(
                _ruleSets[i].leftRuleIndex,
                horizontalRuleNames
            );
            EditorGUILayout.EndHorizontal();
            
            if (GUILayout.Button("-", GUILayout.Width(20)))
            {
                _ruleSets.RemoveAt(i);
                i--;
            }
            
        }
        if (GUILayout.Button("Add Preset", GUILayout.Width(100)))
        {
            _ruleSets.Add(new RuleSetContainer
            {
                name = "Set " + _verticalRules.Count,
                frontRuleIndex = 0,
                leftRuleIndex = 0,
            });
        }
    }

    private void DrawBuildingPresets()
    {
        EditorGUILayout.LabelField("Building Presets", EditorStyles.boldLabel);
        
        EditorGUILayout.Separator();

        for (int i = 0; i < _verticalRules.Count; i++)
        {
            if (_horizontalRules.Count == 0)
                return;
            
            string[] horizontalRuleNames = _ruleSets
                .Select(rule => rule.name)
                .ToArray();
            
            EditorGUILayout.LabelField("Preset " + (i + 1).ToString(), EditorStyles.boldLabel);
            
            for (int j = 0; j < _verticalRules[i].ruleSetIndices.Count; j++)
            {
                EditorGUILayout.BeginHorizontal();
                
                EditorGUILayout.LabelField("Floor " + (j + 1), GUILayout.Width(50));
                
                _verticalRules[i].ruleSetIndices[j] = EditorGUILayout.Popup(
                    _verticalRules[i].ruleSetIndices[j],
                    horizontalRuleNames
                );

                if (GUILayout.Button("-", GUILayout.Width(20)))
                {
                    _verticalRules[i].ruleSetIndices.RemoveAt(j);
                    j--;
                }
                
                EditorGUILayout.EndHorizontal();
            }
            
            if (GUILayout.Button("Add Floor",  GUILayout.Width(100)))
            {
                _verticalRules[i].ruleSetIndices.Add(0);
            }
            
        }

        if (GUILayout.Button("Add Preset", GUILayout.Width(100)))
        {
            _verticalRules.Add(new VerticalRuleEntry
            {
                name = "Building Preset " + _verticalRules.Count + 1,
                ruleSetIndices = new List<int>()
            });
        }
    }
}

