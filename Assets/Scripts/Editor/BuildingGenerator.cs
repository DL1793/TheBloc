using System.Collections.Generic;
using System.Linq;
using UnityEngine;

public static class BuildingGenerator
{
    public static void Generate(Vector3 dimensions, BuildingGrammar grammar)
    {
        int width = (int)dimensions.x;
        int height = (int)dimensions.y;
        int depth = (int)dimensions.z;

        var wallData = grammar.usedWallData;
        
        
        
        Dictionary<string, WallData> wallMap = new Dictionary<string, WallData>();

        foreach (var datum in wallData)
        {
            if (string.IsNullOrEmpty(datum.name))
                continue;

            if (datum.value == null)
            {
                Debug.LogWarning($"Wall symbol '{datum.name}' has no WallData assigned.");
                continue;
            }
            
            wallMap[datum.name] = datum.value;
        }
        
        var floorPresets = grammar.verticalRule.verticalRule;
        
        (string front,string side)[] resolvedFloors = new (string front, string side)[floorPresets.Length];

        for (int i = 0; i < floorPresets.Length; i++)
        {
            var frontRule = floorPresets[i].frontRule.horizontalRule;
            var leftRule  = floorPresets[i].leftRule.horizontalRule;
            
            resolvedFloors[i].front = ResolveWall(frontRule, width);
            resolvedFloors[i].side = ResolveWall(leftRule, depth);
            
            Debug.Log($"Syntax: {resolvedFloors[i].front}, Size: {width}");
            Debug.Log($"Sytax: {resolvedFloors[i].side}, Size : {depth}");
        }
    }

    private static string RResolveSegment(string rule, int length, bool isRight)
    {
        if (rule.Length == 0)
        {
            return "";
        }
        
        var currentRule = rule;
        var currentLength = length;

        int leftCount;
        int centerIndex = currentRule.Length / 2;
            
        if (!isRight)
        {
            leftCount = Mathf.CeilToInt((float)currentLength / 2);
        }
        else
        {
            leftCount = Mathf.FloorToInt((float)currentLength / 2);
        }
        
        if (length >= currentRule.Length * 2)
        {
            var left = "";
            var right = "";

            left = RResolveSegment(
                currentRule,
                leftCount, 
                false
                );
            
                
            
            right = RResolveSegment(
                    currentRule,
                    currentLength -  leftCount,
                    true
                    ); 
            
            return left + right;

        }
        else
        {
            string left = "";
            string right = "";
            var entrance = currentRule[centerIndex].ToString();
            currentLength--;
            
            if (!isRight)
            {
                leftCount = Mathf.CeilToInt((float)(currentLength) / 2);
            }
            else
            {
                leftCount = Mathf.FloorToInt((float)(currentLength) / 2);
            }
            
            var leftSide = currentRule.Substring(0, centerIndex);
            var rightSide = currentRule.Substring(centerIndex + 1);

            for (int i = 0; i < leftCount; i++)
            {
                left += leftSide[(leftSide.Length - 1) - (i % leftSide.Length)];
            }

            for (int i = 0; i < currentLength - leftCount; i++)
            {
                right += rightSide[i % rightSide.Length];
            }
            
            var newLeft = new string(left.Reverse().ToArray());
            
            return newLeft + entrance + right;
            
            
        }

        
    }
    
    private static string ResolveWall(string rule, int length)
    {
        var currentString = rule;

        if (rule.Length == 0)
        {
            return "";
        }
        
        var entrance = rule[rule.Length / 2].ToString();
        
        // Remove left wall
        var leftWall = rule[0].ToString();
        currentString = currentString.Substring(1);
        
        // Remove right wall
        var rightWall = rule[^1].ToString();
        currentString = currentString.Substring(0, currentString.Length - 1);

        if (length == 1)
        {
            return entrance;
        } 
        if (length == 2)
        {
            return leftWall + entrance;
        }
        if (length == 3)
        {
            return leftWall + entrance + rightWall;
        }
        
        //Remove walls from total
        var currentLength = length - 2;

        var middle = RResolveSegment(currentString, currentLength, false);
        
        
        return leftWall + middle + rightWall;
    }
}
